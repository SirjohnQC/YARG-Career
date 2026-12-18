using System;
using System.Collections.Generic;
using YARG.Career.Model;

namespace YARG.Career.Gig
{
    /// <summary>One choice on the career pause or fail card.</summary>
    public enum PauseChoice
    {
        Resume,
        Retry,
        SaveReplay,
        BackToVenue
    }

    /// <summary>The words and choices on the Garage Days pause and fail cards.</summary>
    public static class PauseCardModel
    {
        private const string Separator = " · ";

        private static readonly PauseChoice[] PauseChoices =
            { PauseChoice.Resume, PauseChoice.Retry, PauseChoice.SaveReplay, PauseChoice.BackToVenue };

        private static readonly PauseChoice[] FailChoices = { PauseChoice.Retry, PauseChoice.BackToVenue };

        /// <summary>
        /// "THE GARAGE · SONG 2 OF 5", "THE GARAGE · ENCORE", just the venue if the song isn't in its list,
        /// or "" if the venue can't be found.
        /// </summary>
        public static string Heading(CareerSave save, int tierIndex, TierSong song, bool encore)
        {
            if (save?.Tiers == null || tierIndex < 0 || tierIndex >= save.Tiers.Count)
            {
                return string.Empty;
            }

            var tier = save.Tiers[tierIndex];
            string venue = (tier.Name ?? string.Empty).ToUpperInvariant();
            if (encore)
            {
                return venue + Separator + "ENCORE";
            }

            int position = Position(tier.Songs, song);
            return position < 0 ? venue : $"{venue}{Separator}SONG {position + 1} OF {tier.Songs.Count}";
        }

        public static IReadOnlyList<PauseChoice> Choices(bool failed) => failed ? FailChoices : PauseChoices;

        public static string Label(PauseChoice choice) => choice switch
        {
            PauseChoice.Resume      => "Resume",
            PauseChoice.Retry       => "Retry",
            PauseChoice.SaveReplay  => "Save replay",
            PauseChoice.BackToVenue => "Back to venue",
            _                       => choice.ToString()
        };

        /// <summary>
        /// Moves a selection by <paramref name="delta"/>; 0 for an empty list. A single press wraps around;
        /// a <paramref name="held"/> direction stops at the ends, like YARG's own menus.
        /// </summary>
        public static int Move(int index, int delta, int count, bool held = false)
        {
            if (count <= 0)
            {
                return 0;
            }
            if (held)
            {
                return Math.Clamp(index + delta, 0, count - 1);
            }
            return ((index + delta) % count + count) % count;
        }

        private static int Position(List<TierSong> songs, TierSong song)
        {
            if (songs == null || song == null)
            {
                return -1;
            }
            int byReference = songs.IndexOf(song);
            if (byReference >= 0)
            {
                return byReference;
            }
            return string.IsNullOrEmpty(song.SongHash)
                ? -1
                : songs.FindIndex(s => s != null && string.Equals(s.SongHash, song.SongHash, StringComparison.Ordinal));
        }
    }
}
