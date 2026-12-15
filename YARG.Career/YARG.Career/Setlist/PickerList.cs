using System;
using System.Collections.Generic;
using System.Linq;

namespace YARG.Career.Setlist
{
    /// <summary>
    /// The song picker's list: eligible songs sorted by artist then title, with search,
    /// a picked-only view, difficulty dots and the header counter. Pure logic, no Unity.
    /// </summary>
    public class PickerList
    {
        public const int MinPicks = TierLayout.MinTiers * TierLayout.SongsPerTier;
        private const int FullPicks = TierLayout.MaxTiers * TierLayout.SongsPerTier;

        private readonly List<ScoredSong> _sorted;
        private readonly HashSet<string> _eligible;
        private readonly Dictionary<string, int> _dots;
        // Ordered set: every picked hash, including songs not eligible right now.
        private readonly List<string> _pickedOrder;
        private readonly HashSet<string> _picked;

        private string _search = "";
        private bool _pickedOnly;
        private List<ScoredSong> _visible;

        public PickerList(IReadOnlyList<ScoredSong> eligible, IEnumerable<string> picked)
        {
            var seen = new HashSet<string>();
            var usable = new List<ScoredSong>();
            foreach (var s in eligible ?? Array.Empty<ScoredSong>())
            {
                if (s == null || string.IsNullOrEmpty(s.Hash) || s.LengthSeconds > TierLayout.MaxLengthSeconds
                    || !seen.Add(s.Hash))
                {
                    continue;
                }
                usable.Add(s);
            }

            _eligible = seen;
            _sorted = usable
                .OrderBy(s => s.Artist ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(s => s.Title ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(s => s.Hash, StringComparer.Ordinal)
                .ToList();

            _dots = new Dictionary<string, int>();
            var byScore = usable.OrderBy(s => s.Score).ThenBy(s => s.Hash, StringComparer.Ordinal).ToList();
            for (int rank = 0; rank < byScore.Count; rank++)
            {
                _dots[byScore[rank].Hash] = 1 + rank * 5 / byScore.Count;
            }

            _pickedOrder = new List<string>();
            _picked = new HashSet<string>();
            foreach (var h in picked ?? Array.Empty<string>())
            {
                if (!string.IsNullOrEmpty(h) && _picked.Add(h))
                {
                    _pickedOrder.Add(h);
                }
            }

            Recompute();
        }

        public IReadOnlyList<ScoredSong> Visible => _visible;

        public string Search
        {
            get => _search;
            set
            {
                _search = (value ?? "").Trim();
                Recompute();
            }
        }

        public bool PickedOnly
        {
            get => _pickedOnly;
            set
            {
                _pickedOnly = value;
                Recompute();
            }
        }

        public bool IsPicked(string hash) => hash != null && _picked.Contains(hash);

        public void Toggle(string hash)
        {
            if (string.IsNullOrEmpty(hash))
            {
                return;
            }

            if (_picked.Remove(hash))
            {
                _pickedOrder.Remove(hash);
            }
            else
            {
                _picked.Add(hash);
                _pickedOrder.Add(hash);
            }

            if (_pickedOnly)
            {
                Recompute();
            }
        }

        public int PickedEligibleCount => _pickedOrder.Count(h => _eligible.Contains(h));

        public IReadOnlyCollection<string> AllPicked => _pickedOrder;

        public int Dots(ScoredSong s) => s != null && _dots.TryGetValue(s.Hash, out int d) ? d : 1;

        /// <summary>The line under the header: the active search (and how to clear it) and the picked-only mark.</summary>
        public string SearchLine()
        {
            string line = _search.Length > 0 ? $"search: \"{_search}\"  (Yellow clears)" : "";
            if (_pickedOnly)
            {
                line += line.Length > 0 ? "  ·  picked only" : "picked only";
            }
            return line;
        }

        public string Counter() => Counter(PickedEligibleCount);

        public static string Counter(int picked)
        {
            if (picked < MinPicks)
            {
                return $"{picked} picked · need {MinPicks}";
            }

            string text = $"{picked} picked · {TierLayout.TierCount(picked)} venues";
            if (picked > FullPicks)
            {
                text += " · extras used for rerolls";
            }
            return text;
        }

        private void Recompute()
        {
            IEnumerable<ScoredSong> q = _sorted;
            if (_search.Length > 0)
            {
                q = q.Where(s => Contains(s.Title, _search) || Contains(s.Artist, _search));
            }
            if (_pickedOnly)
            {
                q = q.Where(s => _picked.Contains(s.Hash));
            }
            _visible = q.ToList();
        }

        private static bool Contains(string text, string part) =>
            text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
