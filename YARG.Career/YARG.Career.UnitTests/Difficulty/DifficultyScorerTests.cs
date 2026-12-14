using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Scoring;

namespace YARG.Career.UnitTests.Scoring
{
    public class DifficultyScorerTests
    {
        private static ChartFeatures Slow() => new ChartFeatures { NoteCount = 100, AvgNps = 1, PeakNps10s = 2, ChordRatio = 0, LanesUsed = 1 };
        private static ChartFeatures Hard() => new ChartFeatures { NoteCount = 1000, AvgNps = 7, PeakNps10s = 12, ChordRatio = 0.6, LanesUsed = 5 };

        [Test]
        public void Score_ChordHeavyFastChart_GreaterThan_SlowGreenOnlyChart()
        {
            var w = new ScoreWeights();
            Assert.That(DifficultyScorer.Score(Hard(), -1, w), Is.GreaterThan(DifficultyScorer.Score(Slow(), -1, w)));
        }

        [Test]
        public void Score_IntensityMissing_EqualsBase()
        {
            var w = new ScoreWeights();
            var f = Hard();
            double expected = 0.35 * (7 / 8.0) + 0.30 * (12 / 14.0) + 0.15 * 0.6 + 0.20 * (5 / 6.0);
            Assert.That(DifficultyScorer.Score(f, -1, w), Is.EqualTo(expected).Within(1e-9));
        }

        [Test]
        public void Score_IntensityBlends()
        {
            var w = new ScoreWeights();
            double b = DifficultyScorer.Score(Hard(), -1, w);
            Assert.That(DifficultyScorer.Score(Hard(), 6, w), Is.EqualTo(0.85 * b + 0.15).Within(1e-9));
        }

        [Test]
        public void Score_ClampedTo0to1()
        {
            var w = new ScoreWeights();
            var huge = new ChartFeatures { AvgNps = 100, PeakNps10s = 100, ChordRatio = 5, LanesUsed = 20 };
            Assert.That(DifficultyScorer.Score(huge, 6, w), Is.InRange(0.0, 1.0));
            Assert.That(DifficultyScorer.Score(new ChartFeatures(), 0, w), Is.InRange(0.0, 1.0));
        }
    }
}
