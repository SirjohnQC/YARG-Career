using System;
using System.Linq;
using YARG.Career.Model;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.Progression
{
    /// <summary>
    /// The band's fame, always calculated from each song's best result, never stored. Medium and up only.
    /// See docs/superpowers/specs/2026-12-15-career-fame-design.md.
    /// </summary>
    public static class Fame
    {
        /// <summary>The average a band should keep to get booked at the next venue.</summary>
        public const float TargetStars = 3.5f;

        /// <summary>Unrounded fame for a result: 100 at 5 stars, falling off steeply (cubed).</summary>
        public static float Curve(float stars)
        {
            float s = Math.Clamp(stars, 0f, 5f) / 5f;
            return 100f * s * s * s;
        }

        public static int SongFame(float stars)
        {
            return (int) Math.Round(Curve(stars), MidpointRounding.AwayFromZero);
        }

        /// <summary>A song's best fractional stars; or the whole-star best saved before fame if higher; 0 if never passed.</summary>
        public static float BestStars(TierSong s)
        {
            if (s == null || !s.Passed)
            {
                return 0f;
            }
            // Max, so a pre-fame whole-star best is never lowered by a later, smaller exact result.
            return Math.Max(s.BestExactStars, s.BestStars);
        }

        /// <summary>The band's fame: everything earned, less what was spent on rerolls.</summary>
        public static int BandFame(CareerSave save)
        {
            return Math.Max(0, Earned(save) - save.FameSpent);
        }

        /// <summary>Fame earned by every song's best result, before any spending.</summary>
        public static int Earned(CareerSave save)
        {
            int total = 0;
            foreach (var tier in save.Tiers)
            {
                foreach (var song in tier.Songs)
                {
                    total += SongFame(BestStars(song));
                }
                if (tier.Encore != null)
                {
                    total += SongFame(BestStars(tier.Encore));
                }
            }
            return total;
        }

        public static bool Applies(CareerSave save)
        {
            return save != null && save.Difficulty >= CoreDifficulty.Medium;
        }

        /// <summary>Fame needed to get booked at <paramref name="tierIndex"/>: a 3.5-star average over every installed song before it.</summary>
        public static int Required(CareerSave save, int tierIndex)
        {
            int songs = 0;
            for (int i = 0; i < tierIndex && i < save.Tiers.Count; i++)
            {
                // Only installed spots: a pack song the player lacks cannot earn fame.
                var tier = save.Tiers[i];
                songs += tier.Songs.Count(s => s.IsInstalled) + (tier.Encore != null && tier.Encore.IsInstalled ? 1 : 0);
            }
            return (int) Math.Round(Curve(TargetStars) * songs, MidpointRounding.AwayFromZero);
        }

        /// <summary>The locked venue right after an open, completed one (waiting on fame), or -1. A locked pack venue with nothing installed reads as complete, so it must be open to count.</summary>
        public static int WaitingTier(CareerSave save)
        {
            for (int n = 1; n < save.Tiers.Count; n++)
            {
                if (!save.Tiers[n].Unlocked && save.Tiers[n - 1].Unlocked && CareerProgress.IsTierComplete(save.Tiers[n - 1]))
                {
                    return n;
                }
            }
            return -1;
        }

        /// <summary>The venue the band is working toward: the waiting one, else the first locked one, else -1.</summary>
        public static int NextGoalTier(CareerSave save)
        {
            int waiting = WaitingTier(save);
            if (waiting >= 0)
            {
                return waiting;
            }
            for (int n = 0; n < save.Tiers.Count; n++)
            {
                if (!save.Tiers[n].Unlocked)
                {
                    return n;
                }
            }
            return -1;
        }

        /// <summary>A word for the story's tone: fame against a 3.5-star average over the songs passed so far.</summary>
        public static string? Reputation(CareerSave save)
        {
            if (!Applies(save))
            {
                return null;
            }
            int passed = 0;
            foreach (var tier in save.Tiers)
            {
                foreach (var song in tier.Songs)
                {
                    passed += song.Passed ? 1 : 0;
                }
                passed += tier.Encore != null && tier.Encore.Passed ? 1 : 0;
            }
            if (passed == 0)
            {
                return null;
            }
            float ratio = BandFame(save) / (Curve(TargetStars) * passed);
            if (ratio < 0.6f) return "shaky";
            if (ratio < 0.9f) return "scraping by";
            if (ratio < 1.2f) return "solid";
            if (ratio < 1.6f) return "buzzing";
            return "hot";
        }

        /// <summary>What one reroll of a spot costs: free on Easy (no fame there), else 50, 100, 150... per spot.</summary>
        public static int RerollCost(CareerSave save, TierSong slot)
        {
            if (!Applies(save))
            {
                return 0;
            }
            int done = Math.Max(slot.Rerolls, slot.Rerolled ? 1 : 0);
            return RerollStep * (done + 1);
        }

        public const int RerollStep = 50;

        /// <summary>Fame above what the next locked venue needs (all of it once every venue is open); never negative.</summary>
        public static int Spare(CareerSave save)
        {
            int goal = NextGoalTier(save);
            int need = goal >= 0 ? Required(save, goal) : 0;
            return Math.Max(0, BandFame(save) - need);
        }

        /// <summary>
        /// True when the band can pay for a reroll of <paramref name="slot"/> from spare fame, after the old song's
        /// fame goes too: a reroll never costs a booking. Always true on Easy.
        /// </summary>
        public static bool CanAffordReroll(CareerSave save, TierSong slot)
        {
            int cost = RerollCost(save, slot);
            if (cost == 0)
            {
                return true;
            }
            int lost = SongFame(BestStars(slot));
            return Spare(save) - lost >= cost;
        }

        /// <summary>A passed song still under four stars: worth replaying for fame.</summary>
        public static bool RoomToGrow(TierSong s)
        {
            return s != null && s.Passed && BestStars(s) < 4f;
        }
    }
}
