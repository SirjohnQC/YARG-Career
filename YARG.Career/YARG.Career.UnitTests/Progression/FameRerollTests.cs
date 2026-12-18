using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Career.Setlist;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.UnitTests.Progression
{
    /// <summary>Rerolls cost fame (Medium and up): only fame above what the next venue needs can be spent.</summary>
    public class FameRerollTests
    {
        private static void PassAll(CareerTier tier, float stars)
        {
            foreach (var s in tier.Songs)
            {
                Pass(s, stars);
            }
            Pass(tier.Encore, stars);
        }

        private static void Pass(TierSong s, float stars)
        {
            s.Passed = true;
            s.BestStars = (int) stars;
            s.BestExactStars = stars;
        }

        /// <summary>3 venues, venue 0 cleared at 5 stars (600 fame), venue 1 open: the goal is venue 2.</summary>
        private static CareerSave Rich()
        {
            var save = FameTests.MakeSave(3);
            PassAll(save.Tiers[0], 5f);
            save.Tiers[1].Unlocked = true;
            return save;
        }

        [Test]
        public void RerollCost_RisesPerSpot()
        {
            var save = FameTests.MakeSave(2);
            var slot = save.Tiers[0].Songs[0];
            Assert.That(Fame.RerollCost(save, slot), Is.EqualTo(50));
            slot.Rerolls = 2;
            Assert.That(Fame.RerollCost(save, slot), Is.EqualTo(150));
        }

        [Test]
        public void RerollCost_OldSaveRerolledFlagCountsAsOne()
        {
            var save = FameTests.MakeSave(2);
            var slot = save.Tiers[0].Songs[0];
            slot.Rerolled = true;
            Assert.That(Fame.RerollCost(save, slot), Is.EqualTo(100));
        }

        [Test]
        public void RerollCost_FreeOnEasy()
        {
            var save = FameTests.MakeSave(2, CoreDifficulty.Easy);
            Assert.That(Fame.RerollCost(save, save.Tiers[0].Songs[0]), Is.EqualTo(0));
        }

        [Test]
        public void BandFame_SubtractsSpentFame_NeverBelowZero()
        {
            var save = Rich();
            Assert.That(Fame.Earned(save), Is.EqualTo(600));
            save.FameSpent = 150;
            Assert.That(Fame.BandFame(save), Is.EqualTo(450));
            Assert.That(Fame.Earned(save), Is.EqualTo(600));
            save.FameSpent = 900;
            Assert.That(Fame.BandFame(save), Is.EqualTo(0));
        }

        [Test]
        public void Spare_IsFameAboveTheNextVenue()
        {
            var save = Rich();
            Assert.That(Fame.Spare(save), Is.EqualTo(600 - Fame.Required(save, 2)));
        }

        [Test]
        public void Spare_AllVenuesOpen_IsAllFame()
        {
            var save = Rich();
            save.Tiers[2].Unlocked = true;
            Assert.That(Fame.Spare(save), Is.EqualTo(600));
        }

        [Test]
        public void Spare_Walled_IsZero()
        {
            var save = FameTests.MakeSave(2);
            PassAll(save.Tiers[0], 1f);
            Assert.That(Fame.Spare(save), Is.EqualTo(0));
        }

        [Test]
        public void CanAfford_CountsTheOldSongsLostFame()
        {
            var save = Rich(); // spare 600 - 412 = 188
            Assert.That(Fame.Spare(save), Is.EqualTo(188));
            var passed = save.Tiers[0].Songs[0];   // 5 stars: 100 fame goes with it
            var fresh = save.Tiers[1].Songs[0];    // not played: nothing lost

            Assert.That(Fame.CanAffordReroll(save, passed), Is.True);  // 188 - 100 >= 50
            Assert.That(Fame.CanAffordReroll(save, fresh), Is.True);

            save.FameSpent = 100; // spare 88
            Assert.That(Fame.CanAffordReroll(save, passed), Is.False); // 88 - 100 < 50
            Assert.That(Fame.CanAffordReroll(save, fresh), Is.True);   // 88 >= 50

            fresh.Rerolls = 1; // next costs 100
            Assert.That(Fame.CanAffordReroll(save, fresh), Is.False);
        }

        [Test]
        public void CanAfford_AlwaysOnEasy()
        {
            var save = FameTests.MakeSave(2, CoreDifficulty.Easy);
            Assert.That(Fame.CanAffordReroll(save, save.Tiers[0].Songs[0]), Is.True);
        }

        [Test]
        public void CanReroll_MediumAllowsMoreThanOnce_EasyOnce()
        {
            var medium = FameTests.MakeSave(2);
            medium.Tiers[0].Songs[0].Rerolled = true;
            medium.Tiers[0].Songs[0].Rerolls = 3;
            Assert.That(SetlistBuilder.CanReroll(medium, 0, medium.Tiers[0].Songs[0]), Is.True);

            var easy = FameTests.MakeSave(2, CoreDifficulty.Easy);
            easy.Tiers[0].Songs[0].Rerolled = true;
            Assert.That(SetlistBuilder.CanReroll(easy, 0, easy.Tiers[0].Songs[0]), Is.False);
        }
    }
}
