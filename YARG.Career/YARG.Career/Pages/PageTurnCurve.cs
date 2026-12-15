namespace YARG.Career.Pages
{
    /// <summary>
    /// The shape of a career page turn. <c>t</c> is elapsed time over <see cref="Seconds"/>; values clamp to 0..1.
    /// </summary>
    public static class PageTurnCurve
    {
        public const float Seconds = 0.35f;

        /// <summary>The darkest the turning page gets.</summary>
        public const float MaxShade = 0.55f;

        /// <summary>How far the turn has gone, 0..1, eased in and out (smoothstep).</summary>
        public static float Fold(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }
            if (t >= 1f)
            {
                return 1f;
            }
            return t * t * (3f - 2f * t);
        }

        /// <summary>The darkening on the moving page.</summary>
        public static float PageShade(float t)
        {
            return Fold(t) * MaxShade;
        }

        /// <summary>The shadow at the moving edge: none at rest, strongest mid-turn.</summary>
        public static float SpineShade(float t)
        {
            float f = Fold(t);
            return MaxShade * 4f * f * (1f - f);
        }
    }
}
