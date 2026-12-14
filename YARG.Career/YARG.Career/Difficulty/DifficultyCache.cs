using System.Collections.Generic;
using YARG.Career.Persistence;
using YARG.Core;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.Scoring
{
    public class DifficultyCache
    {
        private readonly string _path;
        private readonly Dictionary<string, ChartFeatures> _entries;

        public DifficultyCache(string path)
        {
            _path = path;
            _entries = JsonFile.TryRead(path, out Dictionary<string, ChartFeatures> loaded) && loaded != null
                ? loaded
                : new Dictionary<string, ChartFeatures>();
        }

        public bool TryGet(string songHash, Instrument i, CoreDifficulty d, out ChartFeatures f)
        {
            return _entries.TryGetValue(Key(songHash, i, d), out f);
        }

        public void Put(string songHash, Instrument i, CoreDifficulty d, ChartFeatures f)
        {
            _entries[Key(songHash, i, d)] = f;
        }

        public void Flush()
        {
            JsonFile.WriteAtomic(_path, _entries);
        }

        private static string Key(string hash, Instrument i, CoreDifficulty d) => $"{hash}|{i}|{d}";
    }
}
