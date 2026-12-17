using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using YARG.Career.Model;
using YARG.Career.Progression;

namespace YARG.Career.Story
{
    public static class StoryPromptBuilder
    {
        private const int HistoryCount = 5;

        private const string SystemPrompt =
            "You are the narrator of a playful, PG-13 rock-and-roll career story set in the early 2000s. " +
            "Address the band in the second person (\"you\"). Keep the tone fun, punchy and period-appropriate. " +
            "Reply with ONLY a JSON object, no markdown, in exactly this shape: " +
            "{\"text\": string, \"newCast\": [{\"name\": string, \"role\": string, \"description\": string}], " +
            "\"summary\": string or null, \"band\": {\"origin\": string, \"members\": {role: name}} or null}. " +
            "\"text\" is the story passage to show the player. " +
            "\"newCast\" lists only brand-new recurring characters you introduce (otherwise an empty array); " +
            "every new cast member needs a one-sentence description. " +
            "The band performs the listed setlist songs, which are by the artists shown. " +
            "Never claim the band wrote them, and never change a song's artist. " +
            "Set \"band\" only for the career intro; otherwise null. " +
            "Set \"summary\" only after a tier outro, as a rewrite of the whole story summary in at most 120 words; otherwise null.";

        public static (string System, string User) Build(StoryRequest r)
        {
            var save = r.Save;
            var story = save.Story;
            var sb = new StringBuilder();

            sb.AppendLine("Band name: " + save.BandName);
            if (story.Band != null)
            {
                sb.AppendLine("Origin: " + story.Band.Origin);
                if (story.Band.Members != null && story.Band.Members.Count > 0)
                {
                    sb.AppendLine("Members: " + string.Join(", ", story.Band.Members.Select(m => m.Key + ": " + m.Value)));
                }
            }
            else
            {
                sb.AppendLine("Band: not yet formed (no origin or members decided).");
            }

            // The manager is fixed; an older save's AI-made band manager is left out so the story never names two.
            sb.AppendLine("Cast:");
            sb.AppendLine("- " + StoryManager.Name + " (the band's manager): " + StoryManager.Description);
            foreach (var c in story.Cast)
            {
                if (!StoryManager.IsBandManager(c.Role))
                {
                    sb.AppendLine("- " + c.Name + " (" + c.Role + "): " + c.Description);
                }
            }

            sb.AppendLine("Story so far: " + (string.IsNullOrWhiteSpace(story.Summary) ? "nothing yet." : story.Summary));
            string? reputation = Fame.Reputation(save);
            if (reputation != null)
            {
                sb.AppendLine("Reputation: " + reputation);
            }

            var recent = story.History.Skip(System.Math.Max(0, story.History.Count - HistoryCount)).ToList();
            if (recent.Count > 0)
            {
                sb.AppendLine("Recent attempts:");
                foreach (var a in recent)
                {
                    sb.AppendLine("- " + Describe(a));
                }
            }

            CareerTier tier = r.TierIndex >= 0 && r.TierIndex < save.Tiers.Count ? save.Tiers[r.TierIndex] : null;
            if (tier != null)
            {
                sb.AppendLine("Venue: " + tier.Name + " (theme: " + tier.Theme + ")");
                sb.AppendLine("Setlist:");
                foreach (var s in tier.Songs)
                {
                    sb.AppendLine("- " + Format(s));
                }
                if (tier.Encore != null)
                {
                    sb.AppendLine("- " + Format(tier.Encore) + " (encore)");
                }
            }

            sb.AppendLine();
            sb.AppendLine(Instruction(r));
            return (SystemPrompt, sb.ToString());
        }

        /// <summary>The band's manager: always <see cref="StoryManager.Name"/>, whatever an older save's cast says.</summary>
        public static string ManagerName(CareerSave? save)
        {
            return StoryManager.Name;
        }

        public static string Capitalize(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string VenueName(StoryRequest r)
        {
            var tiers = r.Save.Tiers;
            return r.TierIndex >= 0 && r.TierIndex < tiers.Count && !string.IsNullOrWhiteSpace(tiers[r.TierIndex].Name)
                ? tiers[r.TierIndex].Name
                : "the next venue";
        }

        private static string Format(TierSong s)
        {
            string line = s.Title + " \u2013 " + s.Artist;
            if (!string.IsNullOrWhiteSpace(s.Year))
            {
                line += " (" + s.Year + ")";
            }
            return line;
        }

        private static string Describe(AttemptRecord a)
        {
            string outcome = a.Passed
                ? "passed"
                : "failed at " + (a.PercentReached * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
            return a.Title + (a.IsEncore ? " (encore)" : "") + ": " + outcome +
                ", " + a.Stars + " stars, " + (a.Accuracy * 100f).ToString("0", CultureInfo.InvariantCulture) + "% accuracy, max combo " + a.MaxCombo;
        }

        private static string Instruction(StoryRequest r)
        {
            return Task(r) + " Keep \"text\" to one short paragraph, at most " + StoryLimits.MaxSentences(r.Kind) +
                " sentences and under " + StoryLimits.TextLimit(r.Kind) + " characters.";
        }

        private static string Task(StoryRequest r)
        {
            switch (r.Kind)
            {
                case StoryBeatKind.CareerIntro:
                    return "Task: Write the career intro. Invent the band's origin and members and " +
                        "return them in \"band\". " + StoryManager.Name + " is the band's manager and is already in the cast. " +
                        "In \"newCast\" you MUST introduce a rival band; never introduce another manager.";
                case StoryBeatKind.TierIntro:
                    return "Task: Write the intro for tonight's show at this venue. \"band\" and \"summary\" must be null.";
                case StoryBeatKind.SongReaction:
                    return "Task: React to the song just played. " +
                        (r.LastAttempt != null ? "Song just played: " + Describe(r.LastAttempt) + ". " : "") +
                        "\"band\" and \"summary\" must be null.";
                case StoryBeatKind.EncoreIntro:
                    return "Task: Write the lead-in to the encore. \"band\" and \"summary\" must be null.";
                case StoryBeatKind.TierOutro:
                    return "Task: Write the wrap-up of the show, then rewrite the whole story so far " +
                        "into \"summary\" in at most 120 words. \"band\" must be null.";
                case StoryBeatKind.ManagerWall:
                {
                    int gap = System.Math.Max(0, Fame.Required(r.Save, r.TierIndex) - Fame.BandFame(r.Save));
                    return "Task: " + Capitalize(ManagerName(r.Save)) + " tells the band the next venue (" + VenueName(r) +
                        ") won't book them yet; they need about " + gap + " more fame. Go back and tighten up the sets. " +
                        "In the manager's voice. \"band\" and \"summary\" must be null.";
                }
                case StoryBeatKind.ManagerCallback:
                    return "Task: " + Capitalize(ManagerName(r.Save)) + " tells the band that " + VenueName(r) +
                        " called back: the band's fame got them booked. In the manager's voice. " +
                        "\"band\" and \"summary\" must be null.";
                default:
                    return "";
            }
        }
    }
}
