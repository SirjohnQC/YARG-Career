using NUnit.Framework;
using YARG.Career.Pages;

namespace YARG.Career.UnitTests.Pages
{
    public class PageTurnCurveTests
    {
        [Test]
        public void Seconds_IsAboutAThirdOfASecond()
        {
            Assert.That(PageTurnCurve.Seconds, Is.EqualTo(0.35f));
        }

        [Test]
        public void Fold_RunsFromZeroToOneAndClamps()
        {
            Assert.That(PageTurnCurve.Fold(0f), Is.EqualTo(0f));
            Assert.That(PageTurnCurve.Fold(1f), Is.EqualTo(1f));
            Assert.That(PageTurnCurve.Fold(-1f), Is.EqualTo(0f));
            Assert.That(PageTurnCurve.Fold(2f), Is.EqualTo(1f));
            Assert.That(PageTurnCurve.Fold(0.5f), Is.EqualTo(0.5f).Within(1e-5));
        }

        [Test]
        public void Fold_NeverGoesBackwards()
        {
            float last = PageTurnCurve.Fold(0f);
            for (int i = 1; i <= 100; i++)
            {
                float f = PageTurnCurve.Fold(i / 100f);
                Assert.That(f, Is.GreaterThanOrEqualTo(last));
                last = f;
            }
        }

        [Test]
        public void PageShade_DarkensToMaxShade()
        {
            Assert.That(PageTurnCurve.PageShade(0f), Is.EqualTo(0f));
            Assert.That(PageTurnCurve.PageShade(1f), Is.EqualTo(0.55f).Within(1e-5));
        }

        [Test]
        public void SpineShade_IsZeroAtTheEndsAndPeaksMidTurn()
        {
            Assert.That(PageTurnCurve.SpineShade(0f), Is.EqualTo(0f));
            Assert.That(PageTurnCurve.SpineShade(1f), Is.EqualTo(0f));
            Assert.That(PageTurnCurve.SpineShade(0.5f), Is.EqualTo(0.55f).Within(1e-5));
        }
    }
}
