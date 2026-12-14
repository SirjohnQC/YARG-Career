using System.Collections.Generic;
using YARG.Core.Chart;

namespace YARG.Career.Scoring
{
    public static class GuitarChartAdapter
    {
        /// <summary>
        /// One event per top-level note (chord or single). Frets 1-5 map to bits 1-5;
        /// open (YARG.Core value 7) maps to bit 0.
        /// </summary>
        public static List<NoteEvent> ToEvents(InstrumentDifficulty<GuitarNote> track)
        {
            var result = new List<NoteEvent>(track.Notes.Count);
            foreach (var note in track.Notes)
            {
                int mask = 0;
                foreach (var n in note.AllNotes)
                {
                    mask |= n.Fret == (int) FiveFretGuitarFret.Open ? 1 : 1 << n.Fret;
                }

                result.Add(new NoteEvent { Time = note.Time, FretMask = mask });
            }

            return result;
        }
    }
}
