using System.Collections.Generic;

namespace YARG.Career.Model
{
    public class CareerTier
    {
        public int DefinitionIndex;
        public string Name;
        public string Theme;
        public string VenueFile;
        public List<TierSong> Songs = new List<TierSong>();
        public TierSong Encore;
        public bool Unlocked;

        /// <summary>Set by a reroll so an encore that was open stays open.</summary>
        public bool EncoreKeptOpen;

        /// <summary>Set by a reroll so a tier that was complete stays complete.</summary>
        public bool CompletedKept;
    }
}
