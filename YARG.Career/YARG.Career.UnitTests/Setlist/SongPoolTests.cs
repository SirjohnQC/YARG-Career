using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Setlist;

namespace YARG.Career.UnitTests.Setlist
{
    public class SongPoolTests
    {
        private static List<ScoredSong> Songs(int n) =>
            Enumerable.Range(0, n).Select(i => new ScoredSong { Hash = "h" + i, Title = "T" + i }).ToList();

        [Test]
        public void Filter_NullPool_ReturnsAll()
        {
            var songs = Songs(3);
            var result = SongPool.Filter(songs, null);
            Assert.That(result.Select(s => s.Hash), Is.EqualTo(new[] { "h0", "h1", "h2" }));
        }

        [Test]
        public void Filter_KeepsOnlyPoolHashes()
        {
            var result = SongPool.Filter(Songs(5), new List<string> { "h1", "h3", "hX" });
            Assert.That(result.Select(s => s.Hash), Is.EqualTo(new[] { "h1", "h3" }));
        }

        [Test]
        public void Filter_EmptyPool_ReturnsNone()
        {
            Assert.That(SongPool.Filter(Songs(5), new List<string>()), Is.Empty);
        }
    }
}
