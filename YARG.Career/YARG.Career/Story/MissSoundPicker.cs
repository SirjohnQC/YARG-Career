using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace YARG.Career.Story
{
    /// <summary>Which miss sound family plays: a sour guitar clank (guitar, bass, keys) or a dead stick clack (drums).</summary>
    public enum MissKind
    {
        Guitar,
        Drums,
    }

    /// <summary>
    /// Picks the career miss sound take (miss_guitar_N / miss_drums_N) and keeps misses from machine-gunning:
    /// at most one sound every <see cref="MinGapSeconds"/>, across both kinds. Never repeats a kind's last take
    /// when it has another one.
    /// </summary>
    public sealed class MissSoundPicker
    {
        public const double MinGapSeconds = 0.1;

        private static readonly Regex TakeName = new Regex(@"^miss_(guitar|drums)_[0-9]+$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private readonly Random _rng;
        private readonly Dictionary<MissKind, string> _lastTake = new Dictionary<MissKind, string>();
        private double _lastTime = double.NegativeInfinity;

        public MissSoundPicker(Random rng)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        public static bool IsMissTake(string nameWithoutExtension, MissKind kind)
        {
            if (nameWithoutExtension == null)
            {
                return false;
            }
            var m = TakeName.Match(nameWithoutExtension);
            return m.Success && string.Equals(m.Groups[1].Value, kind == MissKind.Drums ? "drums" : "guitar",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool HasTakes(MissKind kind, IReadOnlyList<string> names)
        {
            return names != null && names.Any(n => IsMissTake(n, kind));
        }

        public string? Pick(MissKind kind, IReadOnlyList<string> names, double nowSeconds)
        {
            if (names == null || nowSeconds - _lastTime < MinGapSeconds - 1e-9)
            {
                return null;
            }
            var takes = names.Where(n => IsMissTake(n, kind)).ToList();
            if (takes.Count == 0)
            {
                return null;
            }
            if (takes.Count > 1 && _lastTake.TryGetValue(kind, out var last))
            {
                takes.RemoveAll(t => string.Equals(t, last, StringComparison.OrdinalIgnoreCase));
            }

            string pick = takes[_rng.Next(takes.Count)];
            _lastTake[kind] = pick;
            _lastTime = nowSeconds;
            return pick;
        }
    }
}
