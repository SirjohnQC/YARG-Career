using YARG.Career.Model;

namespace YARG.Career
{
    /// <summary>Holds the career song currently being played, so gameplay hooks can see it.</summary>
    public static class CareerSession
    {
        public static CareerSave Save { get; private set; }
        public static int TierIndex { get; private set; }
        public static TierSong Song { get; private set; }
        public static bool IsEncore { get; private set; }

        public static bool Active => Save != null && Song != null;

        public static void Begin(CareerSave save, int tier, TierSong song, bool encore)
        {
            Save = save;
            TierIndex = tier;
            Song = song;
            IsEncore = encore;
        }

        public static void End()
        {
            Save = null;
            TierIndex = 0;
            Song = null;
            IsEncore = false;
        }
    }
}
