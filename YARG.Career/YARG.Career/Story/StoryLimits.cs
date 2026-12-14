namespace YARG.Career.Story
{
    public static class StoryLimits
    {
        public const int SongReactionText = 400;
        public const int DefaultText = 1200;
        public const int Summary = 1000;
        public const int MaxCast = 8;
        public const int CastName = 60;
        public const int CastRole = 60;
        public const int CastDescription = 200;
        public const int BandOrigin = 80;
        public const int MaxMembers = 6;
        public const int MemberField = 60;

        /// <summary>Trims and hard-caps; returns null when blank or null.</summary>
        public static string Clean(string s, int max)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                return null;
            }
            s = s.Trim();
            return s.Length > max ? s.Substring(0, max).Trim() : s;
        }
    }
}
