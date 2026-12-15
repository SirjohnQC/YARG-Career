using NUnit.Framework;
using YARG.Career.Pages;

namespace YARG.Career.UnitTests.Pages
{
    public class PageCurlTests
    {
        [Test]
        public void AtRest_ThePageIsFlatAndFullyLit()
        {
            foreach (bool forward in new[] { true, false })
            {
                for (int i = 0; i <= 10; i++)
                {
                    float u = i / 10f;
                    var p = PageCurl.At(u, 0f, forward);
                    Assert.That(p.X, Is.EqualTo(u).Within(1e-5));
                    Assert.That(p.Scale, Is.EqualTo(1f).Within(1e-5));
                    Assert.That(p.Light, Is.EqualTo(1f).Within(1e-5));
                }
            }
        }

        [Test]
        public void Forward_EndsWithThePageOffTheLeftEdge()
        {
            for (int i = 0; i <= 10; i++)
            {
                Assert.That(PageCurl.At(i / 10f, 1f, true).X, Is.LessThanOrEqualTo(1e-4f));
            }
        }

        [Test]
        public void Back_EndsWithThePageOffTheRightEdge()
        {
            for (int i = 0; i <= 10; i++)
            {
                Assert.That(PageCurl.At(i / 10f, 1f, false).X, Is.GreaterThanOrEqualTo(1f - 1e-4f));
            }
        }

        [Test]
        public void TheSpineNeverMoves()
        {
            for (int i = 0; i <= 10; i++)
            {
                float f = i / 10f;
                Assert.That(PageCurl.At(0f, f, true).X, Is.EqualTo(0f).Within(1e-4));
                Assert.That(PageCurl.At(1f, f, false).X, Is.EqualTo(1f).Within(1e-4));
            }
        }

        [Test]
        public void MidTurn_TheFreeEdgeLiftsTowardTheViewer()
        {
            Assert.That(PageCurl.At(1f, 0.4f, true).Scale, Is.GreaterThan(1.05f));
            Assert.That(PageCurl.At(0f, 0.4f, false).Scale, Is.GreaterThan(1.05f));
        }

        [Test]
        public void MidTurn_TheCurlIsShaded()
        {
            var p = PageCurl.At(0.8f, 0.4f, true);
            Assert.That(p.Light, Is.LessThan(0.95f));
            Assert.That(p.Light, Is.GreaterThan(0f));
        }

        [Test]
        public void Back_MirrorsForward()
        {
            for (int i = 0; i <= 10; i++)
            {
                float u = i / 10f;
                for (int j = 0; j <= 10; j++)
                {
                    float f = j / 10f;
                    var fwd = PageCurl.At(1f - u, f, true);
                    var back = PageCurl.At(u, f, false);
                    Assert.That(back.X, Is.EqualTo(1f - fwd.X).Within(1e-4));
                    Assert.That(back.Scale, Is.EqualTo(fwd.Scale).Within(1e-4));
                    Assert.That(back.Light, Is.EqualTo(fwd.Light).Within(1e-4));
                }
            }
        }

        [Test]
        public void LightStaysInRangeThroughTheTurn()
        {
            for (int i = 0; i <= 20; i++)
            {
                for (int j = 0; j <= 20; j++)
                {
                    var p = PageCurl.At(i / 20f, j / 20f, true);
                    Assert.That(p.Light, Is.InRange(0f, 1f));
                    Assert.That(p.Scale, Is.InRange(0.5f, 2f));
                }
            }
        }
    }
}
