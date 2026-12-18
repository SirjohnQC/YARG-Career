using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YARG.Career.Menus;
using YARG.Career.Packs;
using YARG.Core.Logging;
using YARG.Helpers;
using YARG.Settings;

namespace YARG.Career
{
    /// <summary>
    /// Career packs on disk: the game's own (StreamingAssets/career/packs/*.txt) plus any pack file in the song
    /// folders YARG scans, and the chart search for a missing song.
    /// </summary>
    public static class CareerPacks
    {
        /// <summary>Where the game's packs are copied for editing, inside the first song folder.</summary>
        public const string SongFolderName = "Career Packs";

        /// <summary>Larger text files are not packs (a full 8-venue pack is about 3 KB).</summary>
        private const long MaxPackBytes = 64 * 1024;

        private static string Root => Path.Combine(Application.streamingAssetsPath, "career", "packs");
        private static string SeededMarker => Path.Combine(PathHelper.PersistentDataPath, "career", "packs-copied");

        /// <summary>
        /// Reads every pack file, sorted by name. A pack in a song folder replaces the game's pack of the same
        /// file name. <paramref name="failed"/> counts the pack files that could not be read (each one is
        /// logged); text files that are not packs are skipped quietly.
        /// </summary>
        public static IReadOnlyList<CareerPack> Load(out int failed)
        {
            failed = 0;
            var packs = new List<CareerPack>();
            string[] builtIn = ListBuiltIn();
            CopyToSongFolderOnce(builtIn);

            var texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var fromSongs = new List<string>();
            foreach (string folder in SongFolders())
            {
                foreach (string path in PackFilesIn(folder))
                {
                    string text = ReadSmall(path);
                    if (text != null && PackFiles.IsPackText(text))
                    {
                        texts[path] = text;
                        fromSongs.Add(path);
                    }
                }
            }

            foreach (string path in PackFiles.Pick(builtIn, fromSongs))
            {
                string error;
                try
                {
                    string text = texts.TryGetValue(path, out var known) ? known : File.ReadAllText(path);
                    var result = PackParser.Parse(Path.GetFileName(path), text);
                    if (result.Ok)
                    {
                        packs.Add(result.Pack);
                        continue;
                    }
                    error = result.Error;
                }
                catch (Exception e)
                {
                    error = $"{Path.GetFileName(path)}: {e.Message}";
                }
                failed++;
                YargLogger.LogWarning($"Career pack ({path}): " + error);
            }

            return packs.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string[] ListBuiltIn()
        {
            try
            {
                return Directory.Exists(Root)
                    ? Directory.GetFiles(Root, "*.txt").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray()
                    : Array.Empty<string>();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: failed to list career packs");
                return Array.Empty<string>();
            }
        }

        private static IEnumerable<string> SongFolders()
        {
            var folders = SettingsManager.Settings?.SongFolders;
            if (folders == null)
            {
                return Array.Empty<string>();
            }
            return folders.Where(f => !string.IsNullOrWhiteSpace(f) && Directory.Exists(f))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static IEnumerable<string> PackFilesIn(string folder)
        {
            try
            {
                var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
                return Directory.EnumerateFiles(folder, "*.txt", options)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, $"Career: failed to look for packs in {folder}");
                return Array.Empty<string>();
            }
        }

        private static string ReadSmall(string path)
        {
            try
            {
                return new FileInfo(path).Length <= MaxPackBytes ? File.ReadAllText(path) : null;
            }
            catch (Exception)
            {
                return null; // unreadable text in a song folder is not our business
            }
        }

        /// <summary>
        /// The first time, copies the game's packs to "Career Packs" in the first song folder, so the player
        /// can open and edit them next to their songs. Done once: a deleted copy is not brought back.
        /// </summary>
        private static void CopyToSongFolderOnce(string[] builtIn)
        {
            try
            {
                string first = SongFolders().FirstOrDefault();
                if (first == null || builtIn.Length == 0 || File.Exists(SeededMarker))
                {
                    return;
                }
                string target = Path.Combine(first, SongFolderName);
                Directory.CreateDirectory(target);
                foreach (string path in builtIn)
                {
                    string copy = Path.Combine(target, Path.GetFileName(path));
                    if (!File.Exists(copy))
                    {
                        File.Copy(path, copy);
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(SeededMarker));
                File.WriteAllText(SeededMarker, target);
                YargLogger.LogInfo($"Career: copied the career packs to {target}");
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: failed to copy the career packs to the song folder");
            }
        }

        /// <summary>Asks which chart site to search for a missing song, then opens it in the browser.</summary>
        public static async UniTask ShowSearch(PackSpelling s, CancellationToken ct)
        {
            if (s == null)
            {
                return;
            }
            var sites = (ChartSite[]) Enum.GetValues(typeof(ChartSite));
            var options = sites.Select(ChartSearch.SiteName).Append("Back").ToArray();
            int choice = await CareerDialogs.ChoiceAsync($"{s.Artist} - {s.Title}", "Not installed. Search a chart site:",
                ct, options);
            if (choice >= 0 && choice < sites.Length)
            {
                Application.OpenURL(ChartSearch.Url(sites[choice], s.Artist, s.Title));
            }
        }
    }
}
