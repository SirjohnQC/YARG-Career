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

        /// <summary>
        /// Loads settings. Missing file: writes and returns defaults. Unreadable file:
        /// returns defaults without touching the file.
        /// </summary>
        public static CareerSettings LoadOrCreate(string path)
        {
            if (JsonFile.TryRead(path, out CareerSettings s))
            {
                return s;
            }

            var defaults = new CareerSettings();
            if (!File.Exists(path))
            {
                try
                {
                    JsonFile.WriteAtomic(path, defaults);
                }
                catch (IOException)
                {
                    // Non-fatal: defaults still usable.
                }
            }
            return defaults;
        }
    }
}
