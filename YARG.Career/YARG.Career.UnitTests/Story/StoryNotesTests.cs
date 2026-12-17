using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StoryNotesTests
    {
        [Test]
        public void StyleOf_CornerForEverydayBeats()
        {
            Assert.That(StoryNotes.StyleOf(StoryBeatKind.SongReaction), Is.EqualTo(NoteStyle.Corner));
            Assert.That(StoryNotes.StyleOf(StoryBeatKind.EncoreIntro), Is.EqualTo(NoteStyle.Corner));
            Assert.That(StoryNotes.StyleOf(StoryBeatKind.ManagerWall), Is.EqualTo(NoteStyle.Corner));
        }

        [Test]
        public void StyleOf_PopupForVenueSwitches()
        {
            Assert.That(StoryNotes.StyleOf(StoryBeatKind.CareerIntro), Is.EqualTo(NoteStyle.Popup));
            Assert.That(StoryNotes.StyleOf(StoryBeatKind.TierIntro), Is.EqualTo(NoteStyle.Popup));
            Assert.That(StoryNotes.StyleOf(StoryBeatKind.TierOutro), Is.EqualTo(NoteStyle.Popup));
            Assert.That(StoryNotes.StyleOf(StoryBeatKind.ManagerCallback), Is.EqualTo(NoteStyle.Popup));
        }

        [Test]
        public void CanShowNow_TierIntroOnlyOnItsVenue()
        {
            Assert.That(StoryNotes.CanShowNow(StoryBeatKind.TierIntro, 2, -1), Is.False);
            Assert.That(StoryNotes.CanShowNow(StoryBeatKind.TierIntro, 2, 1), Is.False);
            Assert.That(StoryNotes.CanShowNow(StoryBeatKind.TierIntro, 2, 2), Is.True);
            Assert.That(StoryNotes.CanShowNow(StoryBeatKind.TierOutro, 0, -1), Is.True);
            Assert.That(StoryNotes.CanShowNow(StoryBeatKind.SongReaction, 0, 3), Is.True);
        }

        [Test]
        public void FirstLine_ShortUnchanged()
        {
            Assert.That(StoryNotes.FirstLine("Short."), Is.EqualTo("Short."));
        }

        [Test]
        public void FirstLine_TakesFirstLine()
        {
            Assert.That(StoryNotes.FirstLine("a\nb"), Is.EqualTo("a"));
            Assert.That(StoryNotes.FirstLine("\n\nfirst real\nsecond"), Is.EqualTo("first real"));
        }

        [Test]
        public void FirstLine_LongCutAtSpace()
        {
            string text = string.Join(" ", new string[24]).Replace(" ", "word ").Trim(); // 23 words, 114 chars
            string line = StoryNotes.FirstLine(text);
            Assert.That(line.Length, Is.LessThanOrEqualTo(91));
            Assert.That(line, Does.EndWith("…"));
            Assert.That(line, Does.StartWith("word word"));
            Assert.That(line.TrimEnd('…'), Does.EndWith("word"));
        }

        [Test]
        public void FirstLine_NullIsEmpty()
        {
            Assert.That(StoryNotes.FirstLine(null), Is.EqualTo(""));
        }

        private static CareerSave TwoTiers()
        {
            var save = new CareerSave { BandName = "The Garage Band" };
            for (int i = 0; i < 2; i++)
            {
                save.Tiers.Add(new CareerTier
                {
                    Name = "Venue" + i,
                    Songs = new List<TierSong> { new TierSong { SongHash = "h" + i } },
                    Encore = new TierSong { SongHash = "e" + i },
                });
            }
            save.Story.Cast.Add(new CastMember { Name = "vinnie", Role = "Band manager" });
            return save;
        }

        [Test]
        public void Title_CareerIntroIsBandName()
        {
            Assert.That(StoryNotes.Title(TwoTiers(), StoryBeatKind.CareerIntro, 0), Is.EqualTo("The Garage Band"));
        }

        [Test]
        public void Title_VenueBeatsUseVenueName()
        {
            var save = TwoTiers();
            Assert.That(StoryNotes.Title(save, StoryBeatKind.TierIntro, 1), Is.EqualTo("Venue1"));
            Assert.That(StoryNotes.Title(save, StoryBeatKind.TierOutro, 0), Is.EqualTo("Venue0"));
        }

        [Test]
        public void Title_LastOutroOfCompleteCareer()
        {
            var save = TwoTiers();
            foreach (var tier in save.Tiers)
            {
                tier.Songs[0].Passed = true;
                tier.Encore.Passed = true;
            }
            Assert.That(StoryNotes.Title(save, StoryBeatKind.TierOutro, 1), Is.EqualTo("Career complete"));
        }

        [Test]
        public void Title_ManagerBeatsUseManagerName()
        {
            var save = TwoTiers();
            Assert.That(StoryNotes.Title(save, StoryBeatKind.ManagerCallback, 1), Is.EqualTo("Rick Rude"));
            Assert.That(StoryNotes.Title(save, StoryBeatKind.SongReaction, 0), Is.EqualTo("Rick Rude"));
            Assert.That(StoryNotes.Title(save, StoryBeatKind.ManagerWall, 1), Is.EqualTo("Rick Rude"));
            Assert.That(StoryNotes.Title(save, StoryBeatKind.EncoreIntro, 0), Is.EqualTo("Rick Rude"));
        }
    }
}
