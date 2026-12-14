using NUnit.Framework;
using YARG.Career.Setlist;

namespace YARG.Career.UnitTests.Setlist
{
    public class TierLayoutTests
    {
        [Test]
        public void TierCount_14_Is0_15_Is3_40_Is8_100_Is8()
        {
            Assert.That(TierLayout.TierCount(14), Is.EqualTo(0));
            Assert.That(TierLayout.TierCount(15), Is.EqualTo(3));
            Assert.That(TierLayout.TierCount(40), Is.EqualTo(8));
            Assert.That(TierLayout.TierCount(100), Is.EqualTo(8));
        }

        [Test]
        public void DefinitionIndices_MatchTable_AlwaysStart0End7()
        {
            var table = new[]
            {
                new[] { 0, 5, 7 }, new[] { 0, 2, 5, 7 }, new[] { 0, 2, 4, 6, 7 },
                new[] { 0, 1, 3, 5, 6, 7 }, new[] { 0, 1, 2, 3, 5, 6, 7 }, new[] { 0, 1, 2, 3, 4, 5, 6, 7 },
            };
            for (int n = 3; n <= 8; n++)
            {
                var idx = TierLayout.DefinitionIndices(n);
                Assert.That(idx, Is.EqualTo(table[n - 3]));
                Assert.That(idx[0], Is.EqualTo(0));
                Assert.That(idx[idx.Length - 1], Is.EqualTo(7));
            }
        }
    }
}
