using NUnit.Framework;
using YARG.Career.Gig;

namespace YARG.Career.UnitTests
{
    public class GigReportRowsTests
    {
        [Test]
        public void Build_Guitar_FiveRowsInOrder()
        {
            var rows = GigReportRows.Build(450, 500, 50, 212, 5, 6, (3, 1), "FF0000");
            Assert.That(rows, Is.EqualTo(new[]
            {
                ("Notes", "450 / 500   <color=#FF0000>90%</color>"),
                ("Notes missed", "50"),
                ("Max streak", "212"),
                ("Star Power phrases", "5 / 6"),
                ("Overstrums · ghost inputs", "3 · 1"),
            }));
        }

        [Test]
        public void Build_NonGuitar_NoOverstrumRow()
        {
            var rows = GigReportRows.Build(450, 500, 50, 212, 5, 6, null, "FF0000");
            Assert.That(rows, Has.Count.EqualTo(4));
            Assert.That(rows[3].Name, Is.EqualTo("Star Power phrases"));
        }

        [Test]
        public void Build_FullCombo_ShowsZeroMissed()
        {
            var rows = GigReportRows.Build(500, 500, 0, 500, 6, 6, null, "FF0000");
            Assert.That(rows[1], Is.EqualTo(("Notes missed", "0")));
        }

        [Test]
        public void Build_NoNotes_PercentIs100()
        {
            var rows = GigReportRows.Build(0, 0, 0, 0, 0, 0, null, "FF0000");
            Assert.That(rows[0].Value, Is.EqualTo("0 / 0   <color=#FF0000>100%</color>"));
        }
    }
}
