using YARG.Career.Model;

namespace YARG.Career.Story
{
    public class StoryRequest
    {
        public StoryBeatKind Kind;
        public CareerSave Save;
        public int TierIndex;
        /// <summary>Only used for SongReaction.</summary>
        public AttemptRecord LastAttempt;
    }
}
