using System;

namespace YARG.Career.Progression
{
    /// <summary>
    /// The text on the Garage Days strip shown while a gig loads: venue, tier, song and whether it's the encore.
    /// Missing parts fall back to safe text so the strip never shows "null" or empty quotes.
    /// </summary>
    public sealed class GigBill
    {
        public string Venue { get; }
        public string Tonight { get; }
        public string Tier { get; }
        public string Song { get; }
        public bool Encore { get; }

        private GigBill(string venue, string tonight, string tier, string song, bool encore)
        {
            Venue = venue;
            Tonight = tonight;
            Tier = tier;
            Song = song;
            Encore = encore;
        }

        /// <summary>The bill for a gig at <paramref name="tierIndex"/> (0-based).</summary>
        public static GigBill For(string venueName, int tierIndex, string title, string artist, bool encore)
        {
            string venue = venueName?.Trim();
            string song = title?.Trim();
            string band = artist?.Trim();

            bool hasVenue = !string.IsNullOrEmpty(venue);
            string tonight = hasVenue ? "TONIGHT: " + venue : "TONIGHT";
            if (!hasVenue)
            {
                venue = "Tonight's gig";
            }

            string songLine = string.Empty;
            if (!string.IsNullOrEmpty(song))
            {
                songLine = string.IsNullOrEmpty(band) ? $"\"{song}\"" : $"\"{song}\" — {band}";
            }

            return new GigBill(venue, tonight, "Tier " + (Math.Max(0, tierIndex) + 1), songLine, encore);
        }
    }
}
