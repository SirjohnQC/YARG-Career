using YARG.Career.Model;
using YARG.Career.Progression;

namespace YARG.Career
{
    /// <summary>Holds the career song currently being played, so gameplay hooks can see it.</summary>
    public static class CareerSession
    {
        // ---- In-gig state: set by Begin, cleared by End ----
        public static CareerSave Save { get; private set; }
        public static int TierIndex { get; private set; }
        public static TierSong Song { get; private set; }
        public static bool IsEncore { get; private set; }

        public static bool Active => Save != null && Song != null;

        // ---- Return state: survives End so the main menu (Task 12) can reopen the career Tier menu.
        // ---- The menu clears it with ClearReturn() after consuming it.

        /// <summary>True when the menu should open the career Tier menu instead of the main menu.</summary>
        public static bool ReturnToCareer { get; set; }

        /// <summary>The save to reopen when ReturnToCareer is set.</summary>
        public static CareerSave ReturnSave { get; set; }

        /// <summary>The tier of the gig that just ended, for reopening the Tier menu.</summary>
        public static int ReturnTierIndex { get; set; }

        /// <summary>The attempt to narrate as a SongReaction beat, or null.</summary>
        public static AttemptRecord PendingReaction { get; set; }

        /// <summary>The outcome of the last Record call (progress and fame events).</summary>
        public static AttemptOutcome LastOutcome { get; set; }

        /// <summary>Band fame just before the last Record call, for the fame stamp.</summary>
        public static int FameBefore { get; set; }

        /// <summary>The song's best stars just before the last Record call, for the fame stamp.</summary>
        public static float BestBefore { get; set; }

        public static void Begin(CareerSave save, int tier, TierSong song, bool encore)
        {
            Save = save;
            TierIndex = tier;
            Song = song;
            IsEncore = encore;
        }

        /// <summary>Clears only the in-gig fields. The return fields are left for the menu.</summary>
        public static void End()
        {
            Save = null;
            TierIndex = 0;
            Song = null;
            IsEncore = false;
        }

        /// <summary>Called by the menu after it has consumed the return fields.</summary>
        public static void ClearReturn()
        {
            ReturnToCareer = false;
            ReturnSave = null;
            ReturnTierIndex = 0;
            PendingReaction = null;
            LastOutcome = default;
            FameBefore = 0;
            BestBefore = 0;
        }
    }
}
