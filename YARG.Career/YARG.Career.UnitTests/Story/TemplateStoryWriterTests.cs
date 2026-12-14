using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class TemplateStoryWriterTests
    {
        [Test]
        public async Task Template_CareerIntro_HasManagerAndRival()
        {
            var req = new StoryRequest { Kind = StoryBeatKind.CareerIntro, Save = new CareerSave { BandName = "The Testers" } };
            var r = await new TemplateStoryWriter().WriteAsync(req, CancellationToken.None);
            Assert.That(r.FromFallback, Is.True);
            Assert.That(r.Text, Does.Contain("The Testers"));
            Assert.That(r.NewCast.Select(c => c.Role.ToLowerInvariant()), Does.Contain("manager"));
            Assert.That(r.NewCast.Select(c => c.Role.ToLowerInvariant()), Does.Contain("rival"));
            foreach (var c in r.NewCast)
            {
                Assert.That(c.Name.Length, Is.LessThanOrEqualTo(StoryLimits.CastName));
                Assert.That(c.Description.Length, Is.LessThanOrEqualTo(StoryLimits.CastDescription));
            }
        }

        [Test]
        public async Task Template_AllKinds_MinimalRequest_DoesNotThrow()
        {
            foreach (StoryBeatKind k in Enum.GetValues(typeof(StoryBeatKind)))
            {
                var r = await new TemplateStoryWriter().WriteAsync(new StoryRequest { Kind = k }, CancellationToken.None);
                Assert.That(r.Text, Is.Not.Empty);
                Assert.That(r.FromFallback, Is.True);
            }
        }

        [Test]
        public async Task Template_SongReaction_MentionsOutcome()
        {
            var save = new CareerSave { BandName = "The Testers" };
            var pass = await new TemplateStoryWriter().WriteAsync(new StoryRequest
            {
                Kind = StoryBeatKind.SongReaction, Save = save,
                LastAttempt = new AttemptRecord { Title = "Song X", Passed = true },
            }, CancellationToken.None);
            var fail = await new TemplateStoryWriter().WriteAsync(new StoryRequest
            {
                Kind = StoryBeatKind.SongReaction, Save = save,
                LastAttempt = new AttemptRecord { Title = "Song X", Passed = false },
            }, CancellationToken.None);
            Assert.That(pass.Text, Does.Contain("Song X"));
            Assert.That(pass.Text, Is.Not.EqualTo(fail.Text));
        }
    }
}
