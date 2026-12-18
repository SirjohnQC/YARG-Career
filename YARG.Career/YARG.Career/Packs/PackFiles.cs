using System;
using System.Collections.Generic;
using System.Linq;

namespace YARG.Career.Packs
{
    /// <summary>
    /// Which text files are career packs, and which copy wins when the game ships a pack and the player's
    /// song folders hold an edited copy of it.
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

        /// <summary>The file name players give their own setlists, e.g. yarg-career-setlist.txt.</summary>
        public const string SetlistName = "yarg-career-setlist";

        /// <summary>A .txt whose name starts with yarg-career-setlist (any case, anything after it).</summary>
        public static bool IsSetlistName(string fileName)
            => fileName != null
               && fileName.StartsWith(SetlistName, StringComparison.OrdinalIgnoreCase)
               && fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Every song-folder pack, then the game's packs whose pack name no song-folder pack uses, so an
        /// edited copy in the songs folder replaces the game's pack.
        /// </summary>
        public static List<CareerPack> Merge(IEnumerable<CareerPack> builtIn, IEnumerable<CareerPack> songFolders)
        {
            var merged = new List<CareerPack>(songFolders);
            var names = new HashSet<string>(merged.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
            merged.AddRange(builtIn.Where(p => !names.Contains(p.Name)));
            return merged;
        }
    }
}
