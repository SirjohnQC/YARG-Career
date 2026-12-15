using System.Collections.Generic;

namespace YARG.Career.Model
{
    public enum StoryBeatKind
    {
        CareerIntro,
        TierIntro,
        SongReaction,
        EncoreIntro,
        TierOutro,
        // Appended so saved ints keep their meaning.
        /// <summary>The manager says the next venue won't book the band yet (short on fame).</summary>
        ManagerWall,
        /// <summary>The manager says the waiting venue called back: the band is booked.</summary>
        ManagerCallback,
    }

    public class BandSheet
    {
        public string Origin;
        // role -> name
        public Dictionary<string, string> Members = new Dictionary<string, string>();
    }

    public class CastMember
    {
        public string Name;
        public string Role;
        public string Description;
    }

    public class StoryBeat
    {
        public StoryBeatKind Kind;
        public int TierIndex;
        public string Text;
        public bool FromFallback;
    }

    public class StoryMemory
    {
        public BandSheet Band;
        public List<CastMember> Cast = new List<CastMember>();
        public string Summary = "";
        public List<AttemptRecord> History = new List<AttemptRecord>();
        public List<StoryBeat> Beats = new List<StoryBeat>();
    }
}
