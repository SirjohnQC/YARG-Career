using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Persistence;
using YARG.Career.Setlist;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StoryQueueTests
    {
        private class ManualWriter : IStoryWriter
        {
            public readonly List<StoryRequest> Requests = new List<StoryRequest>();
            public readonly List<TaskCompletionSource<StoryBeatResult>> Pending = new List<TaskCompletionSource<StoryBeatResult>>();

            public Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct)
            {
                Requests.Add(r);
                var tcs = new TaskCompletionSource<StoryBeatResult>();
                Pending.Add(tcs);
                return tcs.Task;
            }

            public void Complete(int index, string text = "told")
                => Pending[index].SetResult(new StoryBeatResult { Text = text });
        }

        private string _dir;
        private CareerStore _store;
        private ManualWriter _writer;
        private StoryQueue _queue;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "career_queue_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _store = new CareerStore(_dir);
            _writer = new ManualWriter();
            var service = new CareerService(_store, null, _writer, new List<TierDefinition>());
            _queue = new StoryQueue(service);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, true);
            }
        }

        private CareerSave NewSave(int slot, string band = "Band")
        {
            var save = new CareerSave
            {
                Slot = slot,
                BandName = band,
                CreatedAt = new DateTime(2026, 12, 16, 10, slot, 0, DateTimeKind.Utc),
            };
            for (int i = 0; i < 4; i++)
            {
                save.Tiers.Add(new CareerTier
                {
                    Name = "Venue" + i,
                    Songs = new List<TierSong> { new TierSong { SongHash = "h" + i, Title = "T" + i } },
                    Encore = new TierSong { SongHash = "e" + i, Title = "E" + i },
                    Unlocked = i == 0,
                });
            }
            _store.Save(save);
            return save;
        }

        private ToldBeat Take(CareerSave save)
        {
            Assert.That(_queue.TryTake(save, _ => true, out var beat), Is.True);
            return beat;
        }

        [Test]
        public void RunsOneAtATimeInOrder()
        {
            var save = NewSave(1);
            _queue.Enqueue(save, StoryBeatKind.TierOutro, 0);
            _queue.Enqueue(save, StoryBeatKind.ManagerWall, 1);
            _queue.Pump();
            Assert.That(_writer.Requests.Count, Is.EqualTo(1));
            Assert.That(_writer.Requests[0].Kind, Is.EqualTo(StoryBeatKind.TierOutro));

            _writer.Complete(0);
            _queue.Pump();
            Assert.That(_writer.Requests.Count, Is.EqualTo(2));
            Assert.That(_writer.Requests[1].Kind, Is.EqualTo(StoryBeatKind.ManagerWall));
        }

        [Test]
        public void WritesFromCopy()
        {
            var save = NewSave(1);
            _queue.Enqueue(save, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            Assert.That(_writer.Requests[0].Save, Is.Not.SameAs(save));
            Assert.That(save.Story.Beats, Is.Empty);

            _writer.Complete(0);
            Assert.That(save.Story.Beats, Is.Empty);
            _queue.Pump();
            Assert.That(save.Story.Beats.Count, Is.EqualTo(1));
        }

        [Test]
        public void ApplyKeepsChangesMadeDuringWrite()
        {
            var save = NewSave(1);
            _queue.Enqueue(save, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            save.Story.History.Add(new AttemptRecord { TierIndex = 0, SongHash = "h0", Passed = true });
            _writer.Complete(0);
            _queue.Pump();
            var loaded = _store.Load(1);
            Assert.That(loaded.Story.History.Count, Is.EqualTo(1));
            Assert.That(loaded.Story.Beats.Count, Is.EqualTo(1));
        }

        [Test]
        public void ReopenedCareer_BeatLandsInLiveObject_NewProgressSurvives()
        {
            var stale = NewSave(1);
            _queue.Enqueue(stale, StoryBeatKind.TierOutro, 0);
            _queue.Pump();

            // The slots page reloads the career from disk; the player passes a song on the new object.
            var live = _store.Load(1);
            _queue.ResolveLive = s => StoryQueue.SameCareer(s, live) ? live : s;
            live.Story.History.Add(new AttemptRecord { TierIndex = 0, SongHash = "h0", Passed = true });
            _store.Save(live);

            _writer.Complete(0);
            _queue.Pump();

            var loaded = _store.Load(1);
            Assert.That(loaded.Story.History.Count, Is.EqualTo(1));
            Assert.That(loaded.Story.Beats.Count, Is.EqualTo(1));
            Assert.That(live.Story.Beats.Count, Is.EqualTo(1));
            Assert.That(Take(live).Save, Is.SameAs(live));
        }

        [Test]
        public void ReopenedCareer_WriterReadsLiveObject()
        {
            var stale = NewSave(1);
            _queue.Enqueue(stale, StoryBeatKind.TierIntro, 1);
            var live = _store.Load(1);
            live.BandName = "Renamed";
            _queue.ResolveLive = s => StoryQueue.SameCareer(s, live) ? live : s;

            _queue.Pump();

            Assert.That(_writer.Requests[0].Save.BandName, Is.EqualTo("Renamed"));
        }

        [Test]
        public void Forget_DropsReadyAndQueuedBeatsOfThatCareerOnly()
        {
            var a = NewSave(1, "A");
            var b = NewSave(2, "B");
            _queue.Enqueue(a, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            _writer.Complete(0);
            _queue.Pump();                                   // A's intro ready; A's wall starts below
            _queue.Enqueue(a, StoryBeatKind.ManagerWall, 1);
            _queue.Enqueue(b, StoryBeatKind.TierIntro, 0);

            _queue.Forget(1);

            Assert.That(_queue.TryTake(a, _ => true, out _), Is.False);
            _queue.Pump();
            Assert.That(_writer.Requests.Count, Is.EqualTo(2));
            Assert.That(_writer.Requests[1].Save.BandName, Is.EqualTo("B"));
        }

        [Test]
        public void Paused_NoNewStart_RunningFinishes()
        {
            var save = NewSave(1);
            _queue.Enqueue(save, StoryBeatKind.TierOutro, 0);
            _queue.Pump();
            _queue.Paused = true;
            _queue.Enqueue(save, StoryBeatKind.ManagerWall, 1);
            _writer.Complete(0);
            _queue.Pump();
            Assert.That(Take(save).Kind, Is.EqualTo(StoryBeatKind.TierOutro));
            Assert.That(_writer.Requests.Count, Is.EqualTo(1));

            _queue.Paused = false;
            _queue.Pump();
            Assert.That(_writer.Requests.Count, Is.EqualTo(2));
        }

        [Test]
        public void Dedupe_SameKindAndVenueSkipped()
        {
            var save = NewSave(1);
            Assert.That(_queue.Enqueue(save, StoryBeatKind.TierIntro, 1), Is.True);
            Assert.That(_queue.Enqueue(save, StoryBeatKind.TierIntro, 1), Is.False);
            _queue.Pump();
            Assert.That(_queue.Enqueue(save, StoryBeatKind.TierIntro, 1), Is.False);
            _writer.Complete(0);
            _queue.Pump();
            Assert.That(_queue.Enqueue(save, StoryBeatKind.TierIntro, 1), Is.True);
        }

        [Test]
        public void Dedupe_OtherCareerNotSkipped()
        {
            var a = NewSave(1);
            var b = NewSave(2);
            Assert.That(_queue.Enqueue(a, StoryBeatKind.TierIntro, 1), Is.True);
            Assert.That(_queue.Enqueue(b, StoryBeatKind.TierIntro, 1), Is.True);
        }

        [Test]
        public void Dedupe_SongReactionsForDifferentAttemptsBothRun()
        {
            var save = NewSave(1);
            var first = new AttemptRecord { TierIndex = 0, SongHash = "h0", Passed = true };
            var second = new AttemptRecord { TierIndex = 0, SongHash = "h0", Passed = true };
            Assert.That(_queue.Enqueue(save, StoryBeatKind.SongReaction, 0, first), Is.True);
            Assert.That(_queue.Enqueue(save, StoryBeatKind.SongReaction, 0, second), Is.True);
            Assert.That(_queue.Enqueue(save, StoryBeatKind.SongReaction, 0, second), Is.False);
            _queue.Pump();
            _writer.Complete(0);
            _queue.Pump();
            Assert.That(_writer.Requests.Count, Is.EqualTo(2));
            Assert.That(_writer.Requests[1].LastAttempt, Is.SameAs(second));
        }

        [Test]
        public void DeletedSlot_BeatDropped()
        {
            var save = NewSave(1);
            _queue.Enqueue(save, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            _store.Delete(1);
            _writer.Complete(0);
            _queue.Pump();
            Assert.That(_queue.TryTake(save, _ => true, out _), Is.False);
            Assert.That(_store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
        }

        [Test]
        public void WriterThrows_QueueMovesOn()
        {
            var save = NewSave(1);
            int failures = 0;
            _queue.Failed += _ => failures++;
            _queue.Enqueue(save, StoryBeatKind.TierOutro, 0);
            _queue.Enqueue(save, StoryBeatKind.ManagerWall, 1);
            _queue.Pump();
            _writer.Pending[0].SetException(new InvalidOperationException("boom"));
            _queue.Pump();
            Assert.That(failures, Is.EqualTo(1));
            Assert.That(_writer.Requests.Count, Is.EqualTo(2));
            Assert.That(_queue.TryTake(save, _ => true, out _), Is.False);
        }

        [Test]
        public void EmptyText_GetsPlaceholder()
        {
            var save = NewSave(1);
            _queue.Enqueue(save, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            _writer.Complete(0, "  ");
            _queue.Pump();
            Assert.That(Take(save).Text, Is.EqualTo("The band has nothing to say right now."));
        }

        [Test]
        public void TryTake_OnlyForGivenSaveAndFilter()
        {
            var s1 = NewSave(1);
            var s2 = NewSave(2);
            _queue.Enqueue(s1, StoryBeatKind.TierIntro, 0);
            _queue.Enqueue(s2, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            _writer.Complete(0);
            _queue.Pump();
            _writer.Complete(1);
            _queue.Pump();

            Assert.That(_queue.TryTake(s2, _ => true, out var beat), Is.True);
            Assert.That(beat.Save.Slot, Is.EqualTo(2));
            Assert.That(_queue.TryTake(s1, _ => false, out _), Is.False);
            Assert.That(_queue.TryTake(s1, _ => true, out var kept), Is.True);
            Assert.That(kept.Save.Slot, Is.EqualTo(1));
        }

        [Test]
        public void TryTake_MatchesByIdentityNotReference()
        {
            var save = NewSave(1);
            _queue.Enqueue(save, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            _writer.Complete(0);
            _queue.Pump();
            var sameCareer = _store.Load(1);
            Assert.That(_queue.TryTake(sameCareer, _ => true, out _), Is.True);
        }

        [Test]
        public void DropReadyExcept_RemovesOthers()
        {
            var s1 = NewSave(1);
            var s2 = NewSave(2);
            _queue.Enqueue(s1, StoryBeatKind.TierIntro, 0);
            _queue.Enqueue(s2, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            _writer.Complete(0);
            _queue.Pump();
            _writer.Complete(1);
            _queue.Pump();

            _queue.DropReadyExcept(s2);
            Assert.That(_queue.TryTake(s1, _ => true, out _), Is.False);
            Assert.That(_queue.TryTake(s2, _ => true, out _), Is.True);
        }

        [Test]
        public void Applied_RaisedAfterSave()
        {
            var save = NewSave(1);
            int beatsOnDisk = -1;
            _queue.Applied += b => beatsOnDisk = _store.Load(1).Story.Beats.Count;
            _queue.Enqueue(save, StoryBeatKind.TierIntro, 0);
            _queue.Pump();
            _writer.Complete(0);
            _queue.Pump();
            Assert.That(beatsOnDisk, Is.EqualTo(1));
        }
    }
}
