using System.IO;
using YARG.Career.Persistence;
using YARG.Career.Scoring;

namespace YARG.Career.Story
{
    public class CareerSettings
    {
        public string OllamaUrl = "http://localhost:11434";
        public string Model = "llama3.1:8b";
        public int TimeoutSeconds = 25;
        public ScoreWeights Weights = new ScoreWeights();

        public const int MaxTimeoutSeconds = 25;

        private void Normalize()
        {
            var d = new CareerSettings();
            if (string.IsNullOrWhiteSpace(OllamaUrl))
            {
                OllamaUrl = d.OllamaUrl;
            }
            if (string.IsNullOrWhiteSpace(Model))
            {
                Model = d.Model;
            }
            if (Weights == null)
            {
                Weights = new ScoreWeights();
            }
            TimeoutSeconds = System.Math.Min(System.Math.Max(TimeoutSeconds, 1), MaxTimeoutSeconds);
        }

        /// <summary>
        /// Loads settings. Missing file: writes and returns defaults. Unreadable file:
        /// returns defaults without touching the file.
        /// </summary>
        public static CareerSettings LoadOrCreate(string path)
        {
            if (JsonFile.TryRead(path, out CareerSettings s))
            {
                s.Normalize();
                return s;
            }

            var defaults = new CareerSettings();
            if (!File.Exists(path))
            {
                try
                {
                    JsonFile.WriteAtomic(path, defaults);
                }
                catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
                {
                    // Non-fatal: defaults still usable.
                }
            }
            return defaults;
        }
    }
}
