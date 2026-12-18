using System.Collections.Generic;
using System.Linq;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Career.Setlist;

namespace YARG.Career.Packs
{
    /// <summary>How much of a pack the player's library covers.</summary>
    public class PackReadiness
    {
        public int Ready;
        public int Total;

        /// <summary>Songs (and the encore) of the first venue the player lacks; the career cannot start until these are installed.</summary>
        public List<PackSong> MissingFirstVenue = new List<PackSong>();

        public bool CanStart => MissingFirstVenue.Count == 0;
    }

    /// <summary>Builds a pack career's tiers and keeps its spots matched to the player's library.</summary>
    public static class PackTiers
    {
        /// <summary>
        /// One tier per venue, laid onto the stock venue slots. Songs the player lacks become missing spots
        /// (SongHash "") showing the pack's first spelling. Only the first tier is unlocked.
        /// </summary>
        public static List<CareerTier> Build(CareerPack pack, IReadOnlyList<TierDefinition> defs, SongIndex index)
        {
            var indices = TierLayout.DefinitionIndices(pack.Venues.Count);
            var result = new List<CareerTier>();
            for (int i = 0; i < pack.Venues.Count; i++)
            {
                var venue = pack.Venues[i];
                var def = defs[indices[i]];
                var tier = new CareerTier
                {
                    DefinitionIndex = indices[i],
                    Name = venue.Name,
                    Theme = venue.Mood ?? def.Theme,
                    VenueFile = def.VenueFile,
                    Unlocked = i == 0,
                };
                foreach (var song in venue.Songs)
                {
                    tier.Songs.Add(ToSpot(song, index));
                }
                if (venue.Encore != null)
                {
                    tier.Encore = ToSpot(venue.Encore, index);
                }
                result.Add(tier);
            }
            return result;
        }

        public static PackReadiness Readiness(CareerPack pack, SongIndex index)
        {
            var r = new PackReadiness();
            for (int i = 0; i < pack.Venues.Count; i++)
            {
                var venue = pack.Venues[i];
                var songs = venue.Encore != null ? venue.Songs.Append(venue.Encore) : venue.Songs;
                foreach (var song in songs)
                {
                    r.Total++;
                    if (SongMatch.Find(song.Spellings, index) != null)
                    {
                        r.Ready++;
                    }
                    else if (i == 0)
                    {
                        r.MissingFirstVenue.Add(song);
                    }
                }
            }
            return r;
        }

        public static string ReadinessText(PackReadiness r)
        {
            int missing = r.Total - r.Ready;
            return missing == 0
                ? $"All {r.Total} songs ready"
                : $"{r.Ready} of {r.Total} songs ready — {missing} will be locked until you install them";
        }

        public static string StartGateText(PackReadiness r, string venueName)
        {
            int n = r.MissingFirstVenue.Count;
            return n == 1
                ? $"Install the missing {venueName} song to start"
                : $"Install the {n} missing {venueName} songs to start";
        }

        /// <summary>
        /// Re-finds every pack spot in the player's current library. Earned state is frozen first, so a venue's open
        /// encore or completion never re-locks when a song appears. Results (pass, stars, accuracy) are always kept.
        /// Returns how many spots changed between installed and missing.
        /// </summary>
        public static int Rematch(CareerSave save, SongIndex index)
        {
            foreach (var tier in save.Tiers)
            {
                // Only unlocked venues have earned anything: a locked venue with nothing installed is
                // "complete" by default and must not be frozen that way.
                if (!tier.Unlocked)
                {
                    continue;
                }
                if (CareerProgress.IsEncoreUnlocked(tier))
                {
                    tier.EncoreKeptOpen = true;
                }
                if (CareerProgress.IsTierComplete(tier))
                {
                    tier.CompletedKept = true;
                }
            }

            int changed = 0;
            foreach (var tier in save.Tiers)
            {
                var spots = tier.Encore != null ? tier.Songs.Append(tier.Encore) : tier.Songs;
                foreach (var spot in spots)
                {
                    if (spot.Spellings == null)
                    {
                        continue;
                    }

                    bool wasInstalled = spot.IsInstalled;
                    // The chosen chart is never re-picked while it is still installed.
                    var found = SongMatch.FindHash(spot.Spellings, index, spot.SongHash)
                        ?? SongMatch.Find(spot.Spellings, index);
                    if (spot.StandIn)
                    {
                        if (found != null)
                        {
                            changed++; // the pack's own song arrived and takes the stand-in's place
                            spot.StandIn = false;
                        }
                        else if (index.Contains(spot.SongHash))
                        {
                            continue; // keep the stand-in until the real song is installed
                        }
                        else
                        {
                            spot.StandIn = false;
                        }
                    }
                    if (found != null)
                    {
                        spot.SongHash = found.Hash;
                        spot.Title = found.Title;
                        spot.Artist = found.Artist;
                        spot.Year = found.Year;
                        spot.DifficultyScore = found.Score;
                    }
                    else
                    {
                        SetMissing(spot, spot.Spellings);
                    }

                    if (spot.IsInstalled != wasInstalled)
                    {
                        changed++;
                    }
                }
            }
            return changed;
        }

