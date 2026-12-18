using System;

namespace YARG.Career.Packs
{
    public enum ChartSite
    {
        ChorusEncore,
        RhythmVerse,
        WebSearch,
    }

    /// <summary>Links to places the player can look for a missing song's chart.</summary>
    public static class ChartSearch
    {
        public static string SiteName(ChartSite site)
        {
            switch (site)
            {
                case ChartSite.ChorusEncore: return "Chorus Encore";
                case ChartSite.RhythmVerse: return "RhythmVerse";
                default: return "Web search";
            }
        }

        public static string Url(ChartSite site, string? artist, string? title)
        {
            artist ??= "";
            title ??= "";
            switch (site)
            {
                case ChartSite.ChorusEncore:
                    return "https://www.enchor.us/?name=" + Uri.EscapeDataString(title)
                        + "&artist=" + Uri.EscapeDataString(artist);
                case ChartSite.RhythmVerse:
                    // The site has no search URL, so this opens the YARG song list.
                    return "https://rhythmverse.co/songfiles/game/yarg";
                default:
                    return "https://duckduckgo.com/?q=" + Uri.EscapeDataString(artist + " " + title + " chart");
            }
        }
    }
}
