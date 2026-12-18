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
        private static string CopiedMarker => Path.Combine(PathHelper.PersistentDataPath, "career", "setlist-copied");

        /// <summary>
        /// Reads every pack, sorted by name. In the song folders, a pack is any yarg-career-setlist*.txt, or any
        /// small .txt whose first real line is "pack:"; other text files are skipped quietly. A song-folder pack
        /// replaces the game's pack of the same pack name. <paramref name="failed"/> counts the packs that could
        /// not be read (each one is logged).
        /// </summary>
        public static IReadOnlyList<CareerPack> Load(out int failed)
        {
            int errors = 0;
            void Fail(string path, string error)
            {
                errors++;
                YargLogger.LogWarning($"Career pack ({path}): " + error);
            }

            string[] builtInFiles = ListBuiltIn();
            var builtIn = new List<CareerPack>();
            foreach (string path in builtInFiles)
            {
                var pack = Read(path, null, Fail);
                if (pack != null)
                {
                    builtIn.Add(pack);
                }
            }

            var fromSongs = new List<CareerPack>();
            foreach (string folder in SongFolders())
            {
                foreach (string path in TextFilesIn(folder))
                {
                    bool named = PackFiles.IsSetlistName(Path.GetFileName(path));
                    string text = ReadSmall(path);
                    if (text == null)
                    {
                        if (named)
                        {
                            Fail(path, "could not read the file (or it is over 64 KB)");
                        }
                        continue;
                    }
                    if (!named && !PackFiles.IsPackText(text))
                    {
                        continue;
                    }
                    var pack = Read(path, text, Fail);
                    if (pack != null)
                    {
                        pack.FileName = path; // several song folders can each hold a yarg-career-setlist.txt
                        fromSongs.Add(pack);
                    }
                }
            }

            fromSongs.AddRange(CopyToSongFolderOnce(builtInFiles, builtIn, fromSongs));
            failed = errors;
            return PackFiles.Merge(builtIn, fromSongs)
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static CareerPack Read(string path, string text, Action<string, string> fail)
        {
            try
            {
                var result = PackParser.Parse(Path.GetFileName(path), text ?? File.ReadAllText(path));
                if (result.Ok)
                {
                    return result.Pack;
                }
                fail(path, result.Error);
            }
            catch (Exception e)
            {
                fail(path, e.Message);
            }
            return null;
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

        private static IEnumerable<string> TextFilesIn(string folder)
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
        /// The first time, copies the game's packs to "Career Packs" in the first song folder as
        /// yarg-career-setlist.txt, so players can open, edit and copy it next to their songs. Done once: a
        /// deleted copy is not brought back. Packs the song folders already hold (same pack name) are skipped.
        /// Returns the copies made, already read.
        /// </summary>
        private static List<CareerPack> CopyToSongFolderOnce(string[] files, List<CareerPack> builtIn,
            List<CareerPack> fromSongs)
        {
            var copies = new List<CareerPack>();
            try
            {
                string first = SongFolders().FirstOrDefault();
                if (first == null || builtIn.Count == 0 || File.Exists(CopiedMarker))
                {
                    return copies;
                }
                string target = Path.Combine(first, SongFolderName);
                var have = new HashSet<string>(fromSongs.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Length; i++)
                {
                    var pack = builtIn.FirstOrDefault(p =>
                        string.Equals(p.FileName, Path.GetFileName(files[i]), StringComparison.OrdinalIgnoreCase));
                    if (pack == null || have.Contains(pack.Name))
                    {
                        continue;
                    }
                    string name = copies.Count == 0
                        ? PackFiles.SetlistName + ".txt"
                        : $"{PackFiles.SetlistName}-{Path.GetFileNameWithoutExtension(files[i])}.txt";
                    string copy = Path.Combine(target, name);
                    if (File.Exists(copy))
                    {
                        continue;
                    }
                    Directory.CreateDirectory(target);
                    File.Copy(files[i], copy);
                    var read = PackParser.Parse(name, File.ReadAllText(copy));
                    if (read.Ok)
                    {
                        read.Pack.FileName = copy;
                        copies.Add(read.Pack);
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(CopiedMarker));
                File.WriteAllText(CopiedMarker, target);
                if (copies.Count > 0)
                {
                    YargLogger.LogInfo($"Career: copied the career setlist to {target}");
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: failed to copy the career setlist to the song folder");
            }
            return copies;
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
