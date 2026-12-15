using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Progression;

namespace YARG.Career.UnitTests.Progression
{
    public class VenueVariantsTests
    {
        [Test]
        public void Pick_SameBandSameVenue_AlwaysSameVersion()
        {
            Assert.That(VenueVariants.Pick(12345, 0, 3), Is.EqualTo(VenueVariants.Pick(12345, 0, 3)));
            Assert.That(VenueVariants.Pick(-7, 4, 5), Is.EqualTo(VenueVariants.Pick(-7, 4, 5)));
        }

        [Test]
        public void Pick_StaysInRange_ForAnySeed()
        {
            var seeds = new[] { 0, 1, -1, 42, int.MaxValue, int.MinValue, 987654321 };
            foreach (int seed in seeds)
            {
                for (int venue = 0; venue < 8; venue++)
                {
                    for (int count = 1; count <= 4; count++)
                    {
                        int pick = VenueVariants.Pick(seed, venue, count);
                        Assert.That(pick, Is.InRange(0, count - 1), $"seed {seed} venue {venue} count {count}");
                    }
                }
            }
        }

        [Test]
        public void Pick_NoVersions_ReturnsMinusOne()
        {
            Assert.That(VenueVariants.Pick(5, 0, 0), Is.EqualTo(-1));
            Assert.That(VenueVariants.Pick(5, 0, -2), Is.EqualTo(-1));
        }

        [Test]
        public void Pick_DifferentBands_UseEveryVersion()
        {
            var seen = new HashSet<int>();
            for (int seed = 0; seed < 100; seed++)
            {
                seen.Add(VenueVariants.Pick(seed * 7919, 0, 3));
            }
            Assert.That(seen, Is.EquivalentTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void Pick_VenuesOfOneBand_AreNotLockedTogether()
        {
            int differ = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                if (VenueVariants.Pick(seed, 0, 3) != VenueVariants.Pick(seed, 1, 3))
                {
                    differ++;
                }
            }
            Assert.That(differ, Is.GreaterThan(20));
        }

        [TestCase("venue_1_a", 1, 'a')]
        [TestCase("venue_12_c", 12, 'c')]
        [TestCase("venue_3_B", 3, 'b')]
        public void TryParse_ReadsVenueAndLetter(string name, int venue, char letter)
        {
            Assert.That(VenueVariants.TryParse(name, out int v, out char l), Is.True);
            Assert.That(v, Is.EqualTo(venue));
            Assert.That(l, Is.EqualTo(letter));
        }

        [TestCase("venue_1")]
        [TestCase("venue_1_")]
        [TestCase("venue_x_a")]
        [TestCase("venue_1_ab")]
        [TestCase("venue_1_2")]
        [TestCase("stage_1_a")]
        [TestCase("")]
        [TestCase(null)]
        public void TryParse_RejectsOtherNames(string name)
        {
            Assert.That(VenueVariants.TryParse(name, out _, out _), Is.False);
        }
    }
}
