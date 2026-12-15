using System;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.UnitTests.Progression
{
    public class CareerProgressFameTests
    {
        private static AttemptRecord Att(int tier, string hash, bool passed, float exact, bool encore = false)
        {
            return new AttemptRecord
            {
                TierIndex = tier, SongHash = hash, IsEncore = encore, Passed = passed,
                Stars = (int) exact, ExactStars = exact, Accuracy = 0.9f, At = DateTime.UtcNow,
            };
        }

        /// <summary>Passes tier <paramref name="t"/>'s five songs, then its encore; returns the encore's outcome.</summary>
        private static AttemptOutcome ClearTier(CareerSave save, int t, float exact)
        {
            for (int s = 0; s < 5; s++)
            {
                CareerProgress.Record(save, Att(t, $"t{t}s{s}", true, exact));
            }
            return CareerProgress.Record(save, Att(t, $"t{t}e", true, exact, encore: true));
        }

        [Test]
        public void PassKeepsBestExactStars()
        {
            var save = FameTests.MakeSave(2);
            CareerProgress.Record(save, Att(0, "t0s0", true, 3.2f));
            CareerProgress.Record(save, Att(0, "t0s0", true, 2.9f));
            Assert.That(save.Tiers[0].Songs[0].BestExactStars, Is.EqualTo(3.2f));
        }

        [Test]
        public void EncoreFirstPass_ShortOnFame_Walls()
        {
            var save = FameTests.MakeSave(3);
            var outcome = ClearTier(save, 0, 2f);
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.TierCompleted));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.Wall));
            Assert.That(save.Tiers[1].Unlocked, Is.False);
        }

        [Test]
        public void EncoreFirstPass_EnoughFame_Opens()
        {
            var save = FameTests.MakeSave(3);
            var outcome = ClearTier(save, 0, 4f);
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.TierCompleted));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.None));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
        }

        [Test]
        public void Replay_ThatCrossesTheBar_Reaches()
        {
            var save = FameTests.MakeSave(3);
            ClearTier(save, 0, 2f); // 36 fame, needs 206
            AttemptOutcome last = default;
            for (int s = 0; s < 5 && !save.Tiers[1].Unlocked; s++)
            {
                last = CareerProgress.Record(save, Att(0, $"t0s{s}", true, 5f));
            }
            Assert.That(last.Fame, Is.EqualTo(FameEvent.Reached));
            Assert.That(last.ReachedTier, Is.EqualTo(1));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
        }

        [Test]
        public void Replay_BelowBest_ChangesNothing()
        {
            var save = FameTests.MakeSave(3);
            ClearTier(save, 0, 2f);
            var outcome = CareerProgress.Record(save, Att(0, "t0s0", true, 1.5f));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.None));
            Assert.That(save.Tiers[1].Unlocked, Is.False);
        }

        [Test]
        public void EncoreReplay_CanBreakThrough()
        {
            var save = FameTests.MakeSave(3);
            ClearTier(save, 0, 3.4f); // 6 × 31 = 186, needs 206
            Assert.That(save.Tiers[1].Unlocked, Is.False);
            var outcome = CareerProgress.Record(save, Att(0, "t0e", true, 5f, encore: true));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.Reached));
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.None));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
        }

        [Test]
        public void Easy_NeverWalls()
        {
            var save = FameTests.MakeSave(3, CoreDifficulty.Easy);
            var outcome = ClearTier(save, 0, 2f);
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.TierCompleted));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.None));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
        }

        [Test]
        public void OldSave_UnlockedTiersStayUnlocked()
        {
            var save = FameTests.MakeSave(3);
            save.Tiers[1].Unlocked = true;
            foreach (var s in save.Tiers[0].Songs)
            {
                s.Passed = true;
                s.BestStars = 1;
            }
            save.Tiers[0].Encore.Passed = true;
            save.Tiers[0].Encore.BestStars = 1;

            CareerProgress.Record(save, Att(1, "t1s0", true, 2f));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
            Assert.That(Fame.BandFame(save), Is.EqualTo(6 * 1 + 6));
        }

        [Test]
        public void LastEncore_CompletesCareerWithoutWall()
        {
            var save = FameTests.MakeSave(1);
            var outcome = ClearTier(save, 0, 1f);
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.CareerCompleted));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.None));
        }

        [Test]
        public void Fail_ReturnsNoEvents()
        {
            var save = FameTests.MakeSave(2);
            var outcome = CareerProgress.Record(save, Att(0, "t0s0", false, 0f));
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.None));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.None));
            Assert.That(outcome.ReachedTier, Is.EqualTo(-1));
        }
    }
}
