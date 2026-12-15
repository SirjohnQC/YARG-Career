using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    /// <summary>
    /// Which career sound file plays: the venue's win sound for a star count, and the fail voice line
    /// ("ah man", or "ah man again" when the band has failed this song before). Names are without extension.
    /// </summary>
    public static class CareerSoundNames
    {
        // venue<n>_<a>[-<b>][-]star[s], e.g. venue1_2-3-stars, venue1_4-5star, venue2_1-star, venue2_1star.
        private static readonly Regex WinName = new Regex(@"^venue([1-9][0-9]*)_([0-5])(?:-([0-5]))?-?stars?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Reads a win-sound name: its 1-based venue and the star range it covers.</summary>
        public static bool TryParseWin(string nameWithoutExtension, out int venue, out int minStars, out int maxStars)
        {
            venue = minStars = maxStars = 0;
            if (nameWithoutExtension == null)
            {
                return false;
            }
            var m = WinName.Match(nameWithoutExtension);
            if (!m.Success)
            {
                return false;
            }
            int lo = m.Groups[2].Value[0] - '0';
            int hi = m.Groups[3].Success ? m.Groups[3].Value[0] - '0' : lo;
            if (lo > hi || !int.TryParse(m.Groups[1].Value, out int v))
            {
                return false;
            }
            venue = v;
            minStars = lo;
            maxStars = hi;
            return true;
        }

        /// <summary>
        /// The win sound for a gig at <paramref name="tierIndex"/> (0-based) with <paramref name="stars"/>, or null.
        /// When several ranges cover it, the narrowest wins; on a tie, the ordinal-first name.
        /// </summary>
        public static string PickWin(IEnumerable<string> namesWithoutExtension, int tierIndex, int stars)
        {
            if (namesWithoutExtension == null)
            {
                return null;
            }
            stars = System.Math.Min(stars, 5); // gold stars (6) count as a 5-star pass
            string best = null;
            int bestWidth = int.MaxValue;
            foreach (var name in namesWithoutExtension)
            {
                if (!TryParseWin(name, out int venue, out int lo, out int hi) || venue != tierIndex + 1 ||
                    stars < lo || stars > hi)
                {
                    continue;
                }
                int width = hi - lo;
                if (width < bestWidth || (width == bestWidth && string.CompareOrdinal(name, best) < 0))
                {
                    best = name;
                    bestWidth = width;
                }
            }
            return best;
        }

        /// <summary>
        /// Whether a pass gets the one combined "five stars and a new high score" line instead of the venue's win
        /// sound plus YARG's "High score!" voice, which would talk over each other. Gold stars (6) count.
        /// </summary>
        public static bool IsFiveStarHighScore(int stars, bool isHighScore)
        {
            return stars >= 5 && isHighScore;
        }

        /// <summary>
        /// The fail line for <paramref name="songHash"/>. The current failed attempt is expected to be in the
        /// history already, so "again" means two or more failed attempts at this song.
        /// </summary>
        public static string PickFail(IEnumerable<AttemptRecord> history, string songHash, string voice)
        {
            int fails = 0;
            if (history != null)
            {
                foreach (var a in history)
                {
                    if (a != null && !a.Passed && string.Equals(a.SongHash, songHash, StringComparison.Ordinal))
                    {
                        fails++;
                    }
                }
            }
            return (fails >= 2 ? "ah_man_again_" : "ah_man_") + voice;
        }
    }
}
