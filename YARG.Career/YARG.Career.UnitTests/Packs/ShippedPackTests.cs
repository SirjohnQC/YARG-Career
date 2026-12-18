using System.IO;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Packs;

namespace YARG.Career.UnitTests.Packs
{
    public class ShippedPackTests
    {
        private static string FindPackPath()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets")))
            {
                dir = dir.Parent;
            }
            Assert.That(dir, Is.Not.Null, "could not find the folder containing Assets");
            return Path.Combine(dir.FullName, "Assets", "StreamingAssets", "career", "packs",
                "poppunk-altrock-screamo.txt");
        }

        [Test]
        public void ShippedPack_Parses()
        {
            var path = FindPackPath();
            var result = PackParser.Parse(Path.GetFileName(path), File.ReadAllText(path));

            Assert.That(result.Ok, Is.True, result.Error);
            var pack = result.Pack;
            Assert.That(pack.Name, Is.EqualTo("Pop-Punk / Alt Rock / Screamo"));
            Assert.That(pack.Venues.Count, Is.EqualTo(8));
            Assert.That(pack.Venues.Sum(v => v.Songs.Count + (v.Encore != null ? 1 : 0)), Is.EqualTo(40));
            Assert.That(pack.Venues[3].Songs[0].Spellings[0].Artist, Is.EqualTo("Thursday"));
        }
    }
}
