using System.Collections.Generic;
using System.Linq;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    /// <summary>One past note from the manager, ready to list.</summary>
    public class BandLogEntry
    {
        public StoryBeat Beat;
        public string Venue;
        public string Kind;
        public string FirstLine;
    }

    /// <summary>Pure rules for the Band page: the manager's past notes and the band members.</summary>
    public static class BandLog
    {
        /// <summary>Past notes, newest first, without blank ones.</summary>
        public static IReadOnlyList<BandLogEntry> Messages(CareerSave s)
        {
            var list = new List<BandLogEntry>();
            for (int i = s.Story.Beats.Count - 1; i >= 0; i--)
            {
                var beat = s.Story.Beats[i];
                if (string.IsNullOrWhiteSpace(beat.Text))
                {
                    continue;
                }
                bool validTier = beat.TierIndex >= 0 && beat.TierIndex < s.Tiers.Count;
                list.Add(new BandLogEntry
                {
                    Beat = beat,
                    Venue = validTier ? s.Tiers[beat.TierIndex].Name : "",
                    Kind = KindLabel(beat.Kind),
                    FirstLine = StoryNotes.FirstLine(beat.Text, 70),
                });
            }
            return list;
        }

        public static string KindLabel(StoryBeatKind k)
        {
            switch (k)
            {
                case StoryBeatKind.CareerIntro: return "First day";
                case StoryBeatKind.TierIntro: return "New venue";
                case StoryBeatKind.SongReaction: return "After the song";
                case StoryBeatKind.EncoreIntro: return "Encore";
                case StoryBeatKind.TierOutro: return "After the show";
                case StoryBeatKind.ManagerWall: return "Not booked yet";
                case StoryBeatKind.ManagerCallback: return "Booked!";
                default: return k.ToString();
            }
        }

        /// <summary>Band members as (role, name); empty when there is no band sheet.</summary>
        public static IReadOnlyList<(string Role, string Name)> Members(CareerSave s)
        {
            var band = s.Story.Band;
            if (band == null || band.Members == null)
            {
                return new List<(string Role, string Name)>();
            }
            return band.Members.Select(kv => (kv.Key, kv.Value)).ToList();
        }
    }
}
