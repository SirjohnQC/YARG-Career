using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StoryMemoryApplierTests
    {
        [Test]
        public void Apply_SkipsNewBandManager_KeepsRivalManager()
        {
            var save = new CareerSave();
            StoryMemoryApplier.Apply(save, new StoryRequest { Kind = StoryBeatKind.CareerIntro }, new StoryBeatResult
            {
                Text = "t",
                NewCast = new List<CastMember>
                {
                    new CastMember { Name = "Samantha", Role = "Manager" },
                    new CastMember { Name = "Moe", Role = "Rival band's manager" },
                },
            });
            Assert.That(save.Story.Cast.Select(c => c.Name), Is.EqualTo(new[] { "Moe" }));
        }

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

        [Test]
        public void Apply_BlankSummary_KeepsExisting()
        {
            var save = new CareerSave();
            save.Story.Summary = "old";
            StoryMemoryApplier.Apply(save, new StoryRequest { Kind = StoryBeatKind.TierOutro },
                new StoryBeatResult { Text = "t", NewSummary = "   " });
            Assert.That(save.Story.Summary, Is.EqualTo("old"));
        }

        [Test]
        public void Apply_CastCapKeepsExistingFirst()
        {
            var save = new CareerSave();
            for (int i = 0; i < 7; i++)
            {
                save.Story.Cast.Add(new CastMember { Name = "E" + i });
            }
            var r = new StoryBeatResult
            {
                Text = "t",
                NewCast = new List<CastMember>
                {
                    new CastMember { Name = "A" }, new CastMember { Name = "B" }, new CastMember { Name = "   " },
                },
            };
            StoryMemoryApplier.Apply(save, new StoryRequest { Kind = StoryBeatKind.TierIntro }, r);
            Assert.That(save.Story.Cast, Has.Count.EqualTo(StoryLimits.MaxCast));
            Assert.That(save.Story.Cast[7].Name, Is.EqualTo("A"));
        }
    }
}
