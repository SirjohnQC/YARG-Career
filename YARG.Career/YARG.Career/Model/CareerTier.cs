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
    }
}
