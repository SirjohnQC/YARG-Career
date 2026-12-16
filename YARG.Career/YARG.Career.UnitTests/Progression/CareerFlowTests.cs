using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Core;

namespace YARG.Career.UnitTests.Progression
{
    public class CareerFlowTests
    {
        private static AttemptRecord Att(int tier, bool passed) => new AttemptRecord { TierIndex = tier, Passed = passed };

        [Test]
        public void NotEnoughSongsMessage_UsesBriefTextVerbatim()
        {
            Assert.That(CareerFlow.NotEnoughSongsMessage(Instrument.FiveFretGuitar, Difficulty.Expert),
                Is.EqualTo("Add at least 15 songs charted for Guitar on Expert"));
            Assert.That(CareerFlow.NotEnoughSongsMessage(Instrument.FiveFretBass, Difficulty.Easy),
                Is.EqualTo("Add at least 15 songs charted for Bass on Easy"));
        }

        [Test]
        public void NotEnoughPicksMessage_Text()
        {
            Assert.That(CareerFlow.NotEnoughPicksMessage(12), Is.EqualTo("Pick at least 15 songs. You have 12."));
        }

        [Test]
        public void OfferedDifficulties_AreEasyToExpertOnly()
        {
            Assert.That(CareerFlow.OfferedDifficulties,
                Is.EqualTo(new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard, Difficulty.Expert }));
        }

