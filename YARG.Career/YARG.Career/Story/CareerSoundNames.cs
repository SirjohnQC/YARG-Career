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
        // (venue<n>|any)_<a>[-<b>][-]star[s][_<take>][_male|_female], e.g. venue1_2-3-stars, any_2-4-stars_3_female.
        // A line tagged with a voice plays only for that voice; an untagged line plays for both.
        // "any" plays at every venue; a venue's own line beats it. Takes of the same range are picked at random.
        private static readonly Regex WinName = new Regex(
            @"^(?:venue([1-9][0-9]*)|any)_([0-5])(?:-([0-5]))?-?stars?(?:_[0-9]+)?(?:_(male|female))?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Reads a win-sound name: its 1-based venue (0 for "any") and the star range it covers.</summary>
        public static bool TryParseWin(string nameWithoutExtension, out int venue, out int minStars, out int maxStars)
        {
            return TryParseWin(nameWithoutExtension, out venue, out minStars, out maxStars, out _);
        }

        /// <summary>As above, plus the line's voice ("male"/"female"), or null when it has no voice tag.</summary>
        public static bool TryParseWin(string nameWithoutExtension, out int venue, out int minStars, out int maxStars,
            out string voice)
        {
            venue = minStars = maxStars = 0;
            voice = null;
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
            int v = 0;
            if (lo > hi || (m.Groups[1].Success && !int.TryParse(m.Groups[1].Value, out v)))
            {
                return false;
            }
            venue = v;
            voice = m.Groups[4].Success ? m.Groups[4].Value.ToLowerInvariant() : null;
            minStars = lo;
            maxStars = hi;
            return true;
        }

        /// <summary>
        /// The win sound for a gig at <paramref name="tierIndex"/> (0-based) with <paramref name="stars"/>, or null.
        /// The venue's own lines beat "any" lines. When several ranges cover it, the narrowest wins; among equal
        /// matches (takes) <paramref name="rng"/> picks one, or the ordinal-first name when it is null. Lines tagged
        /// with another <paramref name="voice"/> are skipped.
        /// </summary>
        public static string PickWin(IEnumerable<string> namesWithoutExtension, int tierIndex, int stars,
            Random rng = null, string voice = null)
        {
            if (namesWithoutExtension == null)
            {
                return null;
            }
            stars = Math.Min(stars, 5); // gold stars (6) count as a 5-star pass
            var best = new List<string>();
            bool bestOwn = false;
            int bestWidth = int.MaxValue;
            foreach (var name in namesWithoutExtension)
            {
                if (!TryParseWin(name, out int venue, out int lo, out int hi, out string lineVoice) ||
                    (venue != 0 && venue != tierIndex + 1) || stars < lo || stars > hi ||
                    (voice != null && lineVoice != null && !string.Equals(voice, lineVoice, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }
                bool own = venue != 0;
                int width = hi - lo;
                if (own != bestOwn ? own : width < bestWidth)
                {
                    best.Clear();
                    bestOwn = own;
                    bestWidth = width;
                }
                if (own == bestOwn && width == bestWidth)
                {
                    best.Add(name);
                }
            }
            if (best.Count == 0)
            {
                return null;
            }
            best.Sort(string.CompareOrdinal);
            return rng == null ? best[0] : best[rng.Next(best.Count)];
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
