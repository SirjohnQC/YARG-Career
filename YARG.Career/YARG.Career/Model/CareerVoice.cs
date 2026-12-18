using System;
using System.Collections.Generic;

namespace YARG.Career.Model
{
    /// <summary>The band's voice for the career's spoken lines (win, fail, high score): male or female.</summary>
    public static class CareerVoice
    {
        public const string Male = "male";
        public const string Female = "female";

        /// <summary>The voices in the order New Career shows them.</summary>
        public static readonly IReadOnlyList<string> All = new[] { Male, Female };

        public static readonly IReadOnlyList<string> Labels = new[] { "Male", "Female" };

        /// <summary>"female" (any case) stays female; anything else, missing included, is male.</summary>
        public static string Normalize(string voice)
        {
            return string.Equals(voice, Female, StringComparison.OrdinalIgnoreCase) ? Female : Male;
        }
    }
}
