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

    public enum FameEvent
    {
        None,
        /// <summary>The encore was passed, but the band lacks the fame for the next venue.</summary>
        Wall,
        /// <summary>The band's fame just reached the waiting venue, which is now open.</summary>
        Reached,
    }

    public readonly struct AttemptOutcome
    {
        public readonly ProgressEvent Progress;
        public readonly FameEvent Fame;
        /// <summary>The venue a <see cref="FameEvent.Reached"/> opened; -1 otherwise.</summary>
        public readonly int ReachedTier;

        public AttemptOutcome(ProgressEvent progress, FameEvent fame = FameEvent.None, int reachedTier = -1)
        {
            Progress = progress;
            Fame = fame;
            ReachedTier = reachedTier;
        }
    }

    public static class CareerProgress
    {
        public static bool IsEncoreUnlocked(CareerTier t)
        {
            // A pack spot the player lacks (not installed) never blocks the encore.
            return t.EncoreKeptOpen || (t.Songs.Count > 0 && t.Songs.Where(s => s.IsInstalled).All(s => s.Passed));
        }

        public static bool IsTierComplete(CareerTier t)
        {
            // A missing pack encore counts as done once the encore would be open.
            return t.CompletedKept || (IsEncoreUnlocked(t) && t.Encore != null && (t.Encore.Passed || !t.Encore.IsInstalled));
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
            return Record(save, a).Progress;
        }

        public static AttemptOutcome Record(CareerSave save, AttemptRecord a)
        {
            if (string.IsNullOrEmpty(a.SongHash))
            {
                throw new ArgumentException("An attempt needs a song hash; missing pack spots cannot be played.", nameof(a));
            }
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
                // A venue that lists one chart twice: fill the first spot not yet passed.
                song = tier.Songs.FirstOrDefault(s => s.SongHash == a.SongHash && !s.Passed)
                    ?? tier.Songs.FirstOrDefault(s => s.SongHash == a.SongHash);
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
                return new AttemptOutcome(ProgressEvent.None);
            }

            bool wasPassed = song.Passed;
            bool tierWasComplete = IsTierComplete(tier); // a rerolled encore of a complete venue is not a first pass
            bool encoreWasUnlocked = IsEncoreUnlocked(tier);
            bool careerWasComplete = LastTierComplete(save);

            song.Passed = true;
            song.BestStars = Math.Max(song.BestStars, a.Stars);
            song.BestExactStars = Math.Max(song.BestExactStars, a.ExactStars);
            song.BestAccuracy = Math.Max(song.BestAccuracy, a.Accuracy);

            // First completion: the encore's first pass, or the last installed song of a venue whose encore is missing.
            if (!tierWasComplete && IsTierComplete(tier))
            {
                if (!tier.Encore.IsInstalled)
                {
                    tier.CompletedKept = true;
                }
                int next = a.TierIndex + 1;
                if (next >= save.Tiers.Count)
                {
                    return new AttemptOutcome(ProgressEvent.CareerCompleted);
                }
                if (Fame.Applies(save) && Fame.BandFame(save) < Fame.Required(save, next))
                {
                    return new AttemptOutcome(ProgressEvent.TierCompleted, FameEvent.Wall);
                }
                save.Tiers[next].Unlocked = true;
                if (save.IsPack)
                {
                    Settle(save);
                    if (!careerWasComplete && LastTierComplete(save))
                    {
                        return new AttemptOutcome(ProgressEvent.CareerCompleted); // the rest had nothing installed
                    }
                }
                return new AttemptOutcome(ProgressEvent.TierCompleted);
            }

            var progress = !a.IsEncore && !encoreWasUnlocked && IsEncoreUnlocked(tier)
                ? ProgressEvent.EncoreUnlocked
                : ProgressEvent.None;

            if (Fame.Applies(save))
            {
                int waiting = Fame.WaitingTier(save);
                if (waiting >= 0 && Fame.BandFame(save) >= Fame.Required(save, waiting))
                {
                    save.Tiers[waiting].Unlocked = true;
                    if (save.IsPack)
                    {
                        Settle(save);
                        if (!careerWasComplete && LastTierComplete(save))
                        {
                            progress = ProgressEvent.CareerCompleted; // the venues fame opened had nothing installed
                        }
                    }
                    return new AttemptOutcome(progress, FameEvent.Reached, waiting);
                }
            }
            return new AttemptOutcome(progress);
        }

        /// <summary>True when the last venue is open and complete: the career is over.</summary>
        private static bool LastTierComplete(CareerSave save)
        {
            if (save.Tiers.Count == 0)
            {
                return false;
            }
            var last = save.Tiers[save.Tiers.Count - 1];
            return last.Unlocked && IsTierComplete(last);
        }

        /// <summary>
        /// Pack careers: opens each locked venue that follows an open, complete one (a venue with nothing
        /// installed is complete at once), while fame allows. One pass in order, so it cascades. Silent; returns the count opened.
        /// </summary>
        public static int Settle(CareerSave save)
        {
            int opened = 0;
            for (int i = 0; i + 1 < save.Tiers.Count; i++)
            {
                var tier = save.Tiers[i];
                var next = save.Tiers[i + 1];
                if (!tier.Unlocked || next.Unlocked || !IsTierComplete(tier))
                {
                    continue;
                }
                if (Fame.Applies(save) && Fame.BandFame(save) < Fame.Required(save, i + 1))
                {
                    continue;
                }
                next.Unlocked = true;
                opened++;
            }
            return opened;
        }
    }
}
