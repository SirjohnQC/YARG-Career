using YARG.Career.Model;

namespace YARG.Career.Story
{
    /// <summary>The manager's face in a story dialog.</summary>
    public enum ManagerMood
    {
        Smug,
        Thrilled,
        Happy,
        Unimpressed,
        Angry,
    }

    /// <summary>Which face the manager pulls for a story beat; pure so it can be tested.</summary>
    public static class ManagerMoods
    {
        public static ManagerMood For(StoryBeatKind kind, AttemptRecord attempt)
        {
            switch (kind)
            {
                case StoryBeatKind.SongReaction:
                    if (attempt == null)
                    {
                        return ManagerMood.Smug;
                    }
                    if (!attempt.Passed)
                    {
                        return ManagerMood.Angry;
                    }
                    if (attempt.Stars >= 5)
                    {
                        return ManagerMood.Thrilled;
                    }
                    if (attempt.Stars == 4)
                    {
                        return ManagerMood.Happy;
                    }
                    return attempt.Stars == 3 ? ManagerMood.Smug : ManagerMood.Unimpressed;
                case StoryBeatKind.EncoreIntro:
                case StoryBeatKind.TierOutro:
                    return ManagerMood.Happy;
                case StoryBeatKind.ManagerWall:
                    return ManagerMood.Unimpressed;
                case StoryBeatKind.ManagerCallback:
                    return ManagerMood.Thrilled;
                default:
                    return ManagerMood.Smug;
            }
        }

        /// <summary>The sprite under the theme's Manager folder, e.g. manager_unimpressed.</summary>
        public static string SpriteName(ManagerMood mood)
        {
            return "manager_" + mood.ToString().ToLowerInvariant();
        }
    }
}
