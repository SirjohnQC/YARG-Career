using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using YARG.Career.Model;
using YARG.Career.Packs;
using YARG.Career.Persistence;
using YARG.Career.Progression;
using YARG.Career.Setlist;
using YARG.Career.Story;
using YARG.Core;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career
{
    public enum CreateResult
    {
        Ok,
        NotEnoughSongs,
        SlotOccupied,
        FirstVenueMissing,
    }

    public class CareerService
    {
        private readonly CareerStore _store;
        private readonly ICareerLibrary _lib;
        private readonly IStoryWriter _writer;
        private readonly IReadOnlyList<TierDefinition> _defs;

        public CareerService(CareerStore store, ICareerLibrary lib, IStoryWriter writer, IReadOnlyList<TierDefinition> defs)
        {
            _store = store;
            _lib = lib;
            _writer = writer;
            _defs = defs;
        }

        public async Task<(CreateResult, CareerSave)> CreateAsync(int slot, Guid profileId, string bandName,
            Instrument instrument, CoreDifficulty difficulty, int seed, IProgress<float> progress, CancellationToken ct,
            IReadOnlyCollection<string> songPool = null, CareerPack pack = null, bool fillGaps = false)
        {
            if (instrument != Instrument.FiveFretGuitar && instrument != Instrument.FiveFretBass)
            {
                throw new ArgumentException("Career mode supports only five-fret guitar and bass.", nameof(instrument));
            }
            if (slot < 1 || slot > CareerStore.SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot must be 1..3");
            }

            // Never overwrite an existing (or future-version/damaged) slot; the caller deletes it first on user confirmation.
            if (_store.GetSlotState(slot) != SlotState.Empty)
            {
                return (CreateResult.SlotOccupied, null);
            }

            List<CareerTier> tiers;
            if (pack != null)
            {
                var all = await _lib.GetEligibleAsync(instrument, difficulty, progress, ct);
                var index = new SongIndex(all);
                if (!fillGaps && !PackTiers.Readiness(pack, index).CanStart)
                {
                    return (CreateResult.FirstVenueMissing, null);
                }
                tiers = PackTiers.Build(pack, _defs, index);
                if (fillGaps)
                {
                    PackTiers.FillGaps(tiers, all);
                    var first = tiers[0];
                    if (first.Songs.Any(t => !t.IsInstalled) || (first.Encore != null && !first.Encore.IsInstalled))
                    {
                        return (CreateResult.FirstVenueMissing, null); // the library ran out of songs to fill in with
                    }
                }
                songPool = null;
            }
            else
            {
                var eligible = await EligibleAsync(instrument, difficulty, songPool?.ToList(), progress, ct);
                tiers = SetlistBuilder.Build(eligible, _defs, seed);
                if (tiers.Count == 0)
                {
                    return (CreateResult.NotEnoughSongs, null);
                }
            }

            var save = new CareerSave
            {
                Slot = slot,
                ProfileId = profileId,
                BandName = bandName,
                Instrument = instrument,
                Difficulty = difficulty,
                Seed = seed,
                SongPool = songPool?.Distinct().ToList(),
                PackName = pack?.Name,
                PackFile = pack?.FileName,
                Tiers = tiers,
                CreatedAt = DateTime.UtcNow,
            };
            _store.Save(save);
            return (CreateResult.Ok, save);
        }

        public void Save(CareerSave s) => _store.Save(s);

        public async Task<StoryBeatResult> TellAsync(CareerSave s, StoryRequest r, CancellationToken ct)
        {
            if (r.Save == null)
            {
                r.Save = s;
            }
            else if (!ReferenceEquals(r.Save, s))
            {
                throw new ArgumentException("StoryRequest.Save must be the same career save being updated.", nameof(r));
            }

            var request = PrepareStory(s, r.Kind, r.TierIndex, r.LastAttempt);
            var result = await WriteAsync(request, ct);
            ApplyStory(s, request, result);
            return result;
        }

        /// <summary>
        /// A story request that reads a deep copy of <paramref name="live"/>, so the writer can work off the
        /// main thread while the live save keeps changing.
        /// </summary>
        public StoryRequest PrepareStory(CareerSave live, StoryBeatKind kind, int tierIndex, AttemptRecord attempt)
        {
            string json = JsonConvert.SerializeObject(live, JsonFile.Settings);
            return new StoryRequest
            {
                Kind = kind,
                Save = JsonConvert.DeserializeObject<CareerSave>(json, JsonFile.Settings),
                TierIndex = tierIndex,
                LastAttempt = attempt,
            };
        }

        public Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct) => _writer.WriteAsync(r, ct);

        /// <summary>
        /// Applies a written beat to the live save and saves it. Returns false, changing nothing, when the slot no
        /// longer holds this career (deleted, or replaced by a new one). IO failures from saving propagate.
        /// </summary>
        public bool ApplyStory(CareerSave live, StoryRequest r, StoryBeatResult result)
        {
            var onDisk = _store.Load(live.Slot);
            if (onDisk == null && _store.GetSlotState(live.Slot) == SlotState.Damaged)
            {
                // Unreadable (locked, or from a newer version): keep the beat in memory, leave the file alone.
                StoryMemoryApplier.Apply(live, r, result);
                throw new System.IO.IOException($"Career slot {live.Slot} could not be read; the story beat was not saved.");
            }
            if (onDisk == null || onDisk.CreatedAt != live.CreatedAt)
            {
                return false;
            }
            // StoryMemoryApplier appends the StoryBeat itself.
            StoryMemoryApplier.Apply(live, r, result);
            _store.Save(live);
            return true;
        }

        public async Task<int> RefreshTierAsync(CareerSave s, IProgress<float> progress, CancellationToken ct)
        {
            if (s.IsPack)
            {
                var all = await _lib.GetEligibleAsync(s.Instrument, s.Difficulty, progress, ct);
                int changed = PackTiers.Rematch(s, new SongIndex(all));
                int settled = CareerProgress.Settle(s);
                if (changed > 0 || settled > 0)
                {
                    _store.Save(s);
                }
                return changed;
            }

            var hashes = _lib.AllHashes();
            bool anyMissing = s.Tiers.Any(t => t.Songs.Concat(new[] { t.Encore })
                .Any(song => song != null && !song.Passed && !hashes.Contains(song.SongHash)));
            if (!anyMissing)
            {
                return 0;
            }

            var eligible = await EligibleAsync(s.Instrument, s.Difficulty, s.SongPool, progress, ct);
            int replaced = SetlistBuilder.ReplaceMissing(s, hashes, eligible);
            if (replaced > 0)
            {
                _store.Save(s);
            }
            return replaced;
        }

        /// <summary>Rerolls <paramref name="slot"/> (paying fame on Medium and up); saves when a new song was picked.</summary>
        public async Task<bool> RerollAsync(CareerSave s, int tierIndex, TierSong slot, IProgress<float> progress, CancellationToken ct)
        {
            if (!SetlistBuilder.CanReroll(s, tierIndex, slot))
            {
                return false;
            }
            var hashes = _lib.AllHashes();
            var eligible = await EligibleAsync(s.Instrument, s.Difficulty, s.SongPool, progress, ct);
            bool changed = SetlistBuilder.Reroll(s, tierIndex, slot, hashes, eligible, new Random());
            if (changed)
            {
                _store.Save(s);
            }
            return changed;
        }

        /// <summary>How much of <paramref name="pack"/> the player's library covers.</summary>
        public async Task<PackReadiness> PackReadinessAsync(CareerPack pack, Instrument instrument, CoreDifficulty difficulty,
            IProgress<float> progress, CancellationToken ct)
        {
            var all = await _lib.GetEligibleAsync(instrument, difficulty, progress, ct);
            return PackTiers.Readiness(pack, new SongIndex(all));
        }

        /// <summary>Scores the whole library for the song picker (no pool applied).</summary>
        public Task<IReadOnlyList<ScoredSong>> ScoreLibraryAsync(Instrument instrument, CoreDifficulty difficulty,
            IProgress<float> progress, CancellationToken ct)
            => _lib.GetEligibleAsync(instrument, difficulty, progress, ct);

        /// <summary>The library's eligible songs, restricted to the career's pool when it has one.</summary>
        private async Task<IReadOnlyList<ScoredSong>> EligibleAsync(Instrument instrument, CoreDifficulty difficulty,
            List<string> pool, IProgress<float> progress, CancellationToken ct)
            => SongPool.Filter(await _lib.GetEligibleAsync(instrument, difficulty, progress, ct), pool);

        public AttemptOutcome Record(CareerSave s, AttemptRecord a)
        {
            var ev = CareerProgress.Record(s, a);
            _store.Save(s);
            return ev;
        }
    }
}
