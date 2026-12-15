using NUnit.Framework;
using YARG.Career.Progression;

namespace YARG.Career.UnitTests.Progression
{
    public class GigBillTests
    {
        [Test]
        public void For_FullGig()
        {
            var bill = GigBill.For("Mike's Garage", 0, "Song A", "Band B", false);
            Assert.That(bill.Venue, Is.EqualTo("Mike's Garage"));
            Assert.That(bill.Tonight, Is.EqualTo("TONIGHT: Mike's Garage"));
            Assert.That(bill.Tier, Is.EqualTo("Tier 1"));
            Assert.That(bill.Song, Is.EqualTo("\"Song A\" — Band B"));
            Assert.That(bill.Encore, Is.False);
        }

        [Test]
        public void For_EncoreFlag()
        {
            var bill = GigBill.For("Mike's Garage", 0, "Song A", "Band B", true);
            Assert.That(bill.Encore, Is.True);
            Assert.That(bill.Tonight, Is.EqualTo("TONIGHT: Mike's Garage"));
            Assert.That(bill.Tier, Is.EqualTo("Tier 1"));
            Assert.That(bill.Song, Is.EqualTo("\"Song A\" — Band B"));
        }

        [TestCase(null)]
        [TestCase("")]
        public void For_NoArtist(string artist)
        {
            Assert.That(GigBill.For("V", 0, "Song A", artist, false).Song, Is.EqualTo("\"Song A\""));
        }

        [TestCase(null)]
        [TestCase("   ")]
        public void For_NoTitle(string title)
        {
            Assert.That(GigBill.For("V", 0, title, "Band B", false).Song, Is.EqualTo(""));
        }

        [TestCase(null)]
        [TestCase("  ")]
        public void For_NoVenue(string venue)
        {
            var bill = GigBill.For(venue, 0, "Song A", "Band B", false);
            Assert.That(bill.Venue, Is.EqualTo("Tonight's gig"));
            Assert.That(bill.Tonight, Is.EqualTo("TONIGHT"));
        }

        [Test]
        public void For_TrimsFields()
        {
            var bill = GigBill.For("  Mike's Garage ", 0, " Song A  ", "\tBand B ", false);
            Assert.That(bill.Venue, Is.EqualTo("Mike's Garage"));
            Assert.That(bill.Song, Is.EqualTo("\"Song A\" — Band B"));
        }

        [Test]
        public void For_TierIndexClamped()
        {
            Assert.That(GigBill.For("V", -1, "S", "A", false).Tier, Is.EqualTo("Tier 1"));
            Assert.That(GigBill.For("V", 4, "S", "A", false).Tier, Is.EqualTo("Tier 5"));
        }
    }
}
