using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace YARG.Career.Persistence
{
    /// <summary>Remembers the last songs ticked in the song picker, beside the career saves.</summary>
    public static class PicksStore
    {
        public const string FileName = "career_picks.json";

        private class PicksFile
        {
            public List<string> Hashes = new List<string>();
        }

        public static List<string> Load(string directory)
        {
            if (JsonFile.TryRead(Path.Combine(directory, FileName), out PicksFile file) && file.Hashes != null)
            {
                return file.Hashes.Where(h => !string.IsNullOrEmpty(h)).Distinct().ToList();
            }
            return new List<string>();
        }

        public static void Save(string directory, IEnumerable<string> hashes)
        {
            var file = new PicksFile { Hashes = hashes.Distinct().ToList() };
            JsonFile.WriteAtomic(Path.Combine(directory, FileName), file);
        }
    }
}
