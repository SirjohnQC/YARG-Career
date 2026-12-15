using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using YARG.Career.Model;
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
            IReadOnlyCollection<string> songPool = null)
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

            var eligible = await EligibleAsync(instrument, difficulty, songPool?.ToList(), progress, ct);
            var tiers = SetlistBuilder.Build(eligible, _defs, seed);
            if (tiers.Count == 0)
            {
                return (CreateResult.NotEnoughSongs, null);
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
                Tiers = tiers,
                CreatedAt = DateTime.UtcNow,
            };
            _store.Save(save);
            return (CreateResult.Ok, save);
        }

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

            var result = await _writer.WriteAsync(r, ct);
            // StoryMemoryApplier appends the StoryBeat itself.
            StoryMemoryApplier.Apply(s, r, result);
            _store.Save(s);
            return result;
        }

        public async Task<int> RefreshTierAsync(CareerSave s, IProgress<float> progress, CancellationToken ct)
        {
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

        /// <summary>Uses <paramref name="slot"/>'s one reroll; saves when a new song was picked.</summary>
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
