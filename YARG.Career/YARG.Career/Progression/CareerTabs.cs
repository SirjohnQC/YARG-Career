using System.Collections.Generic;
using System.Globalization;

namespace YARG.Career.Progression
{
    public enum CareerTab { NextVenue, Fame, Band, Settings }

    /// <summary>Rules for the career pages' tab strip: order, visibility, wrap-around and header text.</summary>
    public static class CareerTabs
    {
        public static IReadOnlyList<CareerTab> Visible(bool fameApplies)
        {
            return fameApplies
                ? new[] { CareerTab.NextVenue, CareerTab.Fame, CareerTab.Band, CareerTab.Settings }
                : new[] { CareerTab.NextVenue, CareerTab.Band, CareerTab.Settings };
        }

        /// <summary>The next or previous visible tab, wrapping. A hidden <paramref name="current"/> behaves as NextVenue.</summary>
        public static CareerTab Neighbor(CareerTab current, bool next, bool fameApplies)
        {
            var tabs = Visible(fameApplies);
            int i = 0;
            for (int t = 0; t < tabs.Count; t++)
            {
                if (tabs[t] == current) { i = t; break; }
            }
            return tabs[(i + (next ? 1 : tabs.Count - 1)) % tabs.Count];
        }

        public static string Label(CareerTab tab)
        {
            switch (tab)
            {
                case CareerTab.Fame: return "FAME";
                case CareerTab.Band: return "BAND";
                case CareerTab.Settings: return "SETTINGS";
                default: return "NEXT VENUE";
            }
        }

        public static string Chapter(CareerTab tab)
        {
            switch (tab)
            {
                case CareerTab.Fame: return Numbered("03", "FAME");
                case CareerTab.Band: return Numbered("04", "THE BAND");
                case CareerTab.Settings: return Numbered("05", "SETTINGS");
                default: return Numbered("02", "THE ROAD");
            }
        }

        public static string Counter(bool fameApplies, int fame, int stars)
        {
            return fameApplies
                ? fame.ToString("N0", CultureInfo.InvariantCulture) + " FAME"
                : stars.ToString("N0", CultureInfo.InvariantCulture) + " STARS";
        }

        private static string Numbered(string number, string title) => "<color=#A13B30>" + number + "</color> / " + title;
    }
}
