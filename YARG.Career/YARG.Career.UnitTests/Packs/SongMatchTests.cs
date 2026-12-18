using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Packs;
using YARG.Career.Setlist;

namespace YARG.Career.UnitTests.Packs
{
    public class SongMatchTests
    {
        [TestCase("Sugar, We're Goin Down", "sugar were goin down")]
        [TestCase("Sugar, We\u2019re Goin' Down", "sugar were goin down")]
        [TestCase("December (Again) (feat. Mark Hoppus)", "december again")]
        [TestCase("King for a Day [feat. Kellin Quinn]", "king for a day")]
        [TestCase("Caf\u00e9  \u00d1and\u00fa", "cafe nandu")]
        [TestCase("Rock & Roll", "rock and roll")]
        [TestCase("What's My Age Again?", "whats my age again")]
        public void NormalizeTitle_Cases(string input, string expected)
        {
            Assert.That(SongMatch.NormalizeTitle(input), Is.EqualTo(expected));
        }

        [TestCase("The Used", "used")]
        [TestCase("blink-182", "blink 182")]
        [TestCase("Neck Deep ft. Mark Hoppus", "neck deep")]
        [TestCase("Neck Deep featuring Mark Hoppus", "neck deep")]
        [TestCase("Theory of a Deadman", "theory of a deadman")]
        public void NormalizeArtist_Cases(string input, string expected)
        {
            Assert.That(SongMatch.NormalizeArtist(input), Is.EqualTo(expected));
        }

        private static ScoredSong Song(string hash, string artist, string title, double len = 200) =>
            new ScoredSong { Hash = hash, Artist = artist, Title = title, LengthSeconds = len };

        private static PackSpelling Sp(string artist, string title) =>
            new PackSpelling { Artist = artist, Title = title };

        [Test]
        public void Find_MatchesAnySpelling()
        {
            var index = new SongIndex(new[] { Song("h1", "Taking Back Sunday", "Make Damn Sure") });
            var found = SongMatch.Find(
                new[] { Sp("Taking Back Sunday", "MakeDamnSure"), Sp("Taking Back Sunday", "Make Damn Sure") }, index);
            Assert.That(found?.Hash, Is.EqualTo("h1"));
        }

        [Test]
        public void Find_ReturnsNullWhenAbsent()
        {
            var index = new SongIndex(new[] { Song("h1", "A", "B") });
            Assert.That(SongMatch.Find(new[] { Sp("X", "Y") }, index), Is.Null);
        }

        [Test]
        public void Find_PicksLowestHashWhenSeveralMatch()
        {
            var spellings = new[] { Sp("Artist", "Title") };
            var one = new SongIndex(new[] { Song("b2", "Artist", "Title"), Song("a1", "Artist", "Title") });
            var two = new SongIndex(new[] { Song("a1", "Artist", "Title"), Song("b2", "Artist", "Title") });
            Assert.That(SongMatch.Find(spellings, one)?.Hash, Is.EqualTo("a1"));
            Assert.That(SongMatch.Find(spellings, two)?.Hash, Is.EqualTo("a1"));
        }

        [Test]
        public void Find_IgnoresLengthCap()
        {
            var index = new SongIndex(new[] { Song("h1", "Artist", "Long One", 900) });
            Assert.That(SongMatch.Find(new[] { Sp("Artist", "Long One") }, index)?.Hash, Is.EqualTo("h1"));
        }
    }
}
