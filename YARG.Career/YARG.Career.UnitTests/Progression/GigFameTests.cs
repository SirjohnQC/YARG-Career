using System;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.UnitTests.Progression
{
    public class GigFameTests
    {
        private static AttemptRecord Att(int tier, string hash, float exact, bool encore = false)
        {
            return new AttemptRecord
            {
                TierIndex = tier, SongHash = hash, IsEncore = encore, Passed = true,
                Stars = (int) exact, ExactStars = exact, Accuracy = 0.9f, At = DateTime.UtcNow,
            };
        }

        /// <summary>Records a pass the way the score screen does: snapshot, record, summarize.</summary>
        private static GigFameSummary Play(CareerSave save, int tier, string hash, float exact, bool encore = false)
        {
            var song = encore ? save.Tiers[tier].Encore : save.Tiers[tier].Songs.Find(s => s.SongHash == hash);
            int fameBefore = Fame.BandFame(save);
            float bestBefore = Fame.BestStars(song);
            var outcome = CareerProgress.Record(save, Att(tier, hash, exact, encore));
            return GigFame.Summarize(save, song, fameBefore, bestBefore, outcome);
        }

        private static GigFameSummary ClearTier(CareerSave save, int t, float exact)
        {
            for (int s = 0; s < 5; s++)
            {
                Play(save, t, $"t{t}s{s}", exact);
            }
            return Play(save, t, $"t{t}e", exact, encore: true);
        }

        [Test]
        public void GigFame_FirstPass_StampsFirstPlayWithGain()
        {
            var r = Play(FameTests.MakeSave(2), 0, "t0s0", 4f);
            Assert.That(r.ShowsFame, Is.True);
            Assert.That(r.Stamp, Is.EqualTo(GigStamp.FirstPlay));
            Assert.That(r.Gain, Is.EqualTo(51));
            Assert.That(r.FameAfter, Is.EqualTo(51));
            Assert.That(r.BestAfter, Is.EqualTo(4f));
        }

        [Test]
        public void GigFame_BetterReplay_StampsNewBest()
        {
            var save = FameTests.MakeSave(2);
            Play(save, 0, "t0s0", 3f);
            var r = Play(save, 0, "t0s0", 4f);
            Assert.That(r.Stamp, Is.EqualTo(GigStamp.NewBest));
            Assert.That(r.Gain, Is.EqualTo(51 - 22));
        }

        [Test]
        public void GigFame_TinyImprovement_NewBestNoGain()
        {
            var save = FameTests.MakeSave(2);
            Play(save, 0, "t0s0", 4f);
            var r = Play(save, 0, "t0s0", 4.004f);
            Assert.That(r.Stamp, Is.EqualTo(GigStamp.NewBest));
            Assert.That(r.Gain, Is.EqualTo(0));
        }

        [Test]
        public void GigFame_WorseReplay_NoStamp()
        {
            var save = FameTests.MakeSave(2);
            Play(save, 0, "t0s0", 4f);
            var r = Play(save, 0, "t0s0", 3f);
            Assert.That(r.Stamp, Is.EqualTo(GigStamp.None));
            Assert.That(r.Gain, Is.EqualTo(0));
            Assert.That(r.BestAfter, Is.EqualTo(4f));
        }

        [Test]
        public void GigFame_Reached_KeepsReachedVenueAsGoal()
        {
            var save = FameTests.MakeSave(3);
            ClearTier(save, 0, 2f);
            GigFameSummary last = default;
            for (int s = 0; s < 5 && !save.Tiers[1].Unlocked; s++)
            {
                last = Play(save, 0, $"t0s{s}", 5f);
            }
            Assume.That(save.Tiers[1].Unlocked, Is.True);
            Assert.That(last.GoalTier, Is.EqualTo(1));
            Assert.That(last.GoalReached, Is.True);
            Assert.That(last.GoalRequired, Is.EqualTo(Fame.Required(save, 1)));
        }

        [Test]
        public void GigFame_Wall_GoalIsWaitingVenue()
        {
            var save = FameTests.MakeSave(3);
            var r = ClearTier(save, 0, 2f);
            Assert.That(r.GoalTier, Is.EqualTo(1));
            Assert.That(r.GoalReached, Is.False);
            Assert.That(r.GoalRequired, Is.EqualTo(Fame.Required(save, 1)));
        }

        [Test]
        public void GigFame_EnoughFameButNothingReached_NotMarkedReached()
        {
            // Venue 2 is open but not done; the goal is venue 3, which fame alone can't open yet.
            var save = FameTests.MakeSave(3);
            ClearTier(save, 0, 5f);
            Assume.That(save.Tiers[1].Unlocked, Is.True);
            var r = Play(save, 1, "t1s0", 5f);
            Assume.That(r.GoalTier, Is.EqualTo(2));
            Assume.That(r.FameAfter, Is.GreaterThanOrEqualTo(r.GoalRequired));
            Assert.That(r.GoalReached, Is.False);
        }

        [Test]
        public void GigFame_Easy_HidesFameKeepsStamp()
        {
            var r = Play(FameTests.MakeSave(2, CoreDifficulty.Easy), 0, "t0s0", 4f);
            Assert.That(r.ShowsFame, Is.False);
            Assert.That(r.Stamp, Is.EqualTo(GigStamp.FirstPlay));
        }
    }
}
