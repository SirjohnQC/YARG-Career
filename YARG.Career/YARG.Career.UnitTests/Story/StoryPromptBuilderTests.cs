using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Model;
using System.Linq;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StoryPromptBuilderTests
    {
        private static CareerSave MakeSave()
        {
            var save = new CareerSave { BandName = "Rusty Nails" };
            var tier = new CareerTier { Name = "The Garage", Theme = "sweaty basement" };
            for (int i = 0; i < 4; i++)
            {
                tier.Songs.Add(new TierSong { Title = "Song" + i, Artist = "Artist" + i, Year = "2001" });
            }
            tier.Encore = new TierSong { Title = "EncoreSong", Artist = "EncoreArtist", Year = "" };
            save.Tiers.Add(tier);
            return save;
        }

        [TestCase(StoryBeatKind.CareerIntro, 3)]
        [TestCase(StoryBeatKind.TierIntro, 3)]
        [TestCase(StoryBeatKind.SongReaction, 2)]
        [TestCase(StoryBeatKind.EncoreIntro, 3)]
        [TestCase(StoryBeatKind.TierOutro, 3)]
        [TestCase(StoryBeatKind.ManagerWall, 2)]
        [TestCase(StoryBeatKind.ManagerCallback, 2)]
        public void Prompt_AsksForOneShortParagraph(StoryBeatKind kind, int sentences)
        {
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = kind, Save = MakeSave(), TierIndex = 0 });
            Assert.That(user, Does.Contain("one short paragraph, at most " + sentences + " sentences"));
            Assert.That(user, Does.Not.Contain("1200"));
            Assert.That(user, Does.Not.Contain("600 characters"));
        }

        [Test]
        public void Prompt_IncludesOnlyLast5History()
        {
            var save = MakeSave();
            for (int i = 0; i < 8; i++)
            {
                save.Story.History.Add(new AttemptRecord { Title = "Hist" + i });
            }
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = save, TierIndex = 0 });
            Assert.That(user, Does.Not.Contain("Hist2"));
            Assert.That(user, Does.Contain("Hist3"));
            Assert.That(user, Does.Contain("Hist7"));
        }

        [Test]
        public void Prompt_IncludesSetlistAndVenueTheme()
        {
            var save = MakeSave();
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = save, TierIndex = 0 });
            Assert.That(user, Does.Contain("sweaty basement"));
            Assert.That(user, Does.Contain("The Garage"));
            Assert.That(user, Does.Contain("Song0 \u2013 Artist0 (2001)"));
            Assert.That(user, Does.Contain("EncoreSong \u2013 EncoreArtist (encore)"));
        }

        [Test]
        public void Prompt_System_ForbidsClaimingAuthorshipAndRequiresCastDescriptions()
        {
            var (system, _) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = MakeSave(), TierIndex = 0 });
            Assert.That(system, Does.Contain("Never claim the band wrote them"));
            Assert.That(system, Does.Contain("never change a song's artist"));
            Assert.That(system, Does.Contain("one-sentence description"));
        }

        [Test]
        public void Prompt_CareerIntro_AsksForManagerAndRival()
        {
            var save = MakeSave();
            var (system, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.CareerIntro, Save = save, TierIndex = 0 });
            var all = (system + user).ToLowerInvariant();
            Assert.That(all, Does.Contain("manager"));
            Assert.That(all, Does.Contain("rival"));
            Assert.That(user, Does.Contain("not yet formed"));
        }
        [Test]
        public void Prompt_FailedAttempt_IncludesPercentReached_Invariant()
        {
            var save = MakeSave();
            save.Story.History.Add(new AttemptRecord { Title = "Flop", Passed = false, PercentReached = 0.63f });
            save.Story.History.Add(new AttemptRecord { Title = "Win", Passed = true, PercentReached = 1f });
            var old = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
                var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = save, TierIndex = 0 });
                Assert.That(user, Does.Contain("Flop: failed at 63%"));
                Assert.That(user, Does.Contain("Win: passed,"));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = old;
            }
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
        public void Prompt_HasReputation_OnMediumWithPasses()
        {
            var save = FameSave(YARG.Core.Difficulty.Medium, 3.5f);
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = save, TierIndex = 0 });
            Assert.That(user, Does.Contain("Reputation: solid"));
        }

        [Test]
        public void Prompt_NoReputation_OnEasy()
        {
            var save = FameSave(YARG.Core.Difficulty.Easy, 3.5f);
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = save, TierIndex = 0 });
            Assert.That(user, Does.Not.Contain("Reputation:"));
        }

        [Test]
        public void ManagerWall_NamesVenueManagerAndFameGap()
        {
            var save = FameSave(YARG.Core.Difficulty.Medium, 2f, "Sal Moreno");
            int gap = YARG.Career.Progression.Fame.Required(save, 1) - YARG.Career.Progression.Fame.BandFame(save);
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.ManagerWall, Save = save, TierIndex = 1 });
            Assert.That(gap, Is.GreaterThan(0));
            Assert.That(user, Does.Contain("(Venue B) won't book them yet"));
            Assert.That(user, Does.Contain("about " + gap + " more fame"));
            Assert.That(user, Does.Contain("Task: Rick Rude tells"));
            Assert.That(user, Does.Not.Contain("Sal Moreno")); // an old save's AI-made manager is ignored
        }

        [Test]
        public void Prompt_CastAlwaysListsRickRude_AndDropsOtherBandManagers()
        {
            var save = FameSave(YARG.Core.Difficulty.Medium, 3f, "Samantha Slays");
            save.Story.Cast.Add(new CastMember { Name = "Moe", Role = "rival band manager", Description = "d" });
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.TierIntro, Save = save, TierIndex = 0 });
            Assert.That(user, Does.Contain("- Rick Rude (the band's manager)"));
            Assert.That(user, Does.Not.Contain("Samantha Slays"));
            Assert.That(user, Does.Contain("Moe (rival band manager)"));
        }

        [Test]
        public void Prompt_CareerIntro_AsksForRivalOnly_NeverAnotherManager()
        {
            var save = new CareerSave { BandName = "B" };
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.CareerIntro, Save = save, TierIndex = 0 });
            Assert.That(user, Does.Contain("- Rick Rude (the band's manager)"));
            Assert.That(user, Does.Contain("MUST introduce a rival band"));
            Assert.That(user, Does.Contain("never introduce another manager"));
        }

        [Test]
        public void ManagerCallback_NamesVenue_AndRickRude()
        {
            var save = FameSave(YARG.Core.Difficulty.Medium, 5f);
            var (_, user) = StoryPromptBuilder.Build(new StoryRequest { Kind = StoryBeatKind.ManagerCallback, Save = save, TierIndex = 1 });
            Assert.That(user, Does.Contain("Venue B"));
            Assert.That(user, Does.Contain("Task: Rick Rude tells"));
            Assert.That(user, Does.Contain("booked"));
        }
    }
}
