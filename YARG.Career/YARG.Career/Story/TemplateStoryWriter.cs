using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    /// <summary>Deterministic canned story text. Never throws on a minimal request.</summary>
    public class TemplateStoryWriter : IStoryWriter
    {
        public Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct)
        {
            return Task.FromResult(Write(r));
        }

        private static StoryBeatResult Write(StoryRequest r)
        {
            var save = r?.Save;
            string band = Or(save?.BandName, "The Band");

            CareerTier tier = null;
            if (save?.Tiers != null && r != null && r.TierIndex >= 0 && r.TierIndex < save.Tiers.Count)
            {
                tier = save.Tiers[r.TierIndex];
            }
            string venue = Or(tier?.Name, "the local club");
            string song = Or(r?.LastAttempt?.Title, null)
                          ?? Or(tier?.Songs != null && tier.Songs.Count > 0 ? tier.Songs[0]?.Title : null, "the next song");
            if (r?.Kind == StoryBeatKind.EncoreIntro)
            {
                song = Or(tier?.Encore?.Title, song);
            }
            bool passed = r?.LastAttempt != null && r.LastAttempt.Passed;

            var result = new StoryBeatResult { FromFallback = true };
            switch (r?.Kind ?? StoryBeatKind.TierIntro)
            {
                case StoryBeatKind.CareerIntro:
                    result.Text = $"{band} piles into a rusty van with three amps and a dream. " +
                                  "Your new manager, Sal Moreno, swears the big time is one good gig away, " +
                                  "while rivals Neon Static are already packing the best venues in town. Time to plug in.";
                    result.NewCast.Add(new CastMember
                    {
                        Name = StoryLimits.Clean("Sal Moreno", StoryLimits.CastName),
                        Role = StoryLimits.Clean("Manager", StoryLimits.CastRole),
                        Description = StoryLimits.Clean("A fast-talking promoter with a pager and big plans.", StoryLimits.CastDescription),
                    });
                    result.NewCast.Add(new CastMember
                    {
                        Name = StoryLimits.Clean("Neon Static", StoryLimits.CastName),
                        Role = StoryLimits.Clean("Rival", StoryLimits.CastRole),
                        Description = StoryLimits.Clean("A slick rival band with matching jackets and a lot of confidence.", StoryLimits.CastDescription),
                    });
                    var members = new Dictionary<string, string>();
                    AddMember(members, "Vocals", "Dani Reyes");
                    AddMember(members, "Guitar", "Mick Tanaka");
                    AddMember(members, "Bass", "Lou Brandt");
                    AddMember(members, "Drums", "Gus Okafor");
                    result.Band = new BandSheet
                    {
                        Origin = StoryLimits.Clean(band + " formed in a cramped garage on the edge of town.", StoryLimits.BandOrigin),
                        Members = members,
                    };
                    break;
                case StoryBeatKind.TierIntro:
                    result.Text = $"{band} rolls up to {venue}. The crowd is loud, the amps are warm, " +
                                  $"and the setlist starts with {song}. Make it count.";
                    break;
                case StoryBeatKind.SongReaction:
                    result.Text = passed
                        ? $"{band} nails {song} and the crowd at {venue} roars. That is how it is done."
                        : $"{song} falls apart halfway through. The crowd at {venue} winces, but {band} shakes it off. Try again.";
                    break;
                case StoryBeatKind.EncoreIntro:
                    result.Text = $"The crowd at {venue} will not let {band} leave. They chant for one more, and {song} is the one.";
                    break;
                case StoryBeatKind.ManagerWall:
                {
                    string next = Or(tier?.Name, "The next venue");
                    result.Text = StoryPromptBuilder.Capitalize(StoryPromptBuilder.ManagerName(save)) +
                        $" hangs up and shakes their head. \"{next} says you're not ready. Go back and tighten up those sets.\"";
                    break;
                }
                case StoryBeatKind.ManagerCallback:
                {
                    string next = Or(tier?.Name, "The next venue");
                    result.Text = StoryPromptBuilder.Capitalize(StoryPromptBuilder.ManagerName(save)) +
                        $" bursts in waving the phone. \"{next} called back. You're booked!\"";
                    break;
                }
                case StoryBeatKind.TierOutro:
                    result.Text = $"{band} wraps up at {venue} with ringing ears and a bigger name. The next stage is waiting.";
                    break;
            }

            result.Text = StoryLimits.Clean(result.Text,
                result.Text.Length > 0 && r?.Kind == StoryBeatKind.SongReaction ? StoryLimits.SongReactionText : StoryLimits.DefaultText);
            return result;
        }

        private static void AddMember(Dictionary<string, string> members, string role, string name)
        {
            string r = StoryLimits.Clean(role, StoryLimits.MemberField);
            string n = StoryLimits.Clean(name, StoryLimits.MemberField);
            if (r != null && n != null && members.Count < StoryLimits.MaxMembers)
            {
                members[r] = n;
            }
        }

        private static string Or(string s, string fallback)
        {
            return string.IsNullOrWhiteSpace(s) ? fallback : s.Trim();
        }
    }
}
