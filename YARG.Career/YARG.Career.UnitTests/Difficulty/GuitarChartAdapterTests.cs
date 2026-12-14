using NUnit.Framework;
using YARG.Career.Scoring;
using YARG.Core;
using YARG.Core.Chart;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.UnitTests.Scoring
{
    public class GuitarChartAdapterTests
    {
        private static GuitarNote Note(FiveFretGuitarFret fret, double time, uint tick) =>
            new GuitarNote(fret, GuitarNoteType.Strum, GuitarNoteFlags.None, NoteFlags.None, time, 0, tick, 0);

        [Test]
        public void Adapter_ChordGreenRed_MaskHasBits1And2()
        {
            var green = Note(FiveFretGuitarFret.Green, 1.0, 100);
            green.AddChildNote(Note(FiveFretGuitarFret.Red, 1.0, 100));
            var track = new InstrumentDifficulty<GuitarNote>(Instrument.FiveFretGuitar, CoreDifficulty.Expert);
            track.Notes.Add(green);
            track.Notes.Add(Note(FiveFretGuitarFret.Open, 2.0, 200));

            var ev = GuitarChartAdapter.ToEvents(track);
            Assert.That(ev.Count, Is.EqualTo(2));
            Assert.That(ev[0].Time, Is.EqualTo(1.0));
            Assert.That(ev[0].FretMask, Is.EqualTo((1 << 1) | (1 << 2)));
            Assert.That(ev[1].FretMask, Is.EqualTo(1));
        }
    }
}
