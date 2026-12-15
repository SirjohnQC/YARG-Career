using System;
using YARG.Career.Model;

namespace YARG.Career.Progression
{
    public enum GigStamp
    {
        None,
        FirstPlay,
        NewBest,
    }

    /// <summary>What the gig report shows about fame after a passed song.</summary>
    public readonly struct GigFameSummary
    {
        /// <summary>Medium and up: the fame line and meter are drawn. Stamps show on every difficulty.</summary>
        public readonly bool ShowsFame;
        public readonly int Gain;
        public readonly GigStamp Stamp;
        public readonly float BestAfter;
        public readonly int FameAfter;
        /// <summary>The venue the meter points at, or -1.</summary>
        public readonly int GoalTier;
        public readonly int GoalRequired;
        public readonly bool GoalReached;

        public GigFameSummary(bool showsFame, int gain, GigStamp stamp, float bestAfter, int fameAfter,
            int goalTier, int goalRequired, bool goalReached)
        {
            ShowsFame = showsFame;
            Gain = gain;
            Stamp = stamp;
            BestAfter = bestAfter;
            FameAfter = fameAfter;
            GoalTier = goalTier;
            GoalRequired = goalRequired;
            GoalReached = goalReached;
        }
    }

    /// <summary>See docs/superpowers/specs/2026-12-15-career-fame-page-gig-report-design.md.</summary>
    public static class GigFame
    {
        /// <summary>Called after the pass is recorded, with the fame and best snapshotted just before it.</summary>
        public static GigFameSummary Summarize(CareerSave save, TierSong song, int fameBefore, float bestBefore,
            AttemptOutcome outcome)
        {
            int fameAfter = Fame.BandFame(save);
            float bestAfter = Fame.BestStars(song);
            var stamp = bestBefore <= 0f ? GigStamp.FirstPlay
                : bestAfter > bestBefore ? GigStamp.NewBest
                : GigStamp.None;

            int goal;
            bool reached;
            if (outcome.Fame == FameEvent.Reached)
            {
                // Keep the venue this pass opened, not the one after it.
                goal = outcome.ReachedTier;
                reached = true;
            }
            else
            {
                goal = Fame.NextGoalTier(save);
                reached = false; // only a pass that opened the venue says "enough for X!"; FameMeter words the rest
            }
            int required = goal >= 0 ? Fame.Required(save, goal) : 0;

            return new GigFameSummary(Fame.Applies(save), Math.Max(0, fameAfter - fameBefore), stamp, bestAfter,
                fameAfter, goal, required, reached);
        }
    }
}
