using System;

namespace YARG.Career.Progression
{
    /// <summary>
    /// The tour road map's route: a fixed smooth curve that snakes from the bottom-left (the first venue)
    /// to the top-right (the last), in 0..1 coordinates with y pointing up. Venues sit at equal distances
    /// along it, so any number of tiers fits.
    /// </summary>
    public static class TourRoute
    {
        private static readonly (float X, float Y)[] Control =
        {
            // Three passes, like a snake: along the bottom, back along the middle, out along the top.
            // Long straight passes keep evenly spaced venues apart on the map.
            (0.04f, 0.04f),
            (0.50f, 0.02f),
            (0.96f, 0.06f),
            (0.90f, 0.48f),
            (0.48f, 0.50f),
            (0.06f, 0.54f),
            (0.14f, 0.94f),
            (0.56f, 0.97f),
            (0.96f, 0.95f),
        };

        private const int Samples = 512;

        // Points sampled evenly in curve parameter, and the arc length up to each.
        private static readonly (float X, float Y)[] SamplePoints = new (float X, float Y)[Samples + 1];
        private static readonly float[] Length = new float[Samples + 1];

        static TourRoute()
        {
            SamplePoints[0] = Curve(0f);
            for (int i = 1; i <= Samples; i++)
            {
                SamplePoints[i] = Curve(i / (float) Samples);
                float dx = SamplePoints[i].X - SamplePoints[i - 1].X;
                float dy = SamplePoints[i].Y - SamplePoints[i - 1].Y;
                Length[i] = Length[i - 1] + (float) Math.Sqrt(dx * dx + dy * dy);
            }
        }

        /// <summary>The point at fraction <paramref name="t"/> of the route's length (clamped to 0..1).</summary>
        public static (float X, float Y) PointAt(float t)
        {
            if (float.IsNaN(t) || t <= 0f)
            {
                return SamplePoints[0];
            }
            if (t >= 1f)
            {
                return SamplePoints[Samples];
            }

            float target = t * Length[Samples];
            int lo = 0, hi = Samples;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (Length[mid] < target)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }

            float span = Length[hi] - Length[lo];
            float f = span > 0f ? (target - Length[lo]) / span : 0f;
            var a = SamplePoints[lo];
            var b = SamplePoints[hi];
            return (a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f);
        }

        /// <summary>The steepest a vehicle on the road leans, in degrees.</summary>
        public const float MaxTilt = 25f;

        /// <summary>
        /// Which way a vehicle at <paramref name="t"/> faces, and how far it leans (degrees, positive = nose up),
        /// on a map <paramref name="width"/> x <paramref name="height"/> pixels. The lean is capped at
        /// <see cref="MaxTilt"/> so it never stands on its tail at the turns.
        /// </summary>
        public static (bool FacingRight, float Tilt) Heading(float t, float width, float height)
        {
            const float step = 0.004f;
            var a = PointAt(t - step);
            var b = PointAt(t + step);
            float dx = (b.X - a.X) * width;
            float dy = (b.Y - a.Y) * height;
            bool right = dx >= 0f;
            float tilt = (float) (Math.Atan2(dy, Math.Abs(dx)) * 180.0 / Math.PI);
            return (right, Math.Clamp(tilt, -MaxTilt, MaxTilt));
        }

        /// <summary><paramref name="count"/> venue positions, evenly spaced from the start to the end.</summary>
        public static (float X, float Y)[] Points(int count)
        {
            if (count <= 0)
            {
                return Array.Empty<(float X, float Y)>();
            }
            if (count == 1)
            {
                return new[] { PointAt(0f) };
            }

            var points = new (float X, float Y)[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = PointAt(i / (float) (count - 1));
            }
            return points;
        }

        // Uniform Catmull-Rom through the control points; u in 0..1 over the whole curve.
        private static (float X, float Y) Curve(float u)
        {
            int segments = Control.Length - 1;
            float s = u * segments;
            int i = Math.Min(segments - 1, (int) s);
            float t = s - i;

            var p0 = Control[Math.Max(0, i - 1)];
            var p1 = Control[i];
            var p2 = Control[i + 1];
            var p3 = Control[Math.Min(Control.Length - 1, i + 2)];

            float t2 = t * t, t3 = t2 * t;
            float x = 0.5f * (2f * p1.X + (p2.X - p0.X) * t + (2f * p0.X - 5f * p1.X + 4f * p2.X - p3.X) * t2 +
                              (3f * p1.X - p0.X - 3f * p2.X + p3.X) * t3);
            float y = 0.5f * (2f * p1.Y + (p2.Y - p0.Y) * t + (2f * p0.Y - 5f * p1.Y + 4f * p2.Y - p3.Y) * t2 +
                              (3f * p1.Y - p0.Y - 3f * p2.Y + p3.Y) * t3);
            return (Math.Clamp(x, 0f, 1f), Math.Clamp(y, 0f, 1f));
        }
    }
}
