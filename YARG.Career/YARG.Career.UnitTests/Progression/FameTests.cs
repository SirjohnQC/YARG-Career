using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.UnitTests.Progression
{
    public class FameTests
    {
        /// <summary>A save with <paramref name="tiers"/> tiers of 5 songs + encore, tier 0 unlocked.</summary>
        internal static CareerSave MakeSave(int tiers, CoreDifficulty difficulty = CoreDifficulty.Medium)
        {
            var save = new CareerSave { Difficulty = difficulty };
            for (int t = 0; t < tiers; t++)
            {
                var tier = new CareerTier { DefinitionIndex = t, Name = $"Venue {t}", Unlocked = t == 0 };
                for (int s = 0; s < 5; s++)
                {
                    tier.Songs.Add(new TierSong { SongHash = $"t{t}s{s}", Title = $"Song {t}.{s}" });
                }
                tier.Encore = new TierSong { SongHash = $"t{t}e", Title = $"Encore {t}" };
                save.Tiers.Add(tier);
            }
            return save;
        }

        private static void PassAll(CareerTier tier, float stars)
        {
            foreach (var s in tier.Songs)
            {
                s.Passed = true;
                s.BestStars = (int) stars;
                s.BestExactStars = stars;
            }
            tier.Encore.Passed = true;
            tier.Encore.BestStars = (int) stars;
            tier.Encore.BestExactStars = stars;
        }

        [TestCase(0f, 0)]
        [TestCase(1f, 1)]
        [TestCase(2f, 6)]
        [TestCase(3f, 22)]
        [TestCase(3.5f, 34)]
        [TestCase(3.87f, 46)]
        [TestCase(4f, 51)]
        [TestCase(4.5f, 73)]
        [TestCase(5f, 100)]
        [TestCase(6.2f, 100)]
        public void SongFame_MatchesSpecTable(float stars, int fame)
        {
            Assert.That(Fame.SongFame(stars), Is.EqualTo(fame));
        }

        [Test]
        public void BestStars_FallsBackToWholeStars()
        {
            Assert.That(Fame.BestStars(new TierSong { Passed = true, BestStars = 3 }), Is.EqualTo(3f));
            Assert.That(Fame.BestStars(new TierSong { Passed = true, BestStars = 3, BestExactStars = 3.87f }),
                Is.EqualTo(3.87f));
            Assert.That(Fame.BestStars(new TierSong { Passed = false, BestStars = 3, BestExactStars = 3.87f }),
                Is.EqualTo(0f));
        }

        [Test]
        public void BandFame_SumsEverySongAndEncore()
        {
            var save = MakeSave(2);
            PassAll(save.Tiers[0], 4f);
            Assert.That(Fame.BandFame(save), Is.EqualTo(6 * 51));
        }

        [Test]
        public void Required_IsThreeAndAHalfStarAverage()
        {
            var save = MakeSave(3);
            Assert.That(Fame.Required(save, 0), Is.EqualTo(0));
            Assert.That(Fame.Required(save, 1), Is.EqualTo(206));
            Assert.That(Fame.Required(save, 2), Is.EqualTo(412));
        }

        [Test]
        public void Applies_OnlyMediumAndUp()
        {
            Assert.That(Fame.Applies(MakeSave(1, CoreDifficulty.Beginner)), Is.False);
            Assert.That(Fame.Applies(MakeSave(1, CoreDifficulty.Easy)), Is.False);
            Assert.That(Fame.Applies(MakeSave(1, CoreDifficulty.Medium)), Is.True);
            Assert.That(Fame.Applies(MakeSave(1, CoreDifficulty.Expert)), Is.True);
        }

        [Test]
        public void WaitingTier_FindsLockedTierAfterCompletedOne()
        {
            var save = MakeSave(3);
            Assert.That(Fame.WaitingTier(save), Is.EqualTo(-1), "tier 0 not complete");
            PassAll(save.Tiers[0], 2f);
            Assert.That(Fame.WaitingTier(save), Is.EqualTo(1));
            save.Tiers[1].Unlocked = true;
            Assert.That(Fame.WaitingTier(save), Is.EqualTo(-1));
        }

        [Test]
        public void NextGoalTier_FallsBackToFirstLocked()
        {
            var save = MakeSave(3);
            Assert.That(Fame.NextGoalTier(save), Is.EqualTo(1));
            save.Tiers[1].Unlocked = true;
            save.Tiers[2].Unlocked = true;
            Assert.That(Fame.NextGoalTier(save), Is.EqualTo(-1));
        }

        [Test]
        public void Reputation_NullOnEasyOrNoPasses_AndBandsOtherwise()
        {
            var easy = MakeSave(2, CoreDifficulty.Easy);
            PassAll(easy.Tiers[0], 3.5f);
            Assert.That(Fame.Reputation(easy), Is.Null);
            Assert.That(Fame.Reputation(MakeSave(2)), Is.Null, "nothing passed yet");

            var save = MakeSave(2);
            PassAll(save.Tiers[0], 3.5f);
            Assert.That(Fame.Reputation(save), Is.EqualTo("solid"));
            PassAll(save.Tiers[0], 2f);
            Assert.That(Fame.Reputation(save), Is.EqualTo("shaky"));
            PassAll(save.Tiers[0], 5f);
            Assert.That(Fame.Reputation(save), Is.EqualTo("hot"));
        }

        [Test]
        public void RoomToGrow_PassedSongsUnderFourStars()
        {
            Assert.That(Fame.RoomToGrow(new TierSong { Passed = true, BestExactStars = 3.9f, BestStars = 3 }), Is.True);
            Assert.That(Fame.RoomToGrow(new TierSong { Passed = true, BestExactStars = 4.1f, BestStars = 4 }), Is.False);
            Assert.That(Fame.RoomToGrow(new TierSong { Passed = false }), Is.False);
        }

        [Test]
        public void KeptFlags_KeepEncoreAndCompletionOpen()
        {
            var tier = MakeSave(1).Tiers[0];
            Assert.That(CareerProgress.IsEncoreUnlocked(tier), Is.False);
            tier.EncoreKeptOpen = true;
            Assert.That(CareerProgress.IsEncoreUnlocked(tier), Is.True);
            Assert.That(CareerProgress.IsTierComplete(tier), Is.False);
            tier.CompletedKept = true;
            Assert.That(CareerProgress.IsTierComplete(tier), Is.True);
        }
    }
}
