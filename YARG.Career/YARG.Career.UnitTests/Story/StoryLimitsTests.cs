using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StoryLimitsTests
    {
        [Test]
        public void Shorten_KeepsFirstSentences()
        {
            Assert.That(StoryLimits.Shorten("One. Two! Three? Four.", 500, 2), Is.EqualTo("One. Two!"));
        }

        [Test]
        public void Shorten_JoinsParagraphsIntoOne()
        {
            Assert.That(StoryLimits.Shorten("A b.\n\nC d.", 500, 3), Is.EqualTo("A b. C d."));
        }

        [Test]
        public void Shorten_ClosingQuoteStaysWithItsSentence()
        {
            Assert.That(StoryLimits.Shorten("He said \"go.\" Then left. More.", 500, 2),
                Is.EqualTo("He said \"go.\" Then left."));
        }

        [Test]
        public void Shorten_EllipsisDoesNotEndASentence()
        {
            Assert.That(StoryLimits.Shorten("Wait... what. Ok. No.", 500, 2), Is.EqualTo("Wait... what. Ok."));
        }

        [Test]
        public void Shorten_TooLongCutsAtLastSentenceThatFits()
        {
            var text = new string('a', 150) + ". " + new string('b', 300) + ".";
            Assert.That(StoryLimits.Shorten(text, 240, 3), Is.EqualTo(new string('a', 150) + "."));
        }

        [Test]
        public void Shorten_ShortTextUnchanged()
        {
            Assert.That(StoryLimits.Shorten("Loud night.", 240, 2), Is.EqualTo("Loud night."));
        }

        [TestCase(StoryBeatKind.SongReaction, 2)]
        [TestCase(StoryBeatKind.ManagerWall, 2)]
        [TestCase(StoryBeatKind.ManagerCallback, 2)]
        [TestCase(StoryBeatKind.TierIntro, 3)]
        [TestCase(StoryBeatKind.CareerIntro, 3)]
        [TestCase(StoryBeatKind.EncoreIntro, 3)]
        [TestCase(StoryBeatKind.TierOutro, 3)]
        public void MaxSentences_PerBeat(StoryBeatKind kind, int expected)
        {
            Assert.That(StoryLimits.MaxSentences(kind), Is.EqualTo(expected));
        }
    }
}
