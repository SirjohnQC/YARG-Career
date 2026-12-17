using System.Linq;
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
            Assert.That(r.Text, Does.Contain("Rick Rude"));
            Assert.That(r.NewCast.Any(c => StoryManager.IsBandManager(c.Role)), Is.False);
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
        [Test]
        public async Task Template_EncoreIntro_NamesTheEncoreSong()
        {
            var save = new CareerSave { BandName = "The Testers" };
            var tier = new CareerTier { Name = "Garage", Encore = new TierSong { Title = "Big Finale" } };
            tier.Songs.Add(new TierSong { Title = "Opener" });
            save.Tiers.Add(tier);
            var r = await new TemplateStoryWriter().WriteAsync(new StoryRequest
            {
                Kind = StoryBeatKind.EncoreIntro, Save = save, TierIndex = 0,
                LastAttempt = new AttemptRecord { Title = "Last Played" },
            }, CancellationToken.None);
            Assert.That(r.Text, Does.Contain("Big Finale"));
            Assert.That(r.Text, Does.Not.Contain("Opener"));
            Assert.That(r.Text, Does.Not.Contain("Last Played"));
        }

        [Test]
        public async Task Template_CareerIntro_ReturnsBand()
        {
            var req = new StoryRequest { Kind = StoryBeatKind.CareerIntro, Save = new CareerSave { BandName = "The Testers" } };
            var r = await new TemplateStoryWriter().WriteAsync(req, CancellationToken.None);
            Assert.That(r.Band, Is.Not.Null);
            Assert.That(r.Band.Origin, Is.Not.Empty);
            Assert.That(r.Band.Origin.Length, Is.LessThanOrEqualTo(StoryLimits.BandOrigin));
            Assert.That(r.Band.Members.Count, Is.InRange(1, StoryLimits.MaxMembers));
            foreach (var m in r.Band.Members)
            {
                Assert.That(m.Key.Length, Is.LessThanOrEqualTo(StoryLimits.MemberField));
                Assert.That(m.Value.Length, Is.LessThanOrEqualTo(StoryLimits.MemberField));
            }

            var save = req.Save;
            StoryMemoryApplier.Apply(save, req, r);
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = save });
            Assert.That(user, Does.Not.Contain("not yet formed"));
        }

        private static CareerSave FameSave(YARG.Core.Difficulty difficulty, float stars, string managerName = null)
        {
            var save = new CareerSave { BandName = "Rusty Nails", Difficulty = difficulty };
            for (int t = 0; t < 2; t++)
            {
                var tier = new CareerTier { Name = t == 0 ? "The Garage" : "Venue B", Theme = "x", Unlocked = t == 0 };
                for (int i = 0; i < 4; i++)
                {
                    tier.Songs.Add(new TierSong { SongHash = $"t{t}s{i}", Title = "Song" + i, Artist = "A" });
                }
                tier.Encore = new TierSong { SongHash = $"t{t}e", Title = "Enc", Artist = "A" };
                save.Tiers.Add(tier);
            }
            foreach (var s in save.Tiers[0].Songs.Concat(new[] { save.Tiers[0].Encore }))
            {
                s.Passed = true;
                s.BestStars = (int) stars;
                s.BestExactStars = stars;
            }
            if (managerName != null)
            {
                save.Story.Cast.Add(new CastMember { Name = managerName, Role = "Band Manager", Description = "d" });
            }
            return save;
        }

        [Test]
        public async Task Template_ManagerWall_ExactText()
        {
            var save = FameSave(YARG.Core.Difficulty.Medium, 2f, "Sal Moreno");
            var r = await new TemplateStoryWriter().WriteAsync(
                new StoryRequest { Kind = StoryBeatKind.ManagerWall, Save = save, TierIndex = 1 }, CancellationToken.None);
            Assert.That(r.Text, Is.EqualTo("Rick Rude hangs up and shakes his head. \"Venue B says you're not ready. Go back and tighten up those sets.\""));
        }

        [Test]
        public async Task Template_ManagerCallback_ExactText_AlwaysRickRude()
        {
            var save = FameSave(YARG.Core.Difficulty.Medium, 5f);
            var r = await new TemplateStoryWriter().WriteAsync(
                new StoryRequest { Kind = StoryBeatKind.ManagerCallback, Save = save, TierIndex = 1 }, CancellationToken.None);
            Assert.That(r.Text, Is.EqualTo("Rick Rude bursts in waving the phone. \"Venue B called back. You're booked!\""));
        }
    }
}
