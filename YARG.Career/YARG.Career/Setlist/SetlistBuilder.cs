using System;
using System.Collections.Generic;
using System.Linq;
using YARG.Career.Model;
using YARG.Career.Progression;

namespace YARG.Career.Setlist
{
    public static class SetlistBuilder
    {
        public static List<CareerTier> Build(IReadOnlyList<ScoredSong> eligible, IReadOnlyList<TierDefinition> defs, int seed)
        {
            var sorted = Loosen(Prepare(eligible), seed);
            int tierCount = TierLayout.TierCount(sorted.Count);
            var result = new List<CareerTier>();
            if (tierCount == 0)
            {
                return result;
            }

            var indices = TierLayout.DefinitionIndices(tierCount);
            if (defs == null || defs.Count <= indices[indices.Length - 1])
            {
                throw new ArgumentException("Not enough tier definitions for the tier layout.", nameof(defs));
            }

            var rng = new Random(seed);
            for (int i = 0; i < tierCount; i++)
            {
                var picked = PickFive(Bucket(sorted, i, tierCount), rng);
                var def = defs[indices[i]];
                var tier = new CareerTier
                {
                    DefinitionIndex = indices[i],
                    Name = def.Name,
                    Theme = def.Theme,
                    VenueFile = def.VenueFile,
                    Unlocked = i == 0,
                };
                for (int s = 0; s < picked.Count - 1; s++)
                {
                    tier.Songs.Add(ToTierSong(picked[s]));
                }
                tier.Encore = ToTierSong(picked[picked.Count - 1]);
                result.Add(tier);
            }
            return result;
        }

        /// <summary>
        /// Replaces missing, not-passed songs (including the encore) with unused songs from the same difficulty bucket.
        /// Passed songs are never replaced. If a bucket has no unused song, the missing song is left in place and not counted.
        /// Songs stay sorted ascending by score; a replacement that outranks the encore stays in Songs (the encore is not reshuffled).
        /// </summary>
        public static int ReplaceMissing(CareerSave save, ISet<string> libraryHashes, IReadOnlyList<ScoredSong> eligible)
        {
            int tierCount = save.Tiers.Count;
            if (tierCount == 0)
            {
                return 0;
            }

            var sorted = Loosen(Prepare(eligible), save.Seed);
            var used = UsedHashes(save);

            int replaced = 0;
            for (int i = 0; i < tierCount; i++)
            {
                var tier = save.Tiers[i];
                var rng = new Random(save.Seed ^ i);
                var bucket = Bucket(sorted, i, tierCount);

                var slots = new List<TierSong>(tier.Songs);
                if (tier.Encore != null)
                {
                    slots.Add(tier.Encore);
                }

                bool changed = false;
                foreach (var slot in slots)
                {
                    if (slot.Passed || libraryHashes.Contains(slot.SongHash))
                    {
                        continue;
                    }

                    var pick = PickCandidate(bucket, used, libraryHashes, rng);
                    if (pick == null)
                    {
                        continue;
                    }

                    Overwrite(slot, pick);
                    used.Add(pick.Hash);
                    replaced++;
                    changed = true;
                }

                if (changed)
                {
                    tier.Songs = tier.Songs.OrderBy(s => s.DifficultyScore).ToList();
                }
            }
            return replaced;
        }

        /// <summary>
        /// True when this setlist spot may be rerolled at all: Medium and up as often as the band can pay fame
        /// (see <see cref="Fame.CanAffordReroll"/>), Easy once per spot. Pack careers never reroll.
        /// </summary>
        public static bool CanReroll(CareerSave save, int tierIndex, TierSong slot)
        {
            if (slot == null || save.IsPack || tierIndex < 0 || tierIndex >= save.Tiers.Count)
            {
                return false;
            }
            return Fame.Applies(save) || !slot.Rerolled;
        }

        /// <summary>
        /// Swaps <paramref name="slot"/> for an unused song from the same difficulty bucket, once per spot.
        /// The old song's results (and fame) are gone; the venue's encore and completion are kept, so nothing re-locks.
        /// Returns false and changes nothing when the spot was already rerolled or no song is free.
        /// </summary>
        public static bool Reroll(CareerSave save, int tierIndex, TierSong slot, ISet<string> libraryHashes,
            IReadOnlyList<ScoredSong> eligible, Random rng)
        {
            if (!CanReroll(save, tierIndex, slot) || !Fame.CanAffordReroll(save, slot))
            {
                return false;
            }
            int cost = Fame.RerollCost(save, slot);

            var pick = PickCandidate(TierPool(eligible, save.Seed, tierIndex, save.Tiers.Count), UsedHashes(save), libraryHashes, rng);
            if (pick == null)
            {
                return false;
            }

            var tier = save.Tiers[tierIndex];
            if (CareerProgress.IsEncoreUnlocked(tier))
            {
                tier.EncoreKeptOpen = true;
            }
            if (CareerProgress.IsTierComplete(tier))
            {
                tier.CompletedKept = true;
            }

            Overwrite(slot, pick);
            slot.Passed = false;
            slot.Rerolls = Math.Max(slot.Rerolls, slot.Rerolled ? 1 : 0) + 1;
            slot.Rerolled = true; // the new song keeps the old one's spot in the list
            save.FameSpent += cost;
            return true;
        }

