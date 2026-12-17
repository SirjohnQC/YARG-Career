using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class MissSoundPickerTests
    {
        private static readonly string[] FourGuitar = { "miss_guitar_1", "miss_guitar_2", "miss_guitar_3", "miss_guitar_4" };

        [Test]
        public void IsMissTake_MatchesKindAndNumber()
        {
            Assert.That(MissSoundPicker.IsMissTake("miss_guitar_1", MissKind.Guitar), Is.True);
            Assert.That(MissSoundPicker.IsMissTake("Miss_Guitar_12", MissKind.Guitar), Is.True);
            Assert.That(MissSoundPicker.IsMissTake("miss_drums_1", MissKind.Guitar), Is.False);
            Assert.That(MissSoundPicker.IsMissTake("miss_drums_1", MissKind.Drums), Is.True);
            Assert.That(MissSoundPicker.IsMissTake("miss_guitar_x", MissKind.Guitar), Is.False);
            Assert.That(MissSoundPicker.IsMissTake("miss_guitar_", MissKind.Guitar), Is.False);
            Assert.That(MissSoundPicker.IsMissTake(null!, MissKind.Guitar), Is.False);
        }

        [Test]
        public void Pick_NoTakes_ReturnsNull()
        {
            var names = new[] { "notes", "miss_drums_1" };
            var picker = new MissSoundPicker(new Random(1));
            Assert.That(picker.Pick(MissKind.Guitar, names, 0), Is.Null);
            Assert.That(picker.HasTakes(MissKind.Guitar, names), Is.False);
            Assert.That(picker.HasTakes(MissKind.Drums, names), Is.True);
        }

        [Test]
        public void Pick_SingleTake_RepeatsIt()
        {
            var names = new[] { "miss_guitar_1" };
            var picker = new MissSoundPicker(new Random(1));
            foreach (double t in new[] { 0.0, 1.0, 2.0 })
            {
                Assert.That(picker.Pick(MissKind.Guitar, names, t), Is.EqualTo("miss_guitar_1"));
            }
        }

        [Test]
        public void Pick_NeverSameTakeTwiceInARow()
        {
            var picker = new MissSoundPicker(new Random(3));
            var picks = new List<string?>();
            for (int i = 0; i < 50; i++)
            {
                picks.Add(picker.Pick(MissKind.Guitar, FourGuitar, i * 1.0));
            }
            for (int i = 1; i < picks.Count; i++)
            {
                Assert.That(picks[i], Is.Not.EqualTo(picks[i - 1]));
            }
            Assert.That(picks.Distinct(), Is.EquivalentTo(FourGuitar));
        }

        [Test]
        public void Pick_ThrottlesWithin100ms()
        {
            var names = FourGuitar.Concat(new[] { "miss_drums_1" }).ToArray();
            var picker = new MissSoundPicker(new Random(1));
            Assert.That(picker.Pick(MissKind.Guitar, names, 1.00), Is.Not.Null);
            Assert.That(picker.Pick(MissKind.Guitar, names, 1.05), Is.Null);
            Assert.That(picker.Pick(MissKind.Drums, names, 1.05), Is.Null);
            Assert.That(picker.Pick(MissKind.Guitar, names, 1.10), Is.Not.Null);
            Assert.That(picker.Pick(MissKind.Guitar, names, 1.15), Is.Null);
            Assert.That(picker.Pick(MissKind.Drums, names, 1.20), Is.Not.Null);
        }
    }
}
