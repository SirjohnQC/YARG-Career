using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YARG.Core;

namespace YARG.Career.Model
{
    public class CareerSave
    {
        public int Version = 1;
        public int Slot;
        public Guid ProfileId;
        public string BandName;
        public Instrument Instrument;
        public Difficulty Difficulty;
        public int Seed;
        /// <summary>Song hashes the career was built from; null = the whole library.</summary>
        public List<string> SongPool = null;
        public List<CareerTier> Tiers = new List<CareerTier>();
        public StoryMemory Story = new StoryMemory();
        public long Cash = 0;
        public List<string> Inventory = new List<string>();
        public JObject BossProgress = null;
        public DateTime CreatedAt;

        // Gig look: built-in preset Guids; Guid.Empty = use the profile's own.
        public Guid LookTheme;
        public Guid LookColors;
        public Guid LookCamera;

        /// <summary>The band's voice for spoken lines; see <see cref="CareerVoice"/>. Old saves load as male.</summary>
        public string Voice = CareerVoice.Male;

        /// <summary>Fame spent on rerolls; it comes off the band's fame. 0 on older saves.</summary>
        public int FameSpent;

        /// <summary>The career pack this career was built from; null = a stock (random setlist) career.</summary>
        public string? PackName;

        /// <summary>File name of the pack, for re-matching songs on load.</summary>
        public string? PackFile;

        [JsonIgnore]
        public bool IsPack => PackName != null;

        /// <summary>Index of the last unlocked tier, or 0 if none are unlocked.</summary>
        [JsonIgnore]
        public int CurrentTierIndex
        {
            get
            {
                for (int i = Tiers.Count - 1; i >= 0; i--)
                {
                    if (Tiers[i].Unlocked)
                    {
                        return i;
                    }
                }
                return 0;
            }
        }
    }
}
