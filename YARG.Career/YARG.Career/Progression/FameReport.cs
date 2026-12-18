using System.Collections.Generic;
using System.Linq;
using YARG.Career.Model;

namespace YARG.Career.Progression
{
    /// <summary>One song on the fame page: what it earns now and how much more it could.</summary>
    public sealed class FameSongLine
    {
        public int TierIndex;
        /// <summary>Setlist slot, or -1 for the encore.</summary>
        public int Slot;
        public bool IsEncore;
        public TierSong Song = null!;
        public int Fame;
        /// <summary>Fame still to earn: 100 - Fame.</summary>
        public int Room;
        public string Venue = "";
    }

    /// <summary>One open venue on the fame page's ledger.</summary>
    public sealed class FameVenueGroup
    {
        public int TierIndex;
        public string Venue = "";
        public int Subtotal;
        public List<FameSongLine> Songs = new List<FameSongLine>();
    }

    /// <summary>
    /// The numbers behind the fame page. See docs/superpowers/specs/2026-12-15-career-fame-page-gig-report-design.md.
    /// </summary>
    public static class FameReport
    {
        /// <summary>Open venues in order; their songs in setlist order, then the encore once it is open.</summary>
        public static List<FameVenueGroup> Venues(CareerSave save)
        {
            var groups = new List<FameVenueGroup>();
            for (int t = 0; t < save.Tiers.Count; t++)
            {
                var tier = save.Tiers[t];
                if (!tier.Unlocked)
                {
                    continue;
                }
                var group = new FameVenueGroup { TierIndex = t, Venue = tier.Name };
                for (int s = 0; s < tier.Songs.Count; s++)
                {
                    group.Songs.Add(Line(t, s, false, tier.Songs[s], tier.Name));
                }
                if (tier.Encore != null && CareerProgress.IsEncoreUnlocked(tier))
                {
                    group.Songs.Add(Line(t, -1, true, tier.Encore, tier.Name));
                }
                group.Subtotal = group.Songs.Sum(l => l.Fame);
                groups.Add(group);
            }
            return groups;
        }

        /// <summary>Open songs with fame left to earn, most room first; a missing pack spot is never listed (it can't be played); ties keep venue, then setlist order (encore last).</summary>
        public static List<FameSongLine> WhereToGetMore(CareerSave save, int max = 6)
        {
            // Venues already lists in venue then setlist order; OrderByDescending is a stable sort.
            return Venues(save)
                .SelectMany(g => g.Songs)
                .Where(l => l.Room > 0 && l.Song.IsInstalled)
                .OrderByDescending(l => l.Room)
                .Take(max)
                .ToList();
        }

        /// <summary>The manager's sticky note: which song would get the waiting venue to call.</summary>
        public static string ManagerTip(CareerSave save)
        {
            int waiting = Fame.WaitingTier(save);
            var more = WhereToGetMore(save, 1);
            if (waiting >= 0 && more.Count > 0)
            {
                return $"Nail {more[0].Song.Title} and {save.Tiers[waiting].Name} will call.";
            }
            return "Keep the crowds coming.";
        }

        private static FameSongLine Line(int tier, int slot, bool encore, TierSong song, string venue)
        {
            int fame = Fame.SongFame(Fame.BestStars(song));
            return new FameSongLine
            {
                TierIndex = tier, Slot = slot, IsEncore = encore, Song = song,
                Fame = fame, Room = 100 - fame, Venue = venue,
            };
        }
    }
}
