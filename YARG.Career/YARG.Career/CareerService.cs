using System;
using System.Collections.Generic;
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
            Instrument instrument, CoreDifficulty difficulty, int seed, IProgress<float> progress, CancellationToken ct)
        {
            if (instrument != Instrument.FiveFretGuitar && instrument != Instrument.FiveFretBass)
            {
                throw new ArgumentException("Career mode supports only five-fret guitar and bass.", nameof(instrument));
            }
            if (slot < 1 || slot > CareerStore.SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot must be 1..3");
            }

            var eligible = await _lib.GetEligibleAsync(instrument, difficulty, progress, ct);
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
                Tiers = tiers,
                CreatedAt = DateTime.UtcNow,
            };
            _store.Save(save);
            return (CreateResult.Ok, save);
        }

        public async Task<StoryBeatResult> TellAsync(CareerSave s, StoryRequest r, CancellationToken ct)
        {
            var result = await _writer.WriteAsync(r, ct);
            // StoryMemoryApplier appends the StoryBeat itself.
            StoryMemoryApplier.Apply(s, r, result);
            _store.Save(s);
            return result;
        }

        public async Task<int> RefreshTierAsync(CareerSave s, CancellationToken ct)
        {
            var hashes = _lib.AllHashes();
            var eligible = await _lib.GetEligibleAsync(s.Instrument, s.Difficulty, null, ct);
            int replaced = SetlistBuilder.ReplaceMissing(s, hashes, eligible);
            if (replaced > 0)
            {
                _store.Save(s);
            }
            return replaced;
        }

        public ProgressEvent Record(CareerSave s, AttemptRecord a)
        {
            var ev = CareerProgress.RecordAttempt(s, a);
            _store.Save(s);
            return ev;
        }
    }
}
