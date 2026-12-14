using System;

namespace YARG.Career.Scoring
{
    /// <summary>Tunable weights and caps (loaded from settings).</summary>
    public class ScoreWeights
    {
        public double AvgNps { get; set; } = 0.35;
        public double PeakNps { get; set; } = 0.30;
        public double Chords { get; set; } = 0.15;
        public double Lanes { get; set; } = 0.20;
        public double Intensity { get; set; } = 0.15;
        public double AvgNpsCap { get; set; } = 8;
        public double PeakNpsCap { get; set; } = 14;
    }

    public static class DifficultyScorer
    {
        private const double LanesCap = 6;
        private const double ChordsCap = 1;

        /// <summary>Returns 0..1. Negative intensity means unknown.</summary>
        public static double Score(ChartFeatures f, sbyte intensity, ScoreWeights w)
        {
            double b =
                w.AvgNps * Norm(f.AvgNps, w.AvgNpsCap) +
                w.PeakNps * Norm(f.PeakNps10s, w.PeakNpsCap) +
                w.Chords * Norm(f.ChordRatio, ChordsCap) +
                w.Lanes * Norm(f.LanesUsed, LanesCap);

            double result = intensity >= 0
                ? (1 - w.Intensity) * b + w.Intensity * (intensity / 6.0)
                : b;
            return Math.Max(0, Math.Min(1, result));
        }

        private static double Norm(double v, double cap)
        {
            if (cap <= 0) return 0;
            return Math.Max(0, Math.Min(1, v / cap));
        }
    }
}
