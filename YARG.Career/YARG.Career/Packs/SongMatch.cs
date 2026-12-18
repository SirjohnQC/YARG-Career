using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using YARG.Career.Setlist;

namespace YARG.Career.Packs
{
    /// <summary>The player's eligible songs, indexed by normalized "artist, title".</summary>
    public class SongIndex
    {
        internal readonly Dictionary<string, List<ScoredSong>> Map = new Dictionary<string, List<ScoredSong>>();
        private readonly HashSet<string> _hashes = new HashSet<string>();

        /// <summary>True if the library has a chart with this hash, whatever its name.</summary>
        public bool Contains(string? hash) => !string.IsNullOrEmpty(hash) && _hashes.Contains(hash!);

        public SongIndex(IReadOnlyList<ScoredSong> eligible)
        {
            foreach (var song in eligible)
            {
                if (string.IsNullOrEmpty(song.Hash))
                {
                    continue;
                }

                var key = SongMatch.Key(song.Artist, song.Title);
                if (!Map.TryGetValue(key, out var list))
                {
                    list = new List<ScoredSong>();
                    Map[key] = list;
                }
                list.Add(song);
            }

            foreach (var list in Map.Values)
            {
                list.Sort((a, b) => string.CompareOrdinal(a.Hash, b.Hash));
            }
            foreach (var song in eligible)
            {
                if (!string.IsNullOrEmpty(song.Hash))
                {
                    _hashes.Add(song.Hash);
                }
            }
        }
    }

    /// <summary>Lenient matching of pack song names against library songs.</summary>
    public static class SongMatch
    {
        private static readonly Regex BracketedFeat =
            new Regex(@"[\(\[]\s*(feat|ft)\b[^\)\]]*[\)\]]", RegexOptions.CultureInvariant);

        private static readonly Regex TrailingFeat =
            new Regex(@"\s(feat\.?|ft\.?|featuring)\s.*$", RegexOptions.CultureInvariant);

        private static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.CultureInvariant);

        public static string NormalizeTitle(string? title) => Normalize(title);

        public static string NormalizeArtist(string? artist)
        {
            var n = Normalize(artist);
            return n.StartsWith("the ", StringComparison.Ordinal) ? n.Substring(4).TrimStart() : n;
        }

        internal static string Key(string? artist, string? title) =>
            NormalizeArtist(artist) + "\u0001" + NormalizeTitle(title);

        /// <summary>The first spelling (in order) that matches wins; among songs matching it, the lowest hash.</summary>
        public static ScoredSong? Find(IReadOnlyList<PackSpelling> spellings, SongIndex index)
        {
            foreach (var spelling in spellings)
            {
                if (index.Map.TryGetValue(Key(spelling.Artist, spelling.Title), out var list) && list.Count > 0)
                {
                    return list[0];
                }
            }

            return null;
        }

        /// <summary>The chart with <paramref name="hash"/> among the songs matching any of the spellings, or null.</summary>
        public static ScoredSong? FindHash(IReadOnlyList<PackSpelling> spellings, SongIndex index, string? hash)
        {
            if (string.IsNullOrEmpty(hash))
            {
                return null;
            }
            foreach (var spelling in spellings)
            {
                if (index.Map.TryGetValue(Key(spelling.Artist, spelling.Title), out var list))
                {
                    foreach (var song in list)
                    {
                        if (song.Hash == hash)
                        {
                            return song;
                        }
                    }
                }
            }

            return null;
        }

        private static string Normalize(string? input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return "";
            }

            var s = input!.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(s.Length);
            foreach (var c in s)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }

            s = BracketedFeat.Replace(sb.ToString(), " ");
            s = TrailingFeat.Replace(s, "");
            s = s.Replace("&", " and ").Replace("'", "").Replace("\u2019", "");

            sb.Clear();
            foreach (var c in s)
            {
                sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }

            return Spaces.Replace(sb.ToString(), " ").Trim();
        }
    }
}
