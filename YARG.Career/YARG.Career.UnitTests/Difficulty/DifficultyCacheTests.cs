using System;
using System.IO;
using NUnit.Framework;
using YARG.Career.Scoring;
using YARG.Core;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.UnitTests.Scoring
{
    public class DifficultyCacheTests
    {
        private string _dir = "";

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "diff_cache_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_dir, true);

        [Test]
        public void Cache_PutFlushReload_ReturnsSameFeatures()
        {
            string path = Path.Combine(_dir, "cache.json");
            var c = new DifficultyCache(path);
            var f = new ChartFeatures { NoteCount = 5, AvgNps = 1.5, PeakNps10s = 3, ChordRatio = 0.2, LanesUsed = 4 };
            c.Put("abc", Instrument.FiveFretGuitar, CoreDifficulty.Expert, f);
            c.Flush();

            var c2 = new DifficultyCache(path);
            Assert.That(c2.TryGet("abc", Instrument.FiveFretGuitar, CoreDifficulty.Expert, out var g), Is.True);
            Assert.That(g.NoteCount, Is.EqualTo(5));
            Assert.That(g.AvgNps, Is.EqualTo(1.5));
            Assert.That(g.PeakNps10s, Is.EqualTo(3));
            Assert.That(g.ChordRatio, Is.EqualTo(0.2));
            Assert.That(g.LanesUsed, Is.EqualTo(4));
            Assert.That(c2.TryGet("abc", Instrument.FiveFretGuitar, CoreDifficulty.Hard, out _), Is.False);
        }

        [Test]
        public void Cache_CorruptFile_StartsEmpty()
        {
            string path = Path.Combine(_dir, "cache.json");
            File.WriteAllText(path, "{not json");
            var c = new DifficultyCache(path);
            Assert.That(c.TryGet("x", Instrument.FiveFretGuitar, CoreDifficulty.Expert, out _), Is.False);
        }
    }
}
