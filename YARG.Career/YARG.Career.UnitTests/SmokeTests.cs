using NUnit.Framework;

namespace YARG.Career.UnitTests
{
    public class SmokeTests
    {
        [Test]
        public void PackageLoads()
        {
            Assert.That(typeof(YARG.Core.Song.SongEntry), Is.Not.Null);
        }
    }
}
