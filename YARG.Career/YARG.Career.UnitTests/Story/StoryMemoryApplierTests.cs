using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StoryMemoryApplierTests
    {
        [Test]
        public void Apply_DedupesCastByName()
        {
            var save = new CareerSave();
            save.Story.Cast.Add(new CastMember { Name = "Bob" });
            var r = new StoryBeatResult
            {
                Text = "t",
                FromFallback = true,
                NewCast = new List<CastMember> { new CastMember { Name = "bob" }, new CastMember { Name = "Al" } },
            };
            StoryMemoryApplier.Apply(save, new StoryRequest { Kind = StoryBeatKind.TierIntro, TierIndex = 2 }, r);
            Assert.That(save.Story.Cast, Has.Count.EqualTo(2));
            Assert.That(save.Story.Beats, Has.Count.EqualTo(1));
            Assert.That(save.Story.Beats[0].TierIndex, Is.EqualTo(2));
            Assert.That(save.Story.Beats[0].FromFallback, Is.True);
        }

        [Test]
        public void Apply_SetsSummaryOnlyOnTierOutro()
        {
            var save = new CareerSave();
            var r = new StoryBeatResult { Text = "t", NewSummary = "new", Band = new BandSheet { Origin = "o" } };
            StoryMemoryApplier.Apply(save, new StoryRequest { Kind = StoryBeatKind.TierIntro }, r);
            Assert.That(save.Story.Summary, Is.EqualTo(""));
            Assert.That(save.Story.Band, Is.Null);
            StoryMemoryApplier.Apply(save, new StoryRequest { Kind = StoryBeatKind.TierOutro }, r);
            Assert.That(save.Story.Summary, Is.EqualTo("new"));
            StoryMemoryApplier.Apply(save, new StoryRequest { Kind = StoryBeatKind.CareerIntro }, r);
            Assert.That(save.Story.Band.Origin, Is.EqualTo("o"));
        }
    }
}
