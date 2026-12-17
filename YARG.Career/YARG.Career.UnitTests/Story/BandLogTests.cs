using System;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class BandLogTests
    {
        private static CareerSave Save()
        {
            var s = new CareerSave();
            s.Tiers.Add(new CareerTier { Name = "Garage" });
            s.Tiers.Add(new CareerTier { Name = "Club" });
            return s;
        }

        private static StoryBeat Beat(string text, int tier = 0, StoryBeatKind kind = StoryBeatKind.SongReaction)
            => new StoryBeat { Kind = kind, TierIndex = tier, Text = text };

        [Test]
        public void Messages_NewestFirst()
        {
            var s = Save();
            s.Story.Beats.Add(Beat("first", 0));
            s.Story.Beats.Add(Beat("second", 1));
            var m = BandLog.Messages(s);
            Assert.That(m.Count, Is.EqualTo(2));
            Assert.That(m[0].FirstLine, Is.EqualTo("second"));
            Assert.That(m[0].Venue, Is.EqualTo("Club"));
            Assert.That(m[1].Venue, Is.EqualTo("Garage"));
        }

        [Test]
        public void Messages_SkipsBlank()
        {
            var s = Save();
            s.Story.Beats.Add(Beat("hello"));
            s.Story.Beats.Add(Beat("  \n "));
            s.Story.Beats.Add(Beat(null));
            Assert.That(BandLog.Messages(s).Count, Is.EqualTo(1));
        }

        [Test]
        public void Messages_BadTierIndex_EmptyVenue()
        {
            var s = Save();
            s.Story.Beats.Add(Beat("a", 9));
            s.Story.Beats.Add(Beat("b", -1));
            var m = BandLog.Messages(s);
            Assert.That(m[0].Venue, Is.EqualTo(""));
            Assert.That(m[1].Venue, Is.EqualTo(""));
        }

        [Test]
        public void Members_NoBandSheet_Empty()
        {
            var s = Save();
            s.Story.Band = null;
            Assert.That(BandLog.Members(s), Is.Empty);
            s.Story.Band = new BandSheet();
            s.Story.Band.Members["Drums"] = "Max";
            var m = BandLog.Members(s);
            Assert.That(m.Count, Is.EqualTo(1));
            Assert.That(m[0].Role, Is.EqualTo("Drums"));
            Assert.That(m[0].Name, Is.EqualTo("Max"));
        }

        [Test]
        public void KindLabel_EveryKind()
        {
            foreach (StoryBeatKind k in Enum.GetValues(typeof(StoryBeatKind)))
            {
                Assert.That(BandLog.KindLabel(k), Is.Not.Empty, k.ToString());
            }
            Assert.That(BandLog.KindLabel(StoryBeatKind.ManagerCallback), Is.EqualTo("Booked!"));
        }
    }
}
