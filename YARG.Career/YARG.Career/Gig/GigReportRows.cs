using System;
using System.Collections.Generic;

namespace YARG.Career.Gig
{
    /// <summary>The stat rows on the gig report, top to bottom, as (label, value) text.</summary>
    public static class GigReportRows
    {
        /// <param name="guitar">Overstrums and ghost inputs; null for instruments that have neither.</param>
        /// <param name="pctColorHex">RGB hex (no #) for the percentage, e.g. "C8102E".</param>
        public static List<(string Name, string Value)> Build(int notesHit, int totalNotes, int notesMissed,
            int maxCombo, int starPowerHit, int starPowerTotal, (int Overstrums, int GhostInputs)? guitar,
            string pctColorHex)
        {
            int pct = totalNotes > 0 ? (int) Math.Floor(100.0 * notesHit / totalNotes) : 100;
            var rows = new List<(string Name, string Value)>
            {
                ("Notes", $"{notesHit} / {totalNotes}   <color=#{pctColorHex}>{pct}%</color>"),
                ("Notes missed", $"{notesMissed}"),
                ("Max streak", $"{maxCombo}"),
                ("Star Power phrases", $"{starPowerHit} / {starPowerTotal}"),
            };
            if (guitar is { } g)
            {
                rows.Add(("Overstrums · ghost inputs", $"{g.Overstrums} · {g.GhostInputs}"));
            }

            return rows;
        }
    }
}
