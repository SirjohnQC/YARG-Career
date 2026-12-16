using System;
using System.Linq;
using YARG.Career.Model;
using YARG.Career.Progression;

namespace YARG.Career.Story
{
    /// <summary>How a told beat is shown.</summary>
    public enum NoteStyle
    {
        /// <summary>The zine pop-up in the middle of the screen (venue switches).</summary>
        Popup,
        /// <summary>A card in the bottom-right corner that fades.</summary>
        Corner,
    }

    /// <summary>Pure rules for showing the manager's notes.</summary>
    public static class StoryNotes
    {
        public static NoteStyle StyleOf(StoryBeatKind kind)
        {
            switch (kind)
            {
                case StoryBeatKind.SongReaction:
                case StoryBeatKind.EncoreIntro:
                case StoryBeatKind.ManagerWall:
                    return NoteStyle.Corner;
                default:
                    return NoteStyle.Popup;
            }
        }

        /// <summary>
        /// Whether a ready beat may show now. <paramref name="openVenue"/> is the venue of the open Tier menu, or -1.
        /// A venue's intro waits for its setlist; everything else shows anywhere in career.
        /// </summary>
        public static bool CanShowNow(StoryBeatKind kind, int tierIndex, int openVenue)
        {
            return kind != StoryBeatKind.TierIntro || tierIndex == openVenue;
        }

        /// <summary>The note's first non-blank line, cut at a word with "…" when longer than <paramref name="maxChars"/>.</summary>
        public static string FirstLine(string text, int maxChars = 90)
        {
            if (text == null)
            {
                return "";
            }
            string line = text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
            if (line.Length <= maxChars)
            {
                return line;
            }
            int cut = line.LastIndexOf(' ', maxChars);
            if (cut <= 0)
            {
                cut = maxChars;
            }
            return line.Substring(0, cut).TrimEnd() + "…";
        }

        public static string Title(CareerSave save, StoryBeatKind kind, int tierIndex)
        {
            bool validTier = tierIndex >= 0 && tierIndex < save.Tiers.Count;
            switch (kind)
            {
                case StoryBeatKind.CareerIntro:
                    return save.BandName;
                case StoryBeatKind.TierOutro:
                    if (tierIndex == save.Tiers.Count - 1 && save.Tiers.All(CareerProgress.IsTierComplete))
                    {
                        return "Career complete";
                    }
                    return validTier ? save.Tiers[tierIndex].Name : "";
                case StoryBeatKind.TierIntro:
                    return validTier ? save.Tiers[tierIndex].Name : "";
                default:
                    return StoryPromptBuilder.Capitalize(StoryPromptBuilder.ManagerName(save));
            }
        }
    }
}
