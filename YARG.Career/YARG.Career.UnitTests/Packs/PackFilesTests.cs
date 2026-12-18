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

        [Test]
        public void Pick_SongFolderCopyReplacesBuiltIn()
        {
            var picked = PackFiles.Pick(
                new[] { @"C:\game\packs\poppunk.txt", @"C:\game\packs\metal.txt" },
                new[] { @"D:\Songs\Career Packs\PopPunk.txt" });
            Assert.That(picked, Is.EqualTo(new[] { @"D:\Songs\Career Packs\PopPunk.txt", @"C:\game\packs\metal.txt" }));
        }

        [Test]
        public void Pick_SameNameTwiceInSongFolders_FirstWins()
        {
            var picked = PackFiles.Pick(new string[0], new[] { @"D:\A\x.txt", @"E:\B\x.txt", @"E:\B\y.txt" });
            Assert.That(picked, Is.EqualTo(new[] { @"D:\A\x.txt", @"E:\B\y.txt" }));
        }
    }
}
