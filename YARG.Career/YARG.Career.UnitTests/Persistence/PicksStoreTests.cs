using System;
using System.IO;
using NUnit.Framework;
using YARG.Career.Persistence;

namespace YARG.Career.UnitTests.Persistence
{
    public class PicksStoreTests
    {
        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "career_picks_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, true);
            }
        }

        [Test]
        public void Load_MissingFile_Empty()
        {
            Assert.That(PicksStore.Load(_dir), Is.Empty);
        }

        [Test]
        public void Load_CorruptFile_Empty()
        {
            File.WriteAllText(Path.Combine(_dir, PicksStore.FileName), "{not json");
            Assert.That(PicksStore.Load(_dir), Is.Empty);
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            PicksStore.Save(_dir, new[] { "b", "a", "a" });
            Assert.That(PicksStore.Load(_dir), Is.EqualTo(new[] { "b", "a" }));
        }
    }
}
