using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StoryResponseParserTests
    {
        [Test]
        public void Parse_Valid_ReturnsText()
        {
            var ok = StoryResponseParser.TryParse(
                "{\"text\":\"Hello band.\",\"newCast\":[{\"name\":\"Bob\",\"role\":\"manager\",\"description\":\"d\"},{\"role\":\"x\"}]}",
                StoryBeatKind.TierIntro, out var r);
            Assert.That(ok, Is.True);
            Assert.That(r.Text, Is.EqualTo("Hello band."));
            Assert.That(r.NewCast, Has.Count.EqualTo(1));
            Assert.That(r.NewCast[0].Name, Is.EqualTo("Bob"));
        }

        [Test]
        public void Parse_NotJson_False()
        {
            Assert.That(StoryResponseParser.TryParse("nope", StoryBeatKind.TierIntro, out _), Is.False);
        }

        [Test]
        public void Parse_BlankText_False()
        {
            Assert.That(StoryResponseParser.TryParse("{\"text\":\"  \"}", StoryBeatKind.TierIntro, out _), Is.False);
        }

        [Test]
        public void Parse_TextIsNumber_False()
        {
            Assert.That(StoryResponseParser.TryParse("{\"text\":5}", StoryBeatKind.TierIntro, out _), Is.False);
        }

        [Test]
        public void Parse_NewCastWrongType_False()
        {
            Assert.That(StoryResponseParser.TryParse("{\"text\":\"a\",\"newCast\":\"x\"}", StoryBeatKind.TierIntro, out _), Is.False);
        }

        [Test]
        public void Parse_SongReaction_TruncatesTo240()
        {
            var text = new string('a', 600);
            Assert.That(StoryResponseParser.TryParse("{\"text\":\"" + text + "\"}", StoryBeatKind.SongReaction, out var r), Is.True);
            Assert.That(r.Text.Length, Is.EqualTo(240));
        }

        [Test]
        public void Parse_SongReaction_KeepsTwoSentences()
        {
            StoryResponseParser.TryParse("{\"text\":\"One. Two. Three.\\n\\nFour.\"}", StoryBeatKind.SongReaction, out var r);
            Assert.That(r.Text, Is.EqualTo("One. Two."));
        }

        [Test]
        public void Parse_TierIntro_OneParagraphOfThreeSentences()
        {
            StoryResponseParser.TryParse("{\"text\":\"One. Two.\\n\\nThree. Four.\"}", StoryBeatKind.TierIntro, out var r);
            Assert.That(r.Text, Is.EqualTo("One. Two. Three."));
        }

        [Test]
        public void Parse_Truncation_CutsAtSentenceEnd()
        {
            var text = new string('a', 150) + ". " + new string('b', 300);
            StoryResponseParser.TryParse("{\"text\":\"" + text + "\"}", StoryBeatKind.SongReaction, out var r);
            Assert.That(r.Text.Length, Is.EqualTo(151));
            Assert.That(r.Text, Does.EndWith("."));
        }

        [Test]
        public void Parse_SummaryIgnoredForTierIntro()
        {
            StoryResponseParser.TryParse("{\"text\":\"a\",\"summary\":\"s\",\"band\":{\"origin\":\"o\",\"members\":{\"g\":\"n\"}}}", StoryBeatKind.TierIntro, out var r);
            Assert.That(r.NewSummary, Is.Null);
            Assert.That(r.Band, Is.Null);
        }

        [Test]
        public void Parse_SummaryAndBandWhenAllowed()
        {
            StoryResponseParser.TryParse("{\"text\":\"a\",\"summary\":\"s\"}", StoryBeatKind.TierOutro, out var r);
            Assert.That(r.NewSummary, Is.EqualTo("s"));
            StoryResponseParser.TryParse("{\"text\":\"a\",\"band\":{\"origin\":\"o\",\"members\":{\"g\":\"n\"}}}", StoryBeatKind.CareerIntro, out r);
            Assert.That(r.Band.Origin, Is.EqualTo("o"));
            Assert.That(r.Band.Members["g"], Is.EqualTo("n"));
            StoryResponseParser.TryParse("{\"text\":\"a\",\"band\":{\"origin\":\"o\",\"members\":{\"g\":1}}}", StoryBeatKind.CareerIntro, out r);
            Assert.That(r.Band, Is.Null);
        }

        [Test]
        public void Parse_BlankSummary_IsNull()
        {
            StoryResponseParser.TryParse("{\"text\":\"a\",\"summary\":\"   \"}", StoryBeatKind.TierOutro, out var r);
            Assert.That(r.NewSummary, Is.Null);
        }

        [Test]
        public void Parse_HugeSummary_CappedAndTrimmed()
        {
            StoryResponseParser.TryParse("{\"text\":\"a\",\"summary\":\"  " + new string('s', 3000) + "\"}", StoryBeatKind.TierOutro, out var r);
            Assert.That(r.NewSummary.Length, Is.EqualTo(StoryLimits.Summary));
        }

        [Test]
        public void Parse_CastCapsAndFieldLengths()
        {
            var sb = new System.Text.StringBuilder("{\"text\":\"a\",\"newCast\":[");
            for (int i = 0; i < 12; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("{\"name\":\"N" + i + new string('x', 100) + "\",\"role\":\"" + new string('r', 100) + "\",\"description\":\"" + new string('d', 500) + "\"}");
            }
            sb.Append("]}");
            StoryResponseParser.TryParse(sb.ToString(), StoryBeatKind.TierIntro, out var r);
            Assert.That(r.NewCast, Has.Count.EqualTo(StoryLimits.MaxCast));
            Assert.That(r.NewCast[0].Name.Length, Is.EqualTo(StoryLimits.CastName));
            Assert.That(r.NewCast[0].Role.Length, Is.EqualTo(StoryLimits.CastRole));
            Assert.That(r.NewCast[0].Description.Length, Is.EqualTo(StoryLimits.CastDescription));
        }

        [Test]
        public void Parse_BandCaps()
        {
            var sb = new System.Text.StringBuilder("{\"text\":\"a\",\"band\":{\"origin\":\"" + new string('o', 300) + "\",\"members\":{");
            for (int i = 0; i < 10; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("\"role" + i + "\":\"" + new string('n', 100) + "\"");
            }
            sb.Append("}}}");
            StoryResponseParser.TryParse(sb.ToString(), StoryBeatKind.CareerIntro, out var r);
            Assert.That(r.Band.Origin.Length, Is.EqualTo(StoryLimits.BandOrigin));
            Assert.That(r.Band.Members, Has.Count.EqualTo(StoryLimits.MaxMembers));
            Assert.That(r.Band.Members["role0"].Length, Is.EqualTo(StoryLimits.MemberField));
        }
    }
}
