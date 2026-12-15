using System;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;

namespace YARG.Career.UnitTests.Progression
{
    public class CareerProgressTests
    {
        private static CareerSave MakeSave(int tiers)
        {
            var save = new CareerSave();
            for (int t = 0; t < tiers; t++)
            {
                var tier = new CareerTier { DefinitionIndex = t, Unlocked = t == 0 };
                for (int s = 0; s < 4; s++)
                {
                    tier.Songs.Add(new TierSong { SongHash = $"t{t}s{s}" });
                }
                tier.Encore = new TierSong { SongHash = $"t{t}e" };
                save.Tiers.Add(tier);
            }
            return save;
        }

        private static AttemptRecord Att(int tier, string hash, bool passed, int stars = 3,
            float acc = 0.9f, bool encore = false)
        {
            return new AttemptRecord
            {
                TierIndex = tier, SongHash = hash, IsEncore = encore, Passed = passed,
                Stars = stars, Accuracy = acc, At = DateTime.UtcNow,
            };
        }

        private static void PassMain(CareerSave save, int tier)
        {
            for (int s = 0; s < 4; s++)
            {
                CareerProgress.RecordAttempt(save, Att(tier, $"t{tier}s{s}", true));
            }
        }

        [Test]
        public void HasFailed_TrueOnlyForTriedButUnpassedSongs()
        {
            var save = MakeSave(2);
            var tier = save.Tiers[0];
            Assert.That(CareerProgress.HasFailed(save, 0, tier.Songs[0]), Is.False, "never played");

            CareerProgress.RecordAttempt(save, Att(0, "t0s0", false));
            Assert.That(CareerProgress.HasFailed(save, 0, tier.Songs[0]), Is.True, "failed once");
            Assert.That(CareerProgress.HasFailed(save, 0, tier.Songs[1]), Is.False, "other song untouched");

            CareerProgress.RecordAttempt(save, Att(0, "t0s0", true));
            Assert.That(CareerProgress.HasFailed(save, 0, tier.Songs[0]), Is.False, "passed later");

            CareerProgress.RecordAttempt(save, Att(0, "t0s0", false));
            Assert.That(CareerProgress.HasFailed(save, 0, tier.Songs[0]), Is.False, "passed songs keep their stars");
        }

        [Test]
        public void HasFailed_MatchesTierAndEncore()
        {
            var save = MakeSave(2);
            save.Tiers[1].Unlocked = true;
            save.Tiers[1].Songs[0].SongHash = "t0s0";
            save.Tiers[0].Encore.SongHash = "t0s0";

            CareerProgress.RecordAttempt(save, Att(0, "t0s0", false));
            Assert.That(CareerProgress.HasFailed(save, 0, save.Tiers[0].Songs[0]), Is.True);
            Assert.That(CareerProgress.HasFailed(save, 1, save.Tiers[1].Songs[0]), Is.False, "same song, other venue");
            Assert.That(CareerProgress.HasFailed(save, 0, save.Tiers[0].Encore), Is.False, "same song as encore");
            Assert.That(CareerProgress.HasFailed(save, 0, null), Is.False);
        }

        [Test]
        public void FailedAttempt_RecordedInHistory_NotPassed_ReturnsNone()
        {
            var save = MakeSave(2);
            var ev = CareerProgress.RecordAttempt(save, Att(0, "t0s0", false));
            Assert.That(ev, Is.EqualTo(ProgressEvent.None));
            Assert.That(save.Story.History.Count, Is.EqualTo(1));
            Assert.That(save.Tiers[0].Songs[0].Passed, Is.False);
            Assert.That(save.Tiers[0].Songs[0].BestStars, Is.EqualTo(0));
        }

        [Test]
        public void FourthPass_ReturnsEncoreUnlocked_Once()
        {
            var save = MakeSave(2);
            for (int s = 0; s < 3; s++)
            {
                Assert.That(CareerProgress.RecordAttempt(save, Att(0, $"t0s{s}", true)),
                    Is.EqualTo(ProgressEvent.None));
            }
            Assert.That(CareerProgress.IsEncoreUnlocked(save.Tiers[0]), Is.False);
            Assert.That(CareerProgress.RecordAttempt(save, Att(0, "t0s3", true)),
                Is.EqualTo(ProgressEvent.EncoreUnlocked));
            Assert.That(CareerProgress.IsEncoreUnlocked(save.Tiers[0]), Is.True);
            Assert.That(CareerProgress.RecordAttempt(save, Att(0, "t0s3", true)),
                Is.EqualTo(ProgressEvent.None));
        }

        [Test]
        public void EncorePass_UnlocksNextTier_ReturnsTierCompleted()
        {
            var save = MakeSave(2);
            PassMain(save, 0);
            var ev = CareerProgress.RecordAttempt(save, Att(0, "t0e", true, encore: true));
            Assert.That(ev, Is.EqualTo(ProgressEvent.TierCompleted));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
            Assert.That(CareerProgress.IsTierComplete(save.Tiers[0]), Is.True);
            Assert.That(CareerProgress.RecordAttempt(save, Att(0, "t0e", true, encore: true)),
                Is.EqualTo(ProgressEvent.None));
        }

        [Test]
        public void EncorePassOnLastTier_ReturnsCareerCompleted()
        {
            var save = MakeSave(1);
            PassMain(save, 0);
            var ev = CareerProgress.RecordAttempt(save, Att(0, "t0e", true, encore: true));
            Assert.That(ev, Is.EqualTo(ProgressEvent.CareerCompleted));
        }

        [Test]
        public void BestStars_KeepsMaximum()
        {
            var save = MakeSave(1);
            CareerProgress.RecordAttempt(save, Att(0, "t0s0", true, 4, 0.8f));
            CareerProgress.RecordAttempt(save, Att(0, "t0s0", true, 2, 0.95f));
            CareerProgress.RecordAttempt(save, Att(0, "t0s0", false, 5, 0.99f));
            var song = save.Tiers[0].Songs[0];
            Assert.That(song.BestStars, Is.EqualTo(4));
            Assert.That(song.BestAccuracy, Is.EqualTo(0.95f));
            Assert.That(CareerProgress.TotalStars(save), Is.EqualTo(4));
        }

        [Test]
        public void EncoreAttemptWhileLocked_ThrowsInvalidOperationException()
        {
            var save = MakeSave(1);
            Assert.Throws<InvalidOperationException>(() =>
                CareerProgress.RecordAttempt(save, Att(0, "t0e", true, encore: true)));
            Assert.That(save.Story.History, Is.Empty);
        }

        [Test]
        public void AttemptOnLockedTier_Throws()
        {
            var save = MakeSave(2);
            Assert.Throws<InvalidOperationException>(() =>
                CareerProgress.RecordAttempt(save, Att(1, "t1s0", true)));
            Assert.That(save.Story.History, Is.Empty);
        }

        [Test]
        public void UnknownTierOrSong_ThrowsArgumentException()
        {
            var save = MakeSave(1);
            Assert.Throws<ArgumentException>(() =>
                CareerProgress.RecordAttempt(save, Att(5, "t0s0", true)));
            Assert.Throws<ArgumentException>(() =>
                CareerProgress.RecordAttempt(save, Att(0, "nope", true)));
            Assert.That(save.Story.History, Is.Empty);
        }
    }
}
