using System.Linq;
using NUnit.Framework;
using YARG.Career.Packs;

namespace YARG.Career.UnitTests.Packs
{
    public class PackFilesTests
    {
        [Test]
        public void IsPackText_PackFirst()
            => Assert.That(PackFiles.IsPackText("pack: Pop-Punk\nvenue: A"), Is.True);

        [Test]
        public void IsPackText_SkipsBomBlankAndComments()
            => Assert.That(PackFiles.IsPackText("\uFEFF\r\n# my pack\n   \nPACK : X\n"), Is.True);

        [Test]
        public void IsPackText_ReadmeIsNot()
            => Assert.That(PackFiles.IsPackText("Charted by someone.\npack: later"), Is.False);

        [Test]
        public void IsPackText_EmptyIsNot()
            => Assert.That(PackFiles.IsPackText(""), Is.False);

        [Test]
        public void IsPackText_PackagingWordIsNot()
            => Assert.That(PackFiles.IsPackText("package: whatever"), Is.False);

        [TestCase("yarg-career-setlist.txt", true)]
        [TestCase("YARG-Career-Setlist (metal).txt", true)]
        [TestCase("yarg-career-setlist-emo.TXT", true)]
        [TestCase("my yarg-career-setlist.txt", false)]
        [TestCase("yarg-career-setlist.ini", false)]
        [TestCase("notes.txt", false)]
        public void IsSetlistName(string name, bool expected)
            => Assert.That(PackFiles.IsSetlistName(name), Is.EqualTo(expected));

        [Test]
        public void Merge_SongFolderPackReplacesBuiltInOfSameName()
        {
            var built = new[] { Pack("Pop-Punk", "a"), Pack("Metal", "b") };
            var songs = new[] { Pack("pop-punk", "c") };
            Assert.That(PackFiles.Merge(built, songs).Select(p => p.FileName), Is.EqualTo(new[] { "c", "b" }));
        }

        [Test]
        public void Merge_KeepsEverySongFolderPack()
        {
            var songs = new[] { Pack("Mine", "x1"), Pack("Mine", "x2") };
            Assert.That(PackFiles.Merge(new CareerPack[0], songs).Count, Is.EqualTo(2));
        }

        private static CareerPack Pack(string name, string file) => new CareerPack { Name = name, FileName = file };
    }
}
