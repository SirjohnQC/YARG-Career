using System.Text;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    public static class StoryLimits
    {
        public const int SongReactionText = 240;
        public const int ManagerText = 300;
        public const int DefaultText = 450;
        public const int Summary = 1000;
        public const int MaxCast = 8;
        public const int CastName = 60;
        public const int CastRole = 60;
        public const int CastDescription = 200;
        public const int BandOrigin = 80;
        public const int MaxMembers = 6;
        public const int MemberField = 60;

        /// <summary>Character cap for a beat's text.</summary>
        public static int TextLimit(StoryBeatKind kind)
        {
            switch (kind)
            {
                case StoryBeatKind.SongReaction:
                    return SongReactionText;
                case StoryBeatKind.ManagerWall:
                case StoryBeatKind.ManagerCallback:
                    return ManagerText;
                default:
                    return DefaultText;
            }
        }

        /// <summary>Most sentences a beat's text keeps: quick lines for reactions and the manager.</summary>
        public static int MaxSentences(StoryBeatKind kind)
        {
            switch (kind)
            {
                case StoryBeatKind.SongReaction:
                case StoryBeatKind.ManagerWall:
                case StoryBeatKind.ManagerCallback:
                    return 2;
                default:
                    return 3;
            }
        }

        /// <summary>
        /// One paragraph of at most <paramref name="maxSentences"/> sentences and <paramref name="maxChars"/>
        /// characters: line breaks become spaces, and a cut lands after a whole sentence when one fits in at
        /// least half the cap (else a hard cut). An ellipsis does not end a sentence.
        /// </summary>
        public static string Shorten(string text, int maxChars, int maxSentences)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
            var sb = new StringBuilder(text.Length);
            bool space = false;
            foreach (char c in text.Trim())
            {
                if (char.IsWhiteSpace(c))
                {
                    space = true;
                    continue;
                }
                if (space)
                {
                    sb.Append(' ');
                    space = false;
                }
                sb.Append(c);
            }
            string s = sb.ToString();

            int sentences = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '.' && s[i] != '!' && s[i] != '?')
                {
                    continue;
                }
                int run = i;
                int dots = 0;
                while (run < s.Length && (s[run] == '.' || s[run] == '!' || s[run] == '?'))
                {
                    if (s[run] == '.')
                    {
                        dots++;
                    }
                    run++;
                }
                while (run < s.Length && (s[run] == '"' || s[run] == '\'' || s[run] == ')' || s[run] == '\u201D' || s[run] == '\u2019'))
                {
                    run++;
                }
                i = run - 1;
                bool ellipsis = dots >= 2;
                if (ellipsis || (run < s.Length && s[run] != ' '))
                {
                    continue;
                }
                if (++sentences >= maxSentences && run < s.Length)
                {
                    s = s.Substring(0, run);
                    break;
                }
            }

            if (s.Length <= maxChars)
            {
                return s;
            }
            int cut = s.LastIndexOfAny(new[] { '.', '!', '?' }, maxChars - 1);
            if (cut >= 0 && cut + 1 >= maxChars / 2)
            {
                return s.Substring(0, cut + 1).Trim();
            }
            return s.Substring(0, maxChars).Trim();
        }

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
