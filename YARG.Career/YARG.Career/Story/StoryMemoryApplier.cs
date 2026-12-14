using System;
using System.Linq;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    public static class StoryMemoryApplier
    {
        public static void Apply(CareerSave s, StoryRequest req, StoryBeatResult r)
        {
            var story = s.Story;
            story.Beats.Add(new StoryBeat
            {
                Kind = req.Kind,
                TierIndex = req.TierIndex,
                Text = r.Text,
                FromFallback = r.FromFallback,
            });

            if (r.NewCast != null)
            {
                foreach (var c in r.NewCast)
                {
                    if (c == null || string.IsNullOrWhiteSpace(c.Name))
                    {
                        continue;
                    }
                    if (!story.Cast.Any(e => string.Equals(e.Name, c.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        story.Cast.Add(c);
                    }
                }
            }

            if (req.Kind == StoryBeatKind.CareerIntro && r.Band != null)
            {
                story.Band = r.Band;
            }
            if (req.Kind == StoryBeatKind.TierOutro && r.NewSummary != null)
            {
                story.Summary = r.NewSummary;
            }
        }
    }
}
