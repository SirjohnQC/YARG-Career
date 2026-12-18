using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Packs;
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

            public int EligibleCalls;
            public IProgress<float> LastProgress;

            public Task<IReadOnlyList<ScoredSong>> GetEligibleAsync(Instrument i, YARG.Core.Difficulty d, IProgress<float> p, CancellationToken ct)
                => CountAndReturn(p);

            private Task<IReadOnlyList<ScoredSong>> CountAndReturn(IProgress<float> p)
                => Count(p, Task.FromResult<IReadOnlyList<ScoredSong>>(Songs));

            private Task<IReadOnlyList<ScoredSong>> Count(IProgress<float> p, Task<IReadOnlyList<ScoredSong>> t)
            {
                EligibleCalls++;
                LastProgress = p;
                return t;
            }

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
            Assert.That(ev.Progress, Is.EqualTo(ProgressEvent.None));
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
        public async Task PrepareStory_CopiesTheSave()
        {
            var (svc, _, _) = Make(40);
            var (_, live) = await Create(svc);
            var r = svc.PrepareStory(live, StoryBeatKind.TierIntro, 0, null);
            Assert.That(r.Save, Is.Not.SameAs(live));
            Assert.That(r.Save.BandName, Is.EqualTo(live.BandName));
            Assert.That(r.Kind, Is.EqualTo(StoryBeatKind.TierIntro));
            r.Save.Story.Beats.Add(new StoryBeat { Text = "x" });
            Assert.That(live.Story.Beats.Count, Is.EqualTo(0));
        }

        [Test]
        public async Task ApplyStory_AppliesToLiveAndSaves()
        {
            var (svc, store, _) = Make(40);
            var (_, live) = await Create(svc);
            var r = svc.PrepareStory(live, StoryBeatKind.TierIntro, 0, null);
            var result = await svc.WriteAsync(r, CancellationToken.None);
            Assert.That(svc.ApplyStory(live, r, result), Is.True);
            Assert.That(live.Story.Beats.Count, Is.EqualTo(1));
            Assert.That(store.Load(1).Story.Beats[0].Text, Is.EqualTo("hello"));
        }

        [Test]
        public async Task ApplyStory_SlotDeleted_WritesNothing()
        {
            var (svc, store, _) = Make(40);
            var (_, live) = await Create(svc);
            var r = svc.PrepareStory(live, StoryBeatKind.TierIntro, 0, null);
            store.Delete(1);
            Assert.That(svc.ApplyStory(live, r, new StoryBeatResult { Text = "t" }), Is.False);
            Assert.That(live.Story.Beats, Is.Empty);
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
        }

        [Test]
        public async Task ApplyStory_SlotReplaced_WritesNothing()
        {
            var (svc, store, _) = Make(40);
            var (_, live) = await Create(svc);
            var r = svc.PrepareStory(live, StoryBeatKind.TierIntro, 0, null);
            store.Delete(1);
            var other = store.Load(1);
            Assert.That(other, Is.Null);
            var (_, second) = await svc.CreateAsync(1, Guid.NewGuid(), "Other", Instrument.FiveFretGuitar,
                YARG.Core.Difficulty.Expert, 7, null, CancellationToken.None);
            second.CreatedAt = live.CreatedAt.AddMinutes(1);
            store.Save(second);
            Assert.That(svc.ApplyStory(live, r, new StoryBeatResult { Text = "t" }), Is.False);
            Assert.That(store.Load(1).BandName, Is.EqualTo("Other"));
            Assert.That(store.Load(1).Story.Beats, Is.Empty);
        }

        [Test]
        public async Task ApplyStory_SlotUnreadable_AppliesInMemoryWithoutSavingAndThrows()
        {
            var (svc, store, _) = Make(40);
            var (_, live) = await Create(svc);
            var r = svc.PrepareStory(live, StoryBeatKind.TierIntro, 0, null);
            string path = Path.Combine(_dir, "career_slot1.json");
            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.Throws<IOException>(() => svc.ApplyStory(live, r, new StoryBeatResult { Text = "t" }));
            }
            Assert.That(live.Story.Beats.Count, Is.EqualTo(1));
            Assert.That(store.Load(1).Story.Beats, Is.Empty);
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

            int n = await svc.RefreshTierAsync(save, null, CancellationToken.None);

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

            int n = await svc.RefreshTierAsync(save, null, CancellationToken.None);

            Assert.That(n, Is.EqualTo(0));
            Assert.That(File.Exists(path), Is.False);
        }
        [Test]
        public async Task Refresh_NothingMissing_DoesNotScanLibrary()
        {
            var (svc, _, lib) = Make(100);
            var (_, save) = await Create(svc);
            int before = lib.EligibleCalls;

            await svc.RefreshTierAsync(save, null, CancellationToken.None);

            Assert.That(lib.EligibleCalls, Is.EqualTo(before));
        }

        [Test]
        public async Task Refresh_MissingEncore_ScansAndPassesProgress()
        {
            var (svc, _, lib) = Make(100);
            var (_, save) = await Create(svc);
            lib.Hashes.Remove(save.Tiers[3].Encore.SongHash);
            int before = lib.EligibleCalls;
            var progress = new Progress<float>();

            await svc.RefreshTierAsync(save, progress, CancellationToken.None);

            Assert.That(lib.EligibleCalls, Is.EqualTo(before + 1));
            Assert.That(lib.LastProgress, Is.SameAs(progress));
        }

        [Test]
        public async Task Refresh_MissingButPassed_DoesNotScan()
        {
            var (svc, _, lib) = Make(100);
            var (_, save) = await Create(svc);
            save.Tiers[0].Songs[0].Passed = true;
            lib.Hashes.Remove(save.Tiers[0].Songs[0].SongHash);
            int before = lib.EligibleCalls;

            Assert.That(await svc.RefreshTierAsync(save, null, CancellationToken.None), Is.EqualTo(0));
            Assert.That(lib.EligibleCalls, Is.EqualTo(before));
        }

        [Test]
        public async Task Create_OccupiedSlot_ReturnsSlotOccupied_WritesNothing_DoesNotScan()
        {
            var (svc, store, lib) = Make(40);
            await Create(svc, 1);
            string path = Path.Combine(_dir, "career_slot1.json");
            string before = File.ReadAllText(path);
            int calls = lib.EligibleCalls;

            var (res, save) = await Create(svc, 1);

            Assert.That(res, Is.EqualTo(CreateResult.SlotOccupied));
            Assert.That(save, Is.Null);
            Assert.That(File.ReadAllText(path), Is.EqualTo(before));
            Assert.That(lib.EligibleCalls, Is.EqualTo(calls));
        }

        [Test]
        public async Task Create_FutureVersionSlot_ReturnsSlotOccupied_FileUntouched()
        {
            var (svc, _, _) = Make(40);
            string path = Path.Combine(_dir, "career_slot1.json");
            File.WriteAllText(path, "{\"Version\": 2}");

            var (res, _) = await Create(svc, 1);

            Assert.That(res, Is.EqualTo(CreateResult.SlotOccupied));
            Assert.That(File.ReadAllText(path), Is.EqualTo("{\"Version\": 2}"));
        }

        [Test]
        public async Task Create_AfterDelete_Succeeds()
        {
            var (svc, store, _) = Make(40);
            await Create(svc, 1);
            store.Delete(1);
            Assert.That((await Create(svc, 1)).Item1, Is.EqualTo(CreateResult.Ok));
        }

        [Test]
        public async Task Tell_NullRequestSave_IsSetToCareerSave()
        {
            var (svc, _, _) = Make(40);
            var (_, save) = await Create(svc);
            var req = new StoryRequest { Kind = StoryBeatKind.TierIntro, TierIndex = 0 };
            await svc.TellAsync(save, req, CancellationToken.None);
            Assert.That(req.Save, Is.SameAs(save));
        }

        [Test]
        public async Task Tell_DifferentRequestSave_Throws()
        {
            var (svc, _, _) = Make(40);
            var (_, save) = await Create(svc);
            var req = new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = new CareerSave(), TierIndex = 0 };
            Assert.ThrowsAsync<ArgumentException>(() => svc.TellAsync(save, req, CancellationToken.None));
            Assert.That(save.Story.Beats, Is.Empty);
        }

        private static List<string> Pool(int from, int to) =>
            Enumerable.Range(from, to - from + 1).Select(i => "h" + i).ToList();

        private static Task<(CreateResult, CareerSave)> CreateWithPool(CareerService svc, List<string> pool)
            => svc.CreateAsync(1, Guid.NewGuid(), "Band", Instrument.FiveFretGuitar, YARG.Core.Difficulty.Expert, 7, null,
                CancellationToken.None, pool);

        private static IEnumerable<TierSong> AllSlots(CareerSave save)
            => save.Tiers.SelectMany(t => t.Songs.Concat(new[] { t.Encore }));

        [Test]
        public async Task Create_WithPool_UsesOnlyPoolSongs()
        {
            var (svc, store, _) = Make(40);
            var pool = Pool(0, 19);
            var (res, save) = await CreateWithPool(svc, pool);
            Assert.That(res, Is.EqualTo(CreateResult.Ok));
            Assert.That(AllSlots(save).Select(s => s.SongHash), Is.SubsetOf(pool));
            Assert.That(store.Load(1).SongPool, Has.Count.EqualTo(20));
        }

        [Test]
        public async Task Create_PoolTooSmall_NotEnoughSongsAndNoSave()
        {
            var (svc, store, _) = Make(40);
            var (res, save) = await CreateWithPool(svc, Pool(0, 13));
            Assert.That(res, Is.EqualTo(CreateResult.NotEnoughSongs));
            Assert.That(save, Is.Null);
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
        }

        [Test]
        public async Task Reroll_WithPool_PicksOnlyFromPool()
        {
            // The pool is the hardest 24 songs: 4 venues of 6, one spare each.
            // Unfiltered, venue 0's bucket would be h0..h9, all outside the pool.
            var (svc, _, _) = Make(40);
            var pool = Pool(16, 39);
            var (_, save) = await CreateWithPool(svc, pool);
            save.Difficulty = YARG.Core.Difficulty.Easy; // a free reroll: this test is about the pool, not fame
            var slot = save.Tiers[0].Songs[0];

            bool changed = await svc.RerollAsync(save, 0, slot, null, CancellationToken.None);

            Assert.That(changed, Is.True);
            Assert.That(pool, Does.Contain(slot.SongHash));
        }

        [Test]
        public async Task Refresh_WithPool_ReplacesOnlyFromPool()
        {
            var (svc, _, lib) = Make(40);
            var pool = Pool(16, 39);
            var (_, save) = await CreateWithPool(svc, pool);
            string gone = save.Tiers[0].Songs[0].SongHash;
            lib.Hashes.Remove(gone);
            lib.Songs.RemoveAll(s => s.Hash == gone);

            int n = await svc.RefreshTierAsync(save, null, CancellationToken.None);

            Assert.That(n, Is.EqualTo(1));
            Assert.That(AllSlots(save).Select(s => s.SongHash), Is.SubsetOf(pool));
        }

        [Test]
        public async Task Reroll_NullPool_UsesWholeLibrary()
        {
            // An old-style save built from 20 songs; the library has since grown to 40.
            var (svc, _, lib) = Make(20);
            var (_, save) = await Create(svc);
            Assert.That(save.SongPool, Is.Null);
            save.Difficulty = YARG.Core.Difficulty.Easy; // a free reroll: this test is about the pool, not fame
            lib.Songs = Songs(40);
            lib.Hashes = new HashSet<string>(lib.Songs.Select(s => s.Hash));
            var slot = save.Tiers[3].Songs[0];

            bool changed = await svc.RerollAsync(save, 3, slot, null, CancellationToken.None);

            Assert.That(changed, Is.True);
            Assert.That(int.Parse(slot.SongHash.Substring(1)), Is.GreaterThanOrEqualTo(20));
        }

        private static PackSong PSong(string title)
            => new PackSong { Spellings = { new PackSpelling { Artist = "A", Title = title } } };

        private static CareerPack TestPack(string firstVenueTitle = "T0")
            => new CareerPack
            {
                Name = "Test Pack", FileName = "test.pack",
                Venues =
                {
                    new PackVenue { Name = "V1", Songs = { PSong(firstVenueTitle), PSong("T1") }, Encore = PSong("T2") },
                    new PackVenue { Name = "V2", Songs = { PSong("T3"), PSong("T10") }, Encore = PSong("T11") },
                    new PackVenue { Name = "V3", Songs = { PSong("T4"), PSong("T5") }, Encore = PSong("T6") },
                },
            };

        private static Task<(CreateResult, CareerSave)> CreatePack(CareerService svc, CareerPack pack)
            => svc.CreateAsync(1, Guid.NewGuid(), "Band", Instrument.FiveFretGuitar, YARG.Core.Difficulty.Expert, 7,
                null, CancellationToken.None, null, pack);

        [Test]
        public async Task CreatePack_FirstVenueMissing_ReturnsFirstVenueMissing()
        {
            var (svc, store, _) = Make(10);
            var (res, save) = await CreatePack(svc, TestPack("Nope"));
            Assert.That(res, Is.EqualTo(CreateResult.FirstVenueMissing));
            Assert.That(save, Is.Null);
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
        }

        [Test]
        public async Task CreatePack_FirstVenueMissing_FillGapsStartsWithStandIns()
        {
            var (svc, store, _) = Make(10);
            var (res, save) = await svc.CreateAsync(1, Guid.NewGuid(), "Band", Instrument.FiveFretGuitar,
                YARG.Core.Difficulty.Expert, 7, null, CancellationToken.None, null, TestPack("Nope"), fillGaps: true);
            Assert.That(res, Is.EqualTo(CreateResult.Ok));
            var spot = save.Tiers[0].Songs[0];
            Assert.That(spot.IsInstalled && spot.StandIn, Is.True);
            Assert.That(spot.Spellings[0].Title, Is.EqualTo("Nope"));
            Assert.That(store.GetSlotState(1), Is.Not.EqualTo(SlotState.Empty));
        }

        [Test]
        public async Task CreatePack_Ok_SavesPackNameAndSpots()
        {
            var (svc, store, _) = Make(10);
            var (res, save) = await CreatePack(svc, TestPack());
            Assert.That(res, Is.EqualTo(CreateResult.Ok));
            Assert.That(save.IsPack, Is.True);
            Assert.That(save.PackName, Is.EqualTo("Test Pack"));
            Assert.That(save.PackFile, Is.EqualTo("test.pack"));
            Assert.That(save.SongPool, Is.Null);
            Assert.That(save.Tiers.Count, Is.EqualTo(3));
            Assert.That(save.Tiers[1].Songs[1].SongHash, Is.EqualTo(""));
            Assert.That(save.Tiers[1].Encore.SongHash, Is.EqualTo(""));
            Assert.That(save.Tiers[0].Songs[0].SongHash, Is.EqualTo("h0"));
            Assert.That(store.Load(1).IsPack, Is.True);
        }

        [Test]
        public async Task RefreshPack_InstallsAddedSongAndNeverReplaces()
        {
            var (svc, store, lib) = Make(10);
            var (_, save) = await CreatePack(svc, TestPack());
            lib.Songs.Add(new ScoredSong { Hash = "h10", Title = "T10", Artist = "A", Year = "2000", LengthSeconds = 200, Score = 3 });
            lib.Hashes.Add("h10");

            int n = await svc.RefreshTierAsync(save, null, CancellationToken.None);

            Assert.That(n, Is.EqualTo(1));
            Assert.That(save.Tiers[1].Songs[1].SongHash, Is.EqualTo("h10"));
            Assert.That(save.Tiers[1].Encore.SongHash, Is.EqualTo(""));
            Assert.That(store.Load(1).Tiers[1].Songs[1].SongHash, Is.EqualTo("h10"));
        }

        [Test]
        public async Task RerollAsync_PackReturnsFalse()
        {
            var (svc, _, _) = Make(10);
            var (_, save) = await CreatePack(svc, TestPack());
            bool changed = await svc.RerollAsync(save, 0, save.Tiers[0].Songs[0], null, CancellationToken.None);
            Assert.That(changed, Is.False);
        }
    }
}
