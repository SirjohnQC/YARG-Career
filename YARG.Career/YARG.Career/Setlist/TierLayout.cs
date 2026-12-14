using System;

namespace YARG.Career.Setlist
{
    public static class TierLayout
    {
        public const int MaxTiers = 8;
        public const int MinTiers = 3;
        public const int SongsPerTier = 5;
        public const double MaxLengthSeconds = 600;

        private static readonly int[][] Table =
        {
            new[] { 0, 5, 7 },
            new[] { 0, 2, 5, 7 },
            new[] { 0, 2, 4, 6, 7 },
            new[] { 0, 1, 3, 5, 6, 7 },
            new[] { 0, 1, 2, 3, 5, 6, 7 },
            new[] { 0, 1, 2, 3, 4, 5, 6, 7 },
        };

        /// <summary>Number of tiers for a given eligible-song count; 0 if fewer than 15.</summary>
        public static int TierCount(int eligibleSongs)
        {
            int n = eligibleSongs / SongsPerTier;
            if (n < MinTiers)
            {
                return 0;
            }
            return Math.Min(n, MaxTiers);
        }

        /// <summary>Indices into the 8 tier definitions, always starting at 0 (garage) and ending at 7 (stadium).</summary>
        public static int[] DefinitionIndices(int tierCount)
        {
            if (tierCount < MinTiers || tierCount > MaxTiers)
            {
                throw new ArgumentOutOfRangeException(nameof(tierCount));
            }
            return (int[]) Table[tierCount - MinTiers].Clone();
        }
    }
}
