using System;
using NUnit.Framework;
using YARG.Career.Progression;

namespace YARG.Career.UnitTests.Progression
{
    public class TourRouteTests
    {
        private static float Dist((float X, float Y) a, (float X, float Y) b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }

        [Test]
        public void PointAt_EndsAreStartAndEnd()
        {
            var a = TourRoute.PointAt(0f);
            var b = TourRoute.PointAt(1f);
            Assert.That(a.X, Is.LessThan(0.2f));
            Assert.That(a.Y, Is.LessThan(0.2f));
            Assert.That(b.X, Is.GreaterThan(0.8f));
            Assert.That(b.Y, Is.GreaterThan(0.8f));
        }

        [Test]
        public void PointAt_ClampsOutOfRange()
        {
            Assert.That(TourRoute.PointAt(-1f), Is.EqualTo(TourRoute.PointAt(0f)));
            Assert.That(TourRoute.PointAt(2f), Is.EqualTo(TourRoute.PointAt(1f)));
        }

        [Test]
        public void PointAt_StaysInsideUnitSquare()
        {
            for (int i = 0; i <= 200; i++)
            {
                var p = TourRoute.PointAt(i / 200f);
                Assert.That(p.X, Is.InRange(0f, 1f));
                Assert.That(p.Y, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Points_CountZeroOneTwo()
        {
            Assert.That(TourRoute.Points(0), Is.Empty);
            Assert.That(TourRoute.Points(-3), Is.Empty);
            Assert.That(TourRoute.Points(1), Is.EqualTo(new[] { TourRoute.PointAt(0f) }));
            Assert.That(TourRoute.Points(2), Is.EqualTo(new[] { TourRoute.PointAt(0f), TourRoute.PointAt(1f) }));
        }

        [Test]
        public void Points_EightAreEvenlySpacedAlongTheRoad()
        {
            // Arc length between consecutive pins, measured on a dense polyline.
            const int steps = 4000;
            var lengths = new float[7];
            var prev = TourRoute.PointAt(0f);
            for (int s = 1; s <= steps; s++)
            {
                float t = s / (float) steps;
                var p = TourRoute.PointAt(t);
                int seg = Math.Min(6, (int) ((t - 1e-6f) * 7f));
                lengths[seg] += Dist(prev, p);
                prev = p;
            }
            float min = float.MaxValue, max = 0f;
            foreach (var l in lengths)
            {
                min = Math.Min(min, l);
                max = Math.Max(max, l);
            }
            Assert.That(max / min, Is.LessThan(1.05f));
        }

        [Test]
        public void Points_TwelveDontCrowd()
        {
            var p = TourRoute.Points(12);
            Assert.That(p.Length, Is.EqualTo(12));
            for (int i = 1; i < p.Length; i++)
            {
                Assert.That(Dist(p[i - 1], p[i]), Is.GreaterThan(0.06f));
            }
        }

        // The map's road area is about 1000 x 515 px; a pin at 80% is 160 x 200 px.
        [Test]
        public void Points_EightPinsDontOverlapOnTheMap()
        {
            var p = TourRoute.Points(8);
            for (int i = 0; i < p.Length; i++)
            {
                for (int j = i + 1; j < p.Length; j++)
                {
                    bool apart = Math.Abs(p[i].X - p[j].X) * 1000f >= 160f || Math.Abs(p[i].Y - p[j].Y) * 515f >= 200f;
                    Assert.That(apart, Is.True, $"venues {i + 1} and {j + 1} overlap");
                }
            }
        }

        // The bus drives the first pass (along the bottom) to the right, the middle pass back to the left.
        [Test]
        public void Heading_FacesTheWayTheRoadGoes()
        {
            Assert.That(TourRoute.Heading(0.1f, 1000f, 515f).FacingRight, Is.True);
            Assert.That(TourRoute.Heading(0.5f, 1000f, 515f).FacingRight, Is.False);
            Assert.That(TourRoute.Heading(0.9f, 1000f, 515f).FacingRight, Is.True);
        }

        [Test]
        public void Heading_TiltStaysGentleOnTheTurns()
        {
            for (int i = 0; i <= 100; i++)
            {
                float tilt = TourRoute.Heading(i / 100f, 1000f, 515f).Tilt;
                Assert.That(Math.Abs(tilt), Is.LessThanOrEqualTo(TourRoute.MaxTilt), $"t={i / 100f}");
            }
        }

        [Test]
        public void Heading_FlatRoadIsNearlyLevel()
        {
            Assert.That(Math.Abs(TourRoute.Heading(0.1f, 1000f, 515f).Tilt), Is.LessThan(6f));
        }
    }
}
