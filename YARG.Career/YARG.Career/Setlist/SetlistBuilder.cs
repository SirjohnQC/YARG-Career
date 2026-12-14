using System;
using System.Collections.Generic;
using System.Linq;
using YARG.Career.Model;

namespace YARG.Career.Setlist
{
    public static class SetlistBuilder
    {
        public static List<CareerTier> Build(IReadOnlyList<ScoredSong> eligible, IReadOnlyList<TierDefinition> defs, int seed)
        {
            var sorted = Prepare(eligible);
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

            var sorted = Prepare(eligible);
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

                    var candidates = bucket.Where(c => !used.Contains(c.Hash) && libraryHashes.Contains(c.Hash)).ToList();
                    if (candidates.Count == 0)
                    {
                        continue;
                    }

                    var pick = candidates[rng.Next(candidates.Count)];
                    used.Add(pick.Hash);
                    slot.SongHash = pick.Hash;
                    slot.Title = pick.Title;
                    slot.Artist = pick.Artist;
                    slot.Year = pick.Year;
                    slot.DifficultyScore = pick.Score;
                    slot.BestStars = 0;
                    slot.BestAccuracy = 0;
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

        private static TierSong ToTierSong(ScoredSong s) => new TierSong
        {
            SongHash = s.Hash,
            Title = s.Title,
            Artist = s.Artist,
            Year = s.Year,
            DifficultyScore = s.Score,
        };
    }
}
