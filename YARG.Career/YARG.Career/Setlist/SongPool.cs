using System.Collections.Generic;
using System.Linq;

namespace YARG.Career.Setlist
{
    /// <summary>Restricts the eligible songs to a career's picked pool (null pool = whole library).</summary>
    public static class SongPool
    {
        public static IReadOnlyList<ScoredSong> Filter(IReadOnlyList<ScoredSong> eligible, ICollection<string> pool)
        {
            if (pool == null)
            {
                return eligible;
            }

            var set = pool as HashSet<string> ?? new HashSet<string>(pool);
            return eligible.Where(s => set.Contains(s.Hash)).ToList();
        }
    }
}
