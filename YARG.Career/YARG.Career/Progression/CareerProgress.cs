using System;
using System.Linq;
using YARG.Career.Model;

namespace YARG.Career.Progression
{
    public enum ProgressEvent
    {
        None,
        EncoreUnlocked,
        TierCompleted,
        CareerCompleted,
    }

    public static class CareerProgress
    {
        public static bool IsEncoreUnlocked(CareerTier t)
        {
            return t.EncoreKeptOpen || (t.Songs.Count > 0 && t.Songs.All(s => s.Passed));
        }

        public static bool IsTierComplete(CareerTier t)
        {
            return t.CompletedKept || (IsEncoreUnlocked(t) && t.Encore != null && t.Encore.Passed);
        }

        public static int TotalStars(CareerSave s)
        {
            int total = 0;
            foreach (var tier in s.Tiers)
            {
                foreach (var song in tier.Songs)
                {
                    total += song.BestStars;
                }
                if (tier.Encore != null)
                {
                    total += tier.Encore.BestStars;
                }
            }
            return total;
        }

        /// <summary>
        /// True when the band has tried <paramref name="song"/> at this venue and never passed it.
        /// Read from the attempt history, so saves made before this existed show their fails too.
        /// </summary>
        public static bool HasFailed(CareerSave save, int tierIndex, TierSong song)
        {
            if (save?.Story?.History == null || song == null || song.Passed)
            {
                return false;
            }
            bool isEncore = tierIndex >= 0 && tierIndex < save.Tiers.Count && save.Tiers[tierIndex].Encore == song;
            return save.Story.History.Any(h => h != null && h.TierIndex == tierIndex && h.IsEncore == isEncore
                && h.SongHash == song.SongHash);
        }

        public static ProgressEvent RecordAttempt(CareerSave save, AttemptRecord a)
        {
            if (a.TierIndex < 0 || a.TierIndex >= save.Tiers.Count)
            {
                throw new ArgumentException($"Unknown tier index {a.TierIndex}.", nameof(a));
            }

            var tier = save.Tiers[a.TierIndex];
            TierSong song;
            if (a.IsEncore)
            {
                song = tier.Encore;
                if (song == null || song.SongHash != a.SongHash)
                {
                    throw new ArgumentException($"Encore does not match song hash '{a.SongHash}'.", nameof(a));
                }
            }
            else
            {
                song = tier.Songs.FirstOrDefault(s => s.SongHash == a.SongHash);
                if (song == null)
                {
                    throw new ArgumentException($"Song hash '{a.SongHash}' not in tier {a.TierIndex}.", nameof(a));
                }
            }

            if (!tier.Unlocked)
            {
                throw new InvalidOperationException($"Tier {a.TierIndex} is locked.");
            }
            if (a.IsEncore && !IsEncoreUnlocked(tier))
            {
                throw new InvalidOperationException($"Encore of tier {a.TierIndex} is locked.");
            }

            save.Story.History.Add(a);

            if (!a.Passed)
            {
                return ProgressEvent.None;
            }

            bool wasPassed = song.Passed;
            bool encoreWasUnlocked = IsEncoreUnlocked(tier);

            song.Passed = true;
            song.BestStars = Math.Max(song.BestStars, a.Stars);
            song.BestAccuracy = Math.Max(song.BestAccuracy, a.Accuracy);

            if (a.IsEncore)
            {
                if (wasPassed)
                {
                    return ProgressEvent.None;
                }
                int next = a.TierIndex + 1;
                if (next >= save.Tiers.Count)
                {
                    return ProgressEvent.CareerCompleted;
                }
                save.Tiers[next].Unlocked = true;
                return ProgressEvent.TierCompleted;
            }

            return !encoreWasUnlocked && IsEncoreUnlocked(tier)
                ? ProgressEvent.EncoreUnlocked
                : ProgressEvent.None;
        }
    }
}
