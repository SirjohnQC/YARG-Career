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
                    string name = c == null ? null : StoryLimits.Clean(c.Name, StoryLimits.CastName);
                    if (name == null || StoryManager.IsBandManager(c.Role))
                    {
                        continue; // the band's manager is fixed (StoryManager)
                    }
                    if (story.Cast.Count >= StoryLimits.MaxCast)
                    {
                        break;
                    }
                    if (!story.Cast.Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)))
                    {
                        story.Cast.Add(new CastMember
                        {
                            Name = name,
                            Role = StoryLimits.Clean(c.Role, StoryLimits.CastRole) ?? "",
                            Description = StoryLimits.Clean(c.Description, StoryLimits.CastDescription) ?? "",
                        });
                    }
                }
            }

            if (req.Kind == StoryBeatKind.CareerIntro && r.Band != null)
            {
                story.Band = r.Band;
            }
            if (req.Kind == StoryBeatKind.TierOutro)
            {
                string summary = StoryLimits.Clean(r.NewSummary, StoryLimits.Summary);
                if (summary != null)
                {
                    story.Summary = summary;
                }
            }
        }
    }
}
