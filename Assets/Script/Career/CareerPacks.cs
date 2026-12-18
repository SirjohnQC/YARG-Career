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

namespace YARG.Career
{
    /// <summary>Career packs on disk (StreamingAssets/career/packs/*.txt) and the chart search for a missing song.</summary>
    public static class CareerPacks
    {
        private static string Root => Path.Combine(Application.streamingAssetsPath, "career", "packs");

        /// <summary>
        /// Reads every pack file, sorted by name. <paramref name="failed"/> counts the files that could not be read
        /// (each one is logged).
        /// </summary>
        public static IReadOnlyList<CareerPack> Load(out int failed)
        {
            failed = 0;
            var packs = new List<CareerPack>();
            string[] files;
            try
            {
                files = Directory.Exists(Root) ? Directory.GetFiles(Root, "*.txt") : Array.Empty<string>();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: failed to list career packs");
                return packs;
            }

            foreach (string path in files)
            {
                string error;
                try
                {
                    var result = PackParser.Parse(Path.GetFileName(path), File.ReadAllText(path));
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
                YargLogger.LogWarning("Career pack: " + error);
            }

            return packs.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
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
