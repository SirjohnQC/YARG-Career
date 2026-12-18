using System;
using System.Collections.Generic;

namespace YARG.Career.Packs
{
    /// <summary>
    /// Which text files are career packs, and which copy wins when the game ships one and the player's song
    /// folders hold another with the same file name.
    /// </summary>
    public static class PackFiles
    {
        /// <summary>
        /// A pack's first real line (skipping blanks and # comments) is "pack:". Song readmes and other text
        /// files in a song folder are not packs and are ignored without a warning.
        /// </summary>
        public static bool IsPackText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim().TrimStart('﻿').Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }
                if (!line.StartsWith("pack", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                return line.Substring(4).TrimStart().StartsWith(":");
            }
            return false;
        }

        /// <summary>
        /// Song-folder packs first (the first of a file name wins), then built-in packs whose file name no
        /// song-folder pack has, so an edited copy in the songs folder replaces the game's copy.
        /// </summary>
        public static List<string> Pick(IEnumerable<string> builtIn, IEnumerable<string> songFolders)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var picked = new List<string>();
            foreach (string path in songFolders)
            {
                if (seen.Add(NameOf(path)))
                {
                    picked.Add(path);
                }
            }
            foreach (string path in builtIn)
            {
                if (seen.Add(NameOf(path)))
                {
                    picked.Add(path);
                }
            }
            return picked;
        }

        private static string NameOf(string path)
        {
            int cut = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
            return path.Substring(cut + 1);
        }
    }
}
