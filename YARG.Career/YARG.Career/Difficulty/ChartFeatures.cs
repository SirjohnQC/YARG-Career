using System;
using System.Collections.Generic;
using System.Linq;

namespace YARG.Career.Scoring
{
    public class ChartFeatures
    {
        public const double PeakWindowSeconds = 10.0;

        public int NoteCount { get; set; }
        public double AvgNps { get; set; }
        public double PeakNps10s { get; set; }
        public double ChordRatio { get; set; }
        public int LanesUsed { get; set; }

        public static ChartFeatures Extract(IReadOnlyList<NoteEvent> events, double songLengthSeconds)
        {
            var f = new ChartFeatures();
            if (events == null || events.Count == 0)
            {
                return f;
            }

            var sorted = events.OrderBy(e => e.Time).ToArray();
            int n = sorted.Length;
            f.NoteCount = n;
            f.AvgNps = songLengthSeconds > 0 ? n / songLengthSeconds : 0;

            int chords = 0;
            int orMask = 0;
            foreach (var e in sorted)
            {
                if (PopCount(e.FretMask) >= 2) chords++;
                orMask |= e.FretMask;
            }

            f.ChordRatio = (double) chords / n;
            f.LanesUsed = PopCount(orMask);

            // Window [t, t+10s) anchored at each event time.
            int best = 0;
            int hi = 0;
            for (int lo = 0; lo < n; lo++)
            {
                if (hi < lo) hi = lo;
                while (hi < n && sorted[hi].Time < sorted[lo].Time + PeakWindowSeconds) hi++;
                best = Math.Max(best, hi - lo);
            }

            f.PeakNps10s = best / PeakWindowSeconds;
            return f;
        }

        private static int PopCount(int v)
        {
            uint x = (uint) v;
            int c = 0;
            while (x != 0)
            {
                x &= x - 1;
                c++;
            }

            return c;
        }
    }
}
