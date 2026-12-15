using System;

namespace YARG.Career.Pages
{
    /// <summary>Where one vertical strip of a turning page lands on screen, and how lit it is.</summary>
    public readonly struct PageCurlPoint
    {
        /// <summary>Projected x across the screen, 0 = left edge, 1 = right edge.</summary>
        public readonly float X;

        /// <summary>Height scale about the screen's middle: above 1 the strip has lifted toward the viewer.</summary>
        public readonly float Scale;

        /// <summary>Brightness to multiply the strip by, 0..1.</summary>
        public readonly float Light;

        public PageCurlPoint(float x, float scale, float light)
        {
            X = x;
            Scale = scale;
            Light = light;
        }
    }

    /// <summary>
    /// A page bending off a spine like paper. The page is a strip of width 1 hinged at the spine; along it the
    /// bend angle grows from the spine angle <c>θ</c> by <c>k</c> per page width, so the free edge leads and
    /// curls toward the viewer. A pinhole eye in front of the screen's middle gives the perspective.
    /// Forward hinges at the left edge; back is its mirror, hinged at the right edge.
    /// </summary>
    public static class PageCurl
    {
        /// <summary>The page's hardest bend, a third of the way through the turn, in radians per page width.</summary>
        public const float Curl = 1.2f;

        /// <summary>The eye's distance from the screen, in page widths. Smaller means stronger perspective.</summary>
        public const float Eye = 4f;

        /// <summary>How much darker the back of the page reads than its front.</summary>
        public const float BackTint = 0.6f;

        /// <param name="u">Where the strip sits on the flat page, 0 = left edge, 1 = right edge.</param>
        /// <param name="fold">How far the turn has gone, 0..1 (<see cref="PageTurnCurve.Fold"/>).</param>
        /// <param name="forward">True hinges at the left edge; false hinges at the right.</param>
        public static PageCurlPoint At(float u, float fold, bool forward)
        {
            double f = Math.Clamp(fold, 0f, 1f);
            double s = forward ? u : 1.0 - u; // distance from the spine along the page

            double theta = Math.PI / 2.0 * f;
            // Bends early, then relaxes as it lands, so the page stays on screen for most of the turn.
            double k = Curl * 6.75 * f * (1.0 - f) * (1.0 - f);
            double phi = theta + k * s;

            double x, z;
            if (Math.Abs(k) < 1e-6)
            {
                x = s * Math.Cos(theta);
                z = s * Math.Sin(theta);
            }
            else
            {
                x = (Math.Sin(phi) - Math.Sin(theta)) / k;
                z = (Math.Cos(theta) - Math.Cos(phi)) / k;
            }

            double scale = Eye / (Eye - z);
            double px = 0.5 + ((forward ? x : 1.0 - x) - 0.5) * scale;

            double c = Math.Cos(phi);
            double light = 1.0 - PageTurnCurve.MaxShade * (1.0 - Math.Abs(c));
            if (c < 0.0)
            {
                light *= BackTint;
            }

            return new PageCurlPoint((float) px, (float) scale, (float) light);
        }
    }
}
