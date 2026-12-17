using System;

namespace YARG.Career.Story
{
    /// <summary>
    /// The band's manager is the same man in every career, to match the manager photos and the male voice.
    /// The story AI never invents one; any band manager it returns is dropped.
    /// </summary>
    public static class StoryManager
    {
        public const string Name = "Rick Rude";

        public const string Description =
            "A smooth, long-haired rock manager in a black blazer, sunglasses pushed up on his head; " +
            "smug, fast-talking and loyal to the band.";

        /// <summary>True for the band's own manager, not a rival's (a "rival band manager" stays in the cast).</summary>
        public static bool IsBandManager(string role)
        {
            return role != null
                && role.IndexOf("manager", StringComparison.OrdinalIgnoreCase) >= 0
                && role.IndexOf("rival", StringComparison.OrdinalIgnoreCase) < 0;
        }
    }
}
