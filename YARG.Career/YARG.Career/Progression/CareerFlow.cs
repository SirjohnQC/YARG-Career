using System;
using System.Linq;
using YARG.Career.Model;
using YARG.Career.Setlist;
using YARG.Core;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.Progression
{
    /// <summary>What the Tier menu does after the SongReaction when the player comes back from a gig.</summary>
    public enum ReturnStep
    {
        /// <summary>Stay on the Tier menu.</summary>
        StayOnTier,
        /// <summary>Tell the EncoreIntro, then offer to launch the encore (or "Later").</summary>
        EncoreIntro,
        /// <summary>Tell the TierOutro, then go back to the Tier Map.</summary>
        TierOutroThenMap,
        /// <summary>Tell the final outro, then go back to the career slots.</summary>
        FinalOutroThenSlots,
        /// <summary>The manager calls back (fame reached the next venue), then go to the Tier Map.</summary>
        CallbackThenMap,
    }

    public class ReturnPlan
    {
        public bool ShowReaction;
        public int TierIndex;
        public ReturnStep Step;
        /// <summary>After the outro, the manager says fame is short for the next venue.</summary>
        public bool ManagerWall;
        /// <summary>After the reaction, the manager calls: fame opened <see cref="ReachedTier"/>.</summary>
        public bool ManagerCallback;
        public int ReachedTier = -1;
    }

    /// <summary>Pure decisions and labels for the career menus.</summary>
    public static class CareerFlow
    {
        /// <summary>The difficulties a new career can use, easiest first.</summary>
        public static readonly CoreDifficulty[] OfferedDifficulties =
        {
            CoreDifficulty.Easy,
            CoreDifficulty.Medium,
            CoreDifficulty.Hard,
            CoreDifficulty.Expert,
        };

        /// <summary>The instruments a new career can use.</summary>
        public static readonly Instrument[] OfferedInstruments =
        {
            Instrument.FiveFretGuitar,
            Instrument.FiveFretBass,
        };

        /// <summary>
        /// The option <paramref name="delta"/> steps away from <paramref name="current"/>, wrapping both ways.
        /// Returns the first option if <paramref name="current"/> isn't offered.
        /// </summary>
        public static T Step<T>(System.Collections.Generic.IReadOnlyList<T> options, T current, int delta)
        {
            int n = options.Count;
            for (int i = 0; i < n; i++)
            {
                if (Equals(options[i], current))
                {
                    return options[((i + delta) % n + n) % n];
                }
            }
            return options[0];
        }

        public static int MinSongs =>TierLayout.MinTiers * TierLayout.SongsPerTier;

        public static string InstrumentName(Instrument instrument)
        {
            return instrument == Instrument.FiveFretBass ? "Bass" : "Guitar";
        }

        public static string DifficultyName(CoreDifficulty difficulty)
        {
            return difficulty.ToString();
        }

        public static string NotEnoughPicksMessage(int picked) => $"Pick at least {MinSongs} songs. You have {picked}.";

        public static string NotEnoughSongsMessage(Instrument instrument, CoreDifficulty difficulty)
        {
            return $"Add at least {MinSongs} songs charted for {InstrumentName(instrument)} on {DifficultyName(difficulty)}";
        }

        /// <summary>Trims a band name; blank becomes the default.</summary>
        public static string CleanBandName(string? name)
        {
            const string fallback = "The Garage Band";
            const int max = 40;
            if (string.IsNullOrWhiteSpace(name))
            {
                return fallback;
            }
            string trimmed = name!.Trim();
            return trimmed.Length > max ? trimmed.Substring(0, max).TrimEnd() : trimmed;
        }

        /// <summary>
        /// Decides the return-from-gig flow. The reaction is narrated when there is one; the event picks
        /// what follows. The tier comes from the attempt when there is one, else from the gig's tier.
        /// </summary>
        public static ReturnPlan PlanReturn(AttemptRecord? reaction, ProgressEvent ev, int gigTierIndex)
        {
            return PlanReturn(reaction, new AttemptOutcome(ev, FameEvent.None), gigTierIndex, fameApplies: false);
        }

        /// <summary>
        /// The return flow with fame. Order of telling: reaction, then the manager's call-back, then the step.
        /// A wall is told after the venue's outro.
        /// </summary>
        public static ReturnPlan PlanReturn(AttemptRecord? reaction, AttemptOutcome outcome, int gigTierIndex, bool fameApplies)
        {
            var ev = outcome.Progress;
            var plan = new ReturnPlan
            {
                ShowReaction = reaction != null,
                TierIndex = reaction != null ? reaction.TierIndex : gigTierIndex,
            };

            switch (ev)
            {
                case ProgressEvent.EncoreUnlocked:
                    plan.Step = ReturnStep.EncoreIntro;
                    break;
                case ProgressEvent.TierCompleted:
                    plan.Step = ReturnStep.TierOutroThenMap;
                    break;
                case ProgressEvent.CareerCompleted:
                    plan.Step = ReturnStep.FinalOutroThenSlots;
                    break;
                default:
                    plan.Step = ReturnStep.StayOnTier;
                    break;
            }

            // An event without an attempt can't happen (events come from Record), but never act on one blindly.
            if (reaction == null)
            {
                plan.Step = ReturnStep.StayOnTier;
                return plan;
            }

            plan.ManagerWall = outcome.Fame == FameEvent.Wall;
            if (outcome.Fame == FameEvent.Reached)
            {
                plan.ManagerCallback = true;
                plan.ReachedTier = outcome.ReachedTier;
                if (plan.Step == ReturnStep.StayOnTier)
                {
                    plan.Step = ReturnStep.CallbackThenMap;
                }
            }
            return plan;
        }

        /// <summary>
        /// The story beats a gig result queues, in telling order: reaction, call-back, outro, wall.
        /// The encore line is not here: it depends on the player's choice.
        /// </summary>
        public static System.Collections.Generic.List<(StoryBeatKind Kind, int TierIndex)> BeatsAfterGig(ReturnPlan plan, int tierCount)
        {
            var beats = new System.Collections.Generic.List<(StoryBeatKind Kind, int TierIndex)>();
            if (plan.ShowReaction)
            {
                beats.Add((StoryBeatKind.SongReaction, plan.TierIndex));
            }
            if (plan.ManagerCallback && plan.ReachedTier >= 0)
            {
                beats.Add((StoryBeatKind.ManagerCallback, plan.ReachedTier));
            }
            if (plan.Step == ReturnStep.TierOutroThenMap || plan.Step == ReturnStep.FinalOutroThenSlots)
            {
                beats.Add((StoryBeatKind.TierOutro, plan.TierIndex));
            }
            if (plan.ManagerWall && plan.TierIndex + 1 < tierCount)
            {
                beats.Add((StoryBeatKind.ManagerWall, plan.TierIndex + 1));
            }
            return beats;
        }

        /// <summary>
        /// The venue whose TierIntro to queue now that <paramref name="applied"/> was told, or -1: the next venue
        /// after an outro (once it is open), or the venue a call-back opened.
        /// </summary>
        public static int FollowUpIntro(CareerSave save, StoryBeatKind applied, int tierIndex)
        {
            int venue;
            switch (applied)
            {
                case StoryBeatKind.TierOutro:
                    venue = tierIndex + 1;
                    if (venue >= save.Tiers.Count || !save.Tiers[venue].Unlocked)
                    {
                        return -1;
                    }
                    break;
                case StoryBeatKind.ManagerCallback:
                    venue = tierIndex;
                    if (venue < 0 || venue >= save.Tiers.Count)
                    {
                        return -1;
                    }
                    break;
                default:
                    return -1;
            }
            return NeedsTierIntro(save, venue) ? venue : -1;
        }

        /// <summary>True until a TierIntro has been told for this tier (first visit only).</summary>
        public static bool NeedsTierIntro(CareerSave save, int tierIndex)
        {
            return !save.Story.Beats.Any(b => b.Kind == StoryBeatKind.TierIntro && b.TierIndex == tierIndex);
        }

        public static int TierStars(CareerTier tier)
        {
            int total = tier.Songs.Sum(s => s.BestStars);
            if (tier.Encore != null)
            {
                total += tier.Encore.BestStars;
            }
            return total;
        }

        /// <summary>Clamps a tier index into the save's range.</summary>
        public static int ClampTier(CareerSave save, int tierIndex)
        {
            if (save.Tiers.Count == 0)
            {
                return 0;
            }
            return Math.Max(0, Math.Min(tierIndex, save.Tiers.Count - 1));
        }

        /// <summary>One-line label for an occupied career slot.</summary>
        public static string SlotLabel(int slot, CareerSave save)
        {
            int tier = save.CurrentTierIndex;
            string tierName = save.Tiers.Count > 0 ? save.Tiers[tier].Name : "";
            return $"Slot {slot}: {save.BandName} - Tier {tier + 1}/{save.Tiers.Count} {tierName} - {CareerProgress.TotalStars(save)} stars";
        }
    }
}
