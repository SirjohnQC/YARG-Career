using NUnit.Framework;
using YARG.Career.Progression;

namespace YARG.Career.UnitTests.Progression
{
    public class CareerTabsTests
    {
        [Test] public void Visible_AllFour() => Assert.That(CareerTabs.Visible(true), Is.EqualTo(new[] { CareerTab.NextVenue, CareerTab.Fame, CareerTab.Band, CareerTab.Settings }));
        [Test] public void Visible_EasyHidesFame() => Assert.That(CareerTabs.Visible(false), Is.EqualTo(new[] { CareerTab.NextVenue, CareerTab.Band, CareerTab.Settings }));

        [Test]
        public void Neighbor_Wraps()
        {
            Assert.That(CareerTabs.Neighbor(CareerTab.Settings, true, true), Is.EqualTo(CareerTab.NextVenue));
            Assert.That(CareerTabs.Neighbor(CareerTab.NextVenue, false, true), Is.EqualTo(CareerTab.Settings));
            Assert.That(CareerTabs.Neighbor(CareerTab.NextVenue, true, true), Is.EqualTo(CareerTab.Fame));
        }

        [Test]
        public void Neighbor_EasySkipsFame()
        {
            Assert.That(CareerTabs.Neighbor(CareerTab.NextVenue, true, false), Is.EqualTo(CareerTab.Band));
            Assert.That(CareerTabs.Neighbor(CareerTab.Band, false, false), Is.EqualTo(CareerTab.NextVenue));
        }

        [Test]
        public void Neighbor_HiddenCurrentActsAsNextVenue()
        {
            Assert.That(CareerTabs.Neighbor(CareerTab.Fame, true, false), Is.EqualTo(CareerTab.Band));
            Assert.That(CareerTabs.Neighbor(CareerTab.Fame, false, false), Is.EqualTo(CareerTab.Settings));
        }

        [Test]
        public void Label_Text()
        {
            Assert.That(CareerTabs.Label(CareerTab.NextVenue), Is.EqualTo("NEXT VENUE"));
            Assert.That(CareerTabs.Label(CareerTab.Fame), Is.EqualTo("FAME"));
            Assert.That(CareerTabs.Label(CareerTab.Band), Is.EqualTo("BAND"));
            Assert.That(CareerTabs.Label(CareerTab.Settings), Is.EqualTo("SETTINGS"));
        }

        [Test]
        public void Chapter_NumbersFixed()
        {
            Assert.That(CareerTabs.Chapter(CareerTab.NextVenue), Does.Contain("02</color> / THE ROAD"));
            Assert.That(CareerTabs.Chapter(CareerTab.Fame), Does.Contain("03</color> / FAME"));
            Assert.That(CareerTabs.Chapter(CareerTab.Band), Does.Contain("04</color> / THE BAND"));
            Assert.That(CareerTabs.Chapter(CareerTab.Settings), Does.Contain("05</color> / SETTINGS"));
            Assert.That(CareerTabs.Chapter(CareerTab.Band), Is.EqualTo("<color=#A13B30>04</color> / THE BAND"));
        }

        [Test]
        public void Counter_FameOrStars()
        {
            Assert.That(CareerTabs.Counter(true, 1240, 9), Is.EqualTo("1,240 FAME"));
            Assert.That(CareerTabs.Counter(false, 1240, 37), Is.EqualTo("37 STARS"));
        }
    }
}
