using NUnit.Framework;
using YARG.Career.Packs;

namespace YARG.Career.UnitTests.Packs
{
    public class ChartSearchTests
    {
        [Test]
        public void Url_ChorusEncore_EscapesQuery()
            => Assert.That(ChartSearch.Url(ChartSite.ChorusEncore, "Fall Out Boy", "Sugar, We're Goin Down"),
                Is.EqualTo("https://www.enchor.us/?name=Sugar%2C%20We%27re%20Goin%20Down&artist=Fall%20Out%20Boy"));

        [Test]
        public void Url_RhythmVerse_IsSongList()
            => Assert.That(ChartSearch.Url(ChartSite.RhythmVerse, "A", "B"),
                Is.EqualTo("https://rhythmverse.co/songfiles/game/yarg"));

        [Test]
        public void Url_WebSearch_EscapesQuery()
            => Assert.That(ChartSearch.Url(ChartSite.WebSearch, "Fall Out Boy", "Sugar, We're Goin Down"),
                Is.EqualTo("https://duckduckgo.com/?q=Fall%20Out%20Boy%20Sugar%2C%20We%27re%20Goin%20Down%20chart"));

        [Test]
        public void Url_NullsTreatedAsEmpty()
            => Assert.That(ChartSearch.Url(ChartSite.ChorusEncore, null, null), Is.EqualTo("https://www.enchor.us/?name=&artist="));

        [Test]
        public void SiteName_Names()
        {
            Assert.That(ChartSearch.SiteName(ChartSite.ChorusEncore), Is.EqualTo("Chorus Encore"));
            Assert.That(ChartSearch.SiteName(ChartSite.RhythmVerse), Is.EqualTo("RhythmVerse"));
            Assert.That(ChartSearch.SiteName(ChartSite.WebSearch), Is.EqualTo("Web search"));
        }
    }
}