        /// <summary>
        /// Fills every missing spot with an unused song from <paramref name="eligible"/>: another song by the same
        /// artist if the player has one, else the song closest in difficulty to the venue's other songs. Filled
        /// spots are marked StandIn and keep the pack's spellings. Returns how many were filled; spots left
        /// over when the library runs out stay missing.
        /// </summary>
        public static int FillGaps(List<CareerTier> tiers, IReadOnlyList<ScoredSong> eligible)
        {
            var spotsOf = tiers.Select(t => t.Encore != null ? t.Songs.Append(t.Encore).ToList() : t.Songs.ToList())
                .ToList();
            var used = new HashSet<string>(spotsOf.SelectMany(s => s).Where(s => s.IsInstalled).Select(s => s.SongHash));
            var free = eligible.Where(e => !string.IsNullOrEmpty(e.Hash) && !used.Contains(e.Hash))
                .GroupBy(e => e.Hash).Select(g => g.First())
                .OrderBy(e => e.Hash, System.StringComparer.Ordinal).ToList();
            var installedAll = spotsOf.SelectMany(s => s).Where(s => s.IsInstalled).ToList();
            double fallback = installedAll.Count > 0 ? installedAll.Average(s => s.DifficultyScore) : 0;

            int filled = 0;
            foreach (var spots in spotsOf)
            {
                var installed = spots.Where(s => s.IsInstalled).ToList();
                double target = installed.Count > 0 ? installed.Average(s => s.DifficultyScore) : fallback;
                foreach (var spot in spots.Where(s => !s.IsInstalled && s.Spellings != null))
                {
                    if (free.Count == 0)
                    {
                        return filled;
                    }
                    var artists = new HashSet<string>(spot.Spellings.Select(p => SongMatch.NormalizeArtist(p.Artist)));
                    var pick = free
                        .OrderBy(e => artists.Contains(SongMatch.NormalizeArtist(e.Artist)) ? 0 : 1)
                        .ThenBy(e => System.Math.Abs(e.Score - target))
                        .First();
                    free.Remove(pick);
                    spot.SongHash = pick.Hash;
                    spot.Title = pick.Title;
                    spot.Artist = pick.Artist;
                    spot.Year = pick.Year;
                    spot.DifficultyScore = pick.Score;
                    spot.StandIn = true;
                    filled++;
                }
            }
            return filled;
        }

        private static TierSong ToSpot(PackSong song, SongIndex index)
        {
            var spellings = new List<PackSpelling>(song.Spellings);
            var found = SongMatch.Find(spellings, index);
            if (found != null)
            {
                var spot = SetlistBuilder.ToTierSong(found);
                spot.Spellings = spellings;
                return spot;
            }

            var missing = new TierSong { Spellings = spellings };
            SetMissing(missing, spellings);
            return missing;
        }

        private static void SetMissing(TierSong spot, List<PackSpelling> spellings)
        {
            spot.SongHash = "";
            if (spellings.Count > 0)
            {
                spot.Title = spellings[0].Title;
                spot.Artist = spellings[0].Artist;
            }
        }
    }
}
