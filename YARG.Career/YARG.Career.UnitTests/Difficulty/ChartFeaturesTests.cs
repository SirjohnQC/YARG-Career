using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Scoring;

namespace YARG.Career.UnitTests.Scoring
{
    public class ChartFeaturesTests
    {
        [Test]
        public void Extract_Empty_AllZero()
        {
            var f = ChartFeatures.Extract(new List<NoteEvent>(), 100);
            Assert.That(f.NoteCount, Is.EqualTo(0));
            Assert.That(f.AvgNps, Is.EqualTo(0));
            Assert.That(f.PeakNps10s, Is.EqualTo(0));
            Assert.That(f.ChordRatio, Is.EqualTo(0));
            Assert.That(f.LanesUsed, Is.EqualTo(0));
        }

        [Test]
        public void Extract_TenGreenNotesOver10s_AvgNps1_Lanes1_ChordRatio0()
        {
            var ev = new List<NoteEvent>();
            for (int i = 0; i < 10; i++) ev.Add(new NoteEvent { Time = i, FretMask = 1 << 1 });
            var f = ChartFeatures.Extract(ev, 10);
            Assert.That(f.NoteCount, Is.EqualTo(10));
            Assert.That(f.AvgNps, Is.EqualTo(1).Within(1e-9));
            Assert.That(f.LanesUsed, Is.EqualTo(1));
            Assert.That(f.ChordRatio, Is.EqualTo(0));
        }

        [Test]
        public void Extract_PeakWindow_Finds20NotesIn10s_Peak2()
        {
            var ev = new List<NoteEvent>();
            for (int i = 0; i < 20; i++) ev.Add(new NoteEvent { Time = i * 0.5, FretMask = 2 });
            ev.Add(new NoteEvent { Time = 60, FretMask = 2 });
            var f = ChartFeatures.Extract(ev, 100);
            Assert.That(f.PeakNps10s, Is.EqualTo(2).Within(1e-9));
        }

        [Test]
        public void Extract_UnsortedInput_StillFindsPeak()
        {
            var ev = new List<NoteEvent>();
            ev.Add(new NoteEvent { Time = 60, FretMask = 2 });
            for (int i = 19; i >= 0; i--) ev.Add(new NoteEvent { Time = i * 0.5, FretMask = 2 });
            Assert.That(ChartFeatures.Extract(ev, 100).PeakNps10s, Is.EqualTo(2).Within(1e-9));
        }

        [Test]
        public void Extract_ZeroLength_AvgNpsZero()
        {
            var ev = new List<NoteEvent> { new NoteEvent { Time = 1, FretMask = 2 } };
            Assert.That(ChartFeatures.Extract(ev, 0).AvgNps, Is.EqualTo(0));
        }

        [Test]
        public void Extract_ChordGreenRed_CountsAsOneEventAndChord()
        {
            var ev = new List<NoteEvent> { new NoteEvent { Time = 1, FretMask = (1 << 1) | (1 << 2) } };
            var f = ChartFeatures.Extract(ev, 10);
            Assert.That(f.NoteCount, Is.EqualTo(1));
            Assert.That(f.ChordRatio, Is.EqualTo(1).Within(1e-9));
            Assert.That(f.LanesUsed, Is.EqualTo(2));
        }
    }
}
