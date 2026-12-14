using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using YARG.Career.Persistence;
using YARG.Career.Scoring;
using YARG.Career.Setlist;
using YARG.Career.Story;
using YARG.Core.Logging;
using YARG.Helpers;

namespace YARG.Career
{
    /// <summary>Lazily builds and owns the career service and its dependencies.</summary>
    public static class CareerRuntime
    {
        public static CareerService Service { get; private set; }
        public static CareerSettings Settings { get; private set; }
        public static IReadOnlyList<TierDefinition> Tiers { get; private set; }
        public static string CareerDir { get; private set; }

        private static HttpClient _http;

        public static void EnsureInitialized()
        {
            if (Service != null)
            {
                return;
            }

            CareerDir = Path.Combine(PathHelper.PersistentDataPath, "career");
            Directory.CreateDirectory(CareerDir);

            Settings = CareerSettings.LoadOrCreate(Path.Combine(CareerDir, "career_settings.json"));
            string tiersPath = Path.Combine(Application.streamingAssetsPath, "career", "career_tiers.json");
            var tiers = TierDefinition.ParseList(File.ReadAllText(tiersPath));

            var timeout = TimeSpan.FromSeconds(Settings.TimeoutSeconds);

            // The HTTP timeout must not undercut the fallback timeout, or the primary would fail first.
            _http = new HttpClient { Timeout = timeout + TimeSpan.FromSeconds(5) };
            var writer = new FallbackStoryWriter(new OllamaStoryWriter(_http, Settings), new TemplateStoryWriter(), timeout);

            var cache = new DifficultyCache(Path.Combine(CareerDir, "difficulty_cache.json"));
            var library = new UnityCareerLibrary(cache, Settings.Weights);

            Tiers = tiers;
            Service = new CareerService(new CareerStore(CareerDir), library, writer, tiers);
        }

        /// <summary>Fire-and-forget: loads the Ollama model into memory. Never throws.</summary>
        public static void WarmUpStoryModel()
        {
            try
            {
                EnsureInitialized();
                string url = Settings.OllamaUrl.TrimEnd('/') + "/api/generate";
                string body = "{\"model\":" + Newtonsoft.Json.JsonConvert.ToString(Settings.Model) + ",\"prompt\":\"\"}";
                _ = WarmUpAsync(url, body);
            }
            catch (Exception e)
            {
                YargLogger.LogFormatDebug("Career: Ollama warm-up skipped: {0}", e.Message);
            }
        }

        private static async Task WarmUpAsync(string url, string body)
        {
            try
            {
                using var content = new StringContent(body, Encoding.UTF8, "application/json");
                using var response = await _http.PostAsync(url, content).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                YargLogger.LogFormatDebug("Career: Ollama warm-up failed: {0}", e.Message);
            }
        }
    }
}
