using System.Collections.Generic;
using Newtonsoft.Json;
using YARG.Career.Packs;

namespace YARG.Career.Model
{
    public class TierSong
    {
        public string SongHash;
        public string Title;
        public string Artist;
        public string Year;
        public double DifficultyScore;
        public bool Passed;
        public int BestStars;
        public float BestAccuracy;

        /// <summary>Best fractional stars (e.g. 3.87); 0 on saves made before fame, which fall back to BestStars.</summary>
        public float BestExactStars;

        /// <summary>True once this setlist spot has been rerolled (on Easy, its one reroll is used).</summary>
        public bool Rerolled;

        /// <summary>How many times this spot was rerolled; each paid reroll costs more fame. 0 on older saves.</summary>
        public int Rerolls;

        /// <summary>A pack spot's accepted spellings, for re-matching; null on non-pack saves.</summary>
        public List<PackSpelling>? Spellings;

        /// <summary>
        /// A pack spot whose song the player lacked, filled with another song from their library. Spellings still
        /// name the pack's song, which replaces the stand-in once it is installed.
        /// </summary>
        public bool StandIn;

        /// <summary>False for a pack spot whose song the player does not have (SongHash is "").</summary>
        [JsonIgnore]
        public bool IsInstalled => !string.IsNullOrEmpty(SongHash);
    }
}