        [Test]
        public void Step_ForwardWrapsToFirst()
        {
            Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.Expert, 1), Is.EqualTo(Difficulty.Easy));
            Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.Easy, 1), Is.EqualTo(Difficulty.Medium));
        }

        [Test]
        public void Step_BackwardWrapsToLast()
        {
            Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.Easy, -1), Is.EqualTo(Difficulty.Expert));
            Assert.That(CareerFlow.Step(CareerFlow.OfferedInstruments, Instrument.FiveFretGuitar, -1), Is.EqualTo(Instrument.FiveFretBass));
        }

        [Test]
        public void Step_UnknownCurrent_ReturnsFirst()
        {
            Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.ExpertPlus, 1), Is.EqualTo(Difficulty.Easy));
        }

        [Test]
        public void PlanReturn_NoAttempt_StaysOnGigTierWithoutReaction()
        {
            var plan = CareerFlow.PlanReturn(null, ProgressEvent.None, 2);
            Assert.That(plan.ShowReaction, Is.False);
            Assert.That(plan.TierIndex, Is.EqualTo(2));
            Assert.That(plan.Step, Is.EqualTo(ReturnStep.StayOnTier));
        }

        [Test]
        public void PlanReturn_EventWithoutAttempt_IsIgnored()
        {
            var plan = CareerFlow.PlanReturn(null, ProgressEvent.TierCompleted, 1);
            Assert.That(plan.Step, Is.EqualTo(ReturnStep.StayOnTier));
        }

        [TestCase(ProgressEvent.None, ReturnStep.StayOnTier)]
        [TestCase(ProgressEvent.EncoreUnlocked, ReturnStep.EncoreIntro)]
        [TestCase(ProgressEvent.TierCompleted, ReturnStep.TierOutroThenMap)]
        [TestCase(ProgressEvent.CareerCompleted, ReturnStep.FinalOutroThenSlots)]
        public void PlanReturn_MapsEvents(ProgressEvent ev, ReturnStep step)
        {
            var plan = CareerFlow.PlanReturn(Att(3, true), ev, 0);
            Assert.That(plan.ShowReaction, Is.True);
            Assert.That(plan.TierIndex, Is.EqualTo(3), "the attempt's tier wins");
            Assert.That(plan.Step, Is.EqualTo(step));
        }

        [Test]
        public void NeedsTierIntro_OnlyUntilToldForThatTier()
        {
            var save = new CareerSave();
            Assert.That(CareerFlow.NeedsTierIntro(save, 0), Is.True);

            save.Story.Beats.Add(new StoryBeat { Kind = StoryBeatKind.TierIntro, TierIndex = 1 });
            save.Story.Beats.Add(new StoryBeat { Kind = StoryBeatKind.TierOutro, TierIndex = 0 });
            Assert.That(CareerFlow.NeedsTierIntro(save, 0), Is.True);
            Assert.That(CareerFlow.NeedsTierIntro(save, 1), Is.False);
        }

        [Test]
        public void TierStars_SumsSongsAndEncore()
        {
            var tier = new CareerTier { Encore = new TierSong { BestStars = 5 } };
            tier.Songs.Add(new TierSong { BestStars = 3 });
            tier.Songs.Add(new TierSong { BestStars = 4 });
            Assert.That(CareerFlow.TierStars(tier), Is.EqualTo(12));
        }

        [Test]
        public void CleanBandName_TrimsAndDefaults()
        {
            Assert.That(CareerFlow.CleanBandName("  The Nails "), Is.EqualTo("The Nails"));
            Assert.That(CareerFlow.CleanBandName("   "), Is.EqualTo("The Garage Band"));
            Assert.That(CareerFlow.CleanBandName(null), Is.EqualTo("The Garage Band"));
            Assert.That(CareerFlow.CleanBandName(new string('x', 60)).Length, Is.EqualTo(40));
        }

        [Test]
        public void ClampTier_StaysInRange()
        {
            var save = new CareerSave();
            save.Tiers.Add(new CareerTier());
            save.Tiers.Add(new CareerTier());
            Assert.That(CareerFlow.ClampTier(save, -1), Is.EqualTo(0));
            Assert.That(CareerFlow.ClampTier(save, 5), Is.EqualTo(1));
            Assert.That(CareerFlow.ClampTier(new CareerSave(), 3), Is.EqualTo(0));
        }

        [Test]
        public void Wall_TellsOutroThenManagerThenMap()
        {
            var plan = CareerFlow.PlanReturn(Att(0, true), new AttemptOutcome(ProgressEvent.TierCompleted, FameEvent.Wall), 0, true);
            Assert.That(plan.Step, Is.EqualTo(ReturnStep.TierOutroThenMap));
            Assert.That(plan.ManagerWall, Is.True);
            Assert.That(plan.ManagerCallback, Is.False);
        }

        [Test]
        public void Reached_OnStay_GoesToMapViaCallback()
        {
            var plan = CareerFlow.PlanReturn(Att(0, true), new AttemptOutcome(ProgressEvent.None, FameEvent.Reached, 1), 0, true);
            Assert.That(plan.Step, Is.EqualTo(ReturnStep.CallbackThenMap));
            Assert.That(plan.ManagerCallback, Is.True);
            Assert.That(plan.ReachedTier, Is.EqualTo(1));
        }

        [Test]
        public void Reached_WithEncoreUnlocked_KeepsEncoreIntro()
        {
            var plan = CareerFlow.PlanReturn(Att(1, true), new AttemptOutcome(ProgressEvent.EncoreUnlocked, FameEvent.Reached, 2), 1, true);
            Assert.That(plan.Step, Is.EqualTo(ReturnStep.EncoreIntro));
            Assert.That(plan.ManagerCallback, Is.True);
            Assert.That(plan.ReachedTier, Is.EqualTo(2));
        }

        [Test]
        public void NoReaction_NeverActs()
        {
            var plan = CareerFlow.PlanReturn(null, new AttemptOutcome(ProgressEvent.TierCompleted, FameEvent.Reached, 1), 2, true);
            Assert.That(plan.Step, Is.EqualTo(ReturnStep.StayOnTier));
            Assert.That(plan.ManagerWall || plan.ManagerCallback, Is.False);
            Assert.That(plan.ReachedTier, Is.EqualTo(-1));
            Assert.That(plan.TierIndex, Is.EqualTo(2));
        }
            // ---- Story beats after a gig ----

        private static CareerSave FourTiers()
        {
            var save = new CareerSave();
            for (int i = 0; i < 4; i++)
            {
                save.Tiers.Add(new CareerTier
                {
                    Name = "Venue" + i,
                    Songs = new List<TierSong> { new TierSong { SongHash = "h" + i } },
                    Encore = new TierSong { SongHash = "e" + i },
                });
            }
            return save;
        }

        private static (StoryBeatKind, int)[] Beats(ReturnPlan plan, int tierCount = 4)
            => CareerFlow.BeatsAfterGig(plan, tierCount).Select(b => (b.Kind, b.TierIndex)).ToArray();

        [Test]
        public void BeatsAfterGig_TierCompletedWithWall()
        {
            var plan = new ReturnPlan { ShowReaction = true, TierIndex = 0, Step = ReturnStep.TierOutroThenMap, ManagerWall = true };
            Assert.That(Beats(plan), Is.EqualTo(new[]
            {
                (StoryBeatKind.SongReaction, 0), (StoryBeatKind.TierOutro, 0), (StoryBeatKind.ManagerWall, 1),
            }));
        }

        [Test]
        public void BeatsAfterGig_Callback()
        {
            var plan = new ReturnPlan { ShowReaction = true, TierIndex = 0, Step = ReturnStep.CallbackThenMap, ManagerCallback = true, ReachedTier = 1 };
            Assert.That(Beats(plan), Is.EqualTo(new[] { (StoryBeatKind.SongReaction, 0), (StoryBeatKind.ManagerCallback, 1) }));
        }

        [Test]
        public void BeatsAfterGig_EncoreUnlocked()
        {
            var plan = new ReturnPlan { ShowReaction = true, TierIndex = 0, Step = ReturnStep.EncoreIntro };
            Assert.That(Beats(plan), Is.EqualTo(new[] { (StoryBeatKind.SongReaction, 0) }));
        }

        [Test]
        public void BeatsAfterGig_FinalOutro()
        {
            var plan = new ReturnPlan { ShowReaction = true, TierIndex = 3, Step = ReturnStep.FinalOutroThenSlots };
            Assert.That(Beats(plan), Is.EqualTo(new[] { (StoryBeatKind.SongReaction, 3), (StoryBeatKind.TierOutro, 3) }));
        }

        [Test]
        public void BeatsAfterGig_LastVenueWallDropped()
        {
            var plan = new ReturnPlan { ShowReaction = true, TierIndex = 3, Step = ReturnStep.FinalOutroThenSlots, ManagerWall = true };
            Assert.That(Beats(plan).Any(b => b.Item1 == StoryBeatKind.ManagerWall), Is.False);
        }

        [Test]
        public void FollowUpIntro_AfterOutro_UnlockedNext()
        {
            var save = FourTiers();
            save.Tiers[1].Unlocked = true;
            Assert.That(CareerFlow.FollowUpIntro(save, StoryBeatKind.TierOutro, 0), Is.EqualTo(1));
        }

        [Test]
        public void FollowUpIntro_AfterOutro_LockedNext()
        {
            Assert.That(CareerFlow.FollowUpIntro(FourTiers(), StoryBeatKind.TierOutro, 0), Is.EqualTo(-1));
        }

        [Test]
        public void FollowUpIntro_AfterOutro_IntroAlreadyTold()
        {
            var save = FourTiers();
            save.Tiers[1].Unlocked = true;
            save.Story.Beats.Add(new StoryBeat { Kind = StoryBeatKind.TierIntro, TierIndex = 1 });
            Assert.That(CareerFlow.FollowUpIntro(save, StoryBeatKind.TierOutro, 0), Is.EqualTo(-1));
        }

        [Test]
        public void FollowUpIntro_AfterLastOutro()
        {
            Assert.That(CareerFlow.FollowUpIntro(FourTiers(), StoryBeatKind.TierOutro, 3), Is.EqualTo(-1));
        }

        [Test]
        public void FollowUpIntro_AfterCallback()
        {
            var save = FourTiers();
            save.Tiers[2].Unlocked = true;
            Assert.That(CareerFlow.FollowUpIntro(save, StoryBeatKind.ManagerCallback, 2), Is.EqualTo(2));
            Assert.That(CareerFlow.FollowUpIntro(save, StoryBeatKind.SongReaction, 2), Is.EqualTo(-1));
        }
    }
}
