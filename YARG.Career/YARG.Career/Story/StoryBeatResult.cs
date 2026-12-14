using System.Collections.Generic;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    public class StoryBeatResult
    {
        public string Text;
        public List<CastMember> NewCast = new List<CastMember>();
        public string NewSummary;
        public BandSheet Band;
        public bool FromFallback;
    }
}
