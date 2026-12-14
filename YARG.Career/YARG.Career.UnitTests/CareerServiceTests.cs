using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Persistence;
using YARG.Career.Progression;
using YARG.Career.Setlist;
using YARG.Career.Story;
using YARG.Core;

namespace YARG.Career.UnitTests
{
    public class CareerServiceTests
    {
        private class FakeLibrary : ICareerLibrary
        {
            public List<ScoredSong> Songs = new List<ScoredSong>();
            public ISet<string> Hashes = new HashSet<string>();

            public Task<IReadOnlyList<ScoredSong>> GetEligibleAsync(Instrument i, YARG.Core.Difficulty d, IProgress<float> p, CancellationToken ct)
                => Task.FromResult<IReadOnlyList<ScoredSong>>(Songs);

            public ISet<string> AllHashes() => Hashes;
        }

        private class FakeWriter : IStoryWriter
        {
            public Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct)
                => Task.FromResult(new StoryBeatResult { Text = "hello" });
        }

        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "career_svc_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, true);
            }
        }

        private static List<ScoredSong> Songs(int n)
            => Enumerable.Range(0, n).Select(i => new ScoredSong
            {
                Hash = "h" + i, Title = "T" + i, Artist = "A", Year = "2000", LengthSeconds = 200, Score = i,
            }).ToList();

        private static List<TierDefinition> Defs()
            => Enumerable.Range(0, 8).Select(i => new TierDefinition { Name = "Tier" + i, Theme = "t", VenueFile = "v" }).ToList();

        private (CareerService, CareerStore, FakeLibrary) Make(int songs)
        {
            var store = new CareerStore(_dir);
            var lib = new FakeLibrary { Songs = Songs(songs) };
            lib.Hashes = new HashSet<string>(lib.Songs.Select(s => s.Hash));
            return (new CareerService(store, lib, new FakeWriter(), Defs()), store, lib);
        }

        private static Task<(CreateResult, CareerSave)> Create(CareerService svc, int slot = 1, Instrument i = Instrument.FiveFretGuitar)
            => svc.CreateAsync(slot, Guid.NewGuid(), "Band", i, YARG.Core.Difficulty.Expert, 7, null, CancellationToken.None);

        [Test]
        public async Task Create_14Songs_NotEnough_NoFileWritten()
        {
            var (svc, store, _) = Make(14);
            var (res, save) = await Create(svc);
            Assert.That(res, Is.EqualTo(CreateResult.NotEnoughSongs));
            Assert.That(save, Is.Null);
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
            Assert.That(Directory.GetFiles(_dir), Is.Empty);
        }

        [Test]
        public async Task Create_40Songs_8Tiers_Saved()
        {
            var (svc, store, _) = Make(40);
            var (res, save) = await Create(svc, 2);
            Assert.That(res, Is.EqualTo(CreateResult.Ok));
            Assert.That(save.Tiers.Count, Is.EqualTo(8));
            var loaded = store.Load(2);
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.Tiers.Count, Is.EqualTo(8));
            Assert.That(loaded.BandName, Is.EqualTo("Band"));
            Assert.That(loaded.Seed, Is.EqualTo(7));
        }

        [Test]
        public void Create_Drums_Throws()
        {
            var (svc, store, _) = Make(40);
            Assert.ThrowsAsync<ArgumentException>(() => Create(svc, 1, Instrument.FourLaneDrums));
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
        }

        [Test]
        public async Task Record_SavesAfterEachAttempt()
        {
            var (svc, store, _) = Make(40);
            var (_, save) = await Create(svc);
            var song = save.Tiers[0].Songs[0];
            var ev = svc.Record(save, new AttemptRecord
            {
                TierIndex = 0, SongHash = song.SongHash, Title = song.Title, Passed = true, Stars = 3, Accuracy = 0.9f, At = DateTime.UtcNow,
            });
            Assert.That(ev, Is.EqualTo(ProgressEvent.None));
            Assert.That(store.Load(1).Story.History.Count, Is.EqualTo(1));

            svc.Record(save, new AttemptRecord
            {
                TierIndex = 0, SongHash = song.SongHash, Title = song.Title, Passed = true, Stars = 4, Accuracy = 0.95f, At = DateTime.UtcNow,
            });
            Assert.That(store.Load(1).Story.History.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task Record_InvalidAttempt_ThrowsAndDoesNotSave()
        {
            var (svc, store, _) = Make(40);
            var (_, save) = await Create(svc);
            Assert.Throws<ArgumentException>(() => svc.Record(save, new AttemptRecord { TierIndex = 99, SongHash = "x" }));
            Assert.That(store.Load(1).Story.History, Is.Empty);
        }

        [Test]
        public async Task Tell_AppendsBeatAndSaves()
        {
            var (svc, store, _) = Make(40);
            var (_, save) = await Create(svc);
            var result = await svc.TellAsync(save, new StoryRequest { Kind = StoryBeatKind.CareerIntro, Save = save, TierIndex = 0 }, CancellationToken.None);
            Assert.That(result.Text, Is.EqualTo("hello"));
            Assert.That(save.Story.Beats.Count, Is.EqualTo(1));
            var loaded = store.Load(1);
            Assert.That(loaded.Story.Beats.Count, Is.EqualTo(1));
            Assert.That(loaded.Story.Beats[0].Text, Is.EqualTo("hello"));
        }

        [Test]
        public async Task Refresh_ReplacesMissingAndSaves()
        {
            // 100 songs -> 8 tiers of ~12 songs each, only 5 used per tier, so spares always exist.
            var (svc, store, lib) = Make(100);
            var (_, save) = await Create(svc);
            string path = Path.Combine(_dir, "career_slot1.json");
            string before = File.ReadAllText(path);

            string gone = save.Tiers[0].Songs[0].SongHash;
            lib.Hashes.Remove(gone);
            lib.Songs.RemoveAll(s => s.Hash == gone);

            int n = await svc.RefreshTierAsync(save, CancellationToken.None);

            Assert.That(n, Is.EqualTo(1));
            Assert.That(File.ReadAllText(path), Is.Not.EqualTo(before));
            var loaded = store.Load(1);
            Assert.That(loaded.Tiers.SelectMany(t => t.Songs.Concat(new[] { t.Encore })).Any(s => s.SongHash == gone), Is.False);
        }

        [Test]
        public async Task Refresh_NothingMissing_ReturnsZeroAndDoesNotSave()
        {
            var (svc, store, _) = Make(100);
            var (_, save) = await Create(svc);
            string path = Path.Combine(_dir, "career_slot1.json");
            File.Delete(path); // any save would recreate it

            int n = await svc.RefreshTierAsync(save, CancellationToken.None);

            Assert.That(n, Is.EqualTo(0));
            Assert.That(File.Exists(path), Is.False);
        }
    }
}