        /// <summary>The songs venue <paramref name="tierIndex"/> draws from: its slice of the loosened difficulty order.</summary>
        public static List<ScoredSong> TierPool(IReadOnlyList<ScoredSong> eligible, int seed, int tierIndex, int tierCount)
        {
            return Bucket(Loosen(Prepare(eligible), seed), tierIndex, tierCount);
        }

        /// <summary>
        /// Shuffles the difficulty order a little, so the venues' slices overlap: each song moves by less than half a
        /// venue's slice. Venues still get harder on average, and a song never lands two venues away from its own.
        /// The shift per song comes from the seed and the song's hash, so it is the same every time for a career.
        /// </summary>
        private static List<ScoredSong> Loosen(List<ScoredSong> sorted, int seed)
        {
            int tierCount = TierLayout.TierCount(sorted.Count);
            if (tierCount == 0)
            {
                return sorted;
            }
            double slice = (double) sorted.Count / tierCount;
            return sorted
                .Select((s, rank) => (Song: s, Key: rank + (Jitter(seed, s.Hash) - 0.5) * slice * 0.98))
                .OrderBy(x => x.Key)
                .ThenBy(x => x.Song.Hash, StringComparer.Ordinal)
                .Select(x => x.Song)
                .ToList();
        }

        /// <summary>A stable number in [0, 1) from the seed and a song hash (FNV-1a; string.GetHashCode is not stable).</summary>
        private static double Jitter(int seed, string hash)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint) seed;
                h *= 16777619u;
                foreach (char c in hash)
                {
                    h = (h ^ c) * 16777619u;
                }
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return h / 4294967296.0;
            }
        }

        private static HashSet<string> UsedHashes(CareerSave save)
        {
            var used = new HashSet<string>();
            foreach (var t in save.Tiers)
            {
                foreach (var s in t.Songs)
                {
                    used.Add(s.SongHash);
                }
                if (t.Encore != null)
                {
                    used.Add(t.Encore.SongHash);
                }
            }
            return used;
        }

        private static ScoredSong? PickCandidate(List<ScoredSong> bucket, HashSet<string> used, ISet<string> libraryHashes, Random rng)
        {
            var candidates = bucket.Where(c => !used.Contains(c.Hash) && libraryHashes.Contains(c.Hash)).ToList();
            return candidates.Count == 0 ? null : candidates[rng.Next(candidates.Count)];
        }

        /// <summary>Puts <paramref name="pick"/> in the spot and clears the old song's results.</summary>
        private static void Overwrite(TierSong slot, ScoredSong pick)
        {
            slot.SongHash = pick.Hash;
            slot.Title = pick.Title;
            slot.Artist = pick.Artist;
            slot.Year = pick.Year;
            slot.DifficultyScore = pick.Score;
            slot.BestStars = 0;
            slot.BestExactStars = 0;
            slot.BestAccuracy = 0;
        }

        private static List<ScoredSong> Prepare(IReadOnlyList<ScoredSong> eligible)
        {
            var seen = new HashSet<string>();
            var list = new List<ScoredSong>();
            foreach (var s in eligible)
            {
                if (s == null || string.IsNullOrEmpty(s.Hash) || s.LengthSeconds > TierLayout.MaxLengthSeconds)
                {
                    continue;
                }
                if (seen.Add(s.Hash))
                {
                    list.Add(s);
                }
            }
            return list.OrderBy(s => s.Score).ThenBy(s => s.Hash, StringComparer.Ordinal).ToList();
        }

        private static List<ScoredSong> Bucket(List<ScoredSong> sorted, int i, int tierCount)
        {
            long n = sorted.Count;
            int start = (int) (i * n / tierCount);
            int end = (int) ((i + 1) * n / tierCount);
            return sorted.GetRange(start, end - start);
        }

        private static List<ScoredSong> PickFive(List<ScoredSong> bucket, Random rng)
        {
            var pool = new List<ScoredSong>(bucket);
            var picked = new List<ScoredSong>();
            for (int k = 0; k < TierLayout.SongsPerTier && pool.Count > 0; k++)
            {
                int j = rng.Next(pool.Count);
                picked.Add(pool[j]);
                pool.RemoveAt(j);
            }
            return picked.OrderBy(s => s.Score).ThenBy(s => s.Hash, StringComparer.Ordinal).ToList();
        }

        internal static TierSong ToTierSong(ScoredSong s) => new TierSong
        {
            SongHash = s.Hash,
            Title = s.Title,
            Artist = s.Artist,
            Year = s.Year,
            DifficultyScore = s.Score,
        };
    }
}
