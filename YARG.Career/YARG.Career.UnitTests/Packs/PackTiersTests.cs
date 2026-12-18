using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Packs;
using YARG.Career.Progression;
using YARG.Career.Setlist;

namespace YARG.Career.UnitTests.Packs
{
    public class PackTiersTests
    {
        internal static List<TierDefinition> Defs()
        {
            var d = new List<TierDefinition>();
            for (int i = 0; i < 8; i++)
            {
                d.Add(new TierDefinition { Name = "N" + i, Theme = "T" + i, VenueFile = "V" + i });
            }
            return d;
        }

        internal static PackSong PSong(string artist, string title) => new PackSong
        {
            Spellings = new List<PackSpelling> { new PackSpelling { Artist = artist, Title = title } },
        };

        /// <summary>3 venues of 4 songs + encore; songs are "Artist v{v}" / "Song {v}.{s}", encore "Encore {v}".</summary>
        internal static CareerPack MakePack(int venues = 3)
        {
            var pack = new CareerPack { Name = "Test Pack", By = "me", FileName = "test.txt" };
            for (int v = 0; v < venues; v++)
            {
                var venue = new PackVenue { Name = $"Venue {v}", Mood = v == 1 ? null : $"mood {v}" };
                for (int s = 0; s < 4; s++)
                {
                    venue.Songs.Add(PSong($"Artist v{v}", $"Song {v}.{s}"));
                }
                venue.Encore = PSong($"Artist v{v}", $"Encore {v}");
                pack.Venues.Add(venue);
            }
            return pack;
        }

        internal static ScoredSong Chart(string hash, string artist, string title) => new ScoredSong
        {
            Hash = hash, Artist = artist, Title = title, Year = "2004", LengthSeconds = 200, Score = 1.5,
        };

        /// <summary>Every song of the pack except the ones named in <paramref name="missing"/> ("v.s" or "v.e").</summary>
        internal static SongIndex IndexWithout(CareerPack pack, params string[] missing)
        {
            var list = new List<ScoredSong>();
            for (int v = 0; v < pack.Venues.Count; v++)
            {
                for (int s = 0; s < pack.Venues[v].Songs.Count; s++)
                {
                    if (!missing.Contains($"{v}.{s}"))
                    {
                        list.Add(Chart($"h{v}{s}", $"Artist v{v}", $"Song {v}.{s}"));
                    }
                }
                if (!missing.Contains($"{v}.e"))
                {
                    list.Add(Chart($"h{v}e", $"Artist v{v}", $"Encore {v}"));
                }
            }
            return new SongIndex(list);
        }

        private static List<ScoredSong> Library(CareerPack pack, string[] missing, params ScoredSong[] extra)
        {
            var list = new List<ScoredSong>();
            for (int v = 0; v < pack.Venues.Count; v++)
            {
                for (int s = 0; s < 4; s++)
                {
                    if (!missing.Contains($"{v}.{s}"))
                    {
                        list.Add(Chart($"h{v}{s}", $"Artist v{v}", $"Song {v}.{s}"));
                    }
                }
                if (!missing.Contains($"{v}.e"))
                {
                    list.Add(Chart($"h{v}e", $"Artist v{v}", $"Encore {v}"));
                }
            }
            list.AddRange(extra);
            return list;
        }

        [Test]
        public void FillGaps_FillsEveryMissingSpotWithUnusedSongs()
        {
            var pack = MakePack();
            var lib = Library(pack, new[] { "0.1", "2.e" }, Chart("x1", "Zed", "One"), Chart("x2", "Zed", "Two"));
            var tiers = PackTiers.Build(pack, Defs(), new SongIndex(lib));

            int filled = PackTiers.FillGaps(tiers, lib);

            Assert.That(filled, Is.EqualTo(2));
            var a = tiers[0].Songs[1];
            var b = tiers[2].Encore;
            Assert.That(new[] { a.SongHash, b.SongHash }, Is.EquivalentTo(new[] { "x1", "x2" }));
            Assert.That(a.StandIn && b.StandIn, Is.True);
            Assert.That(a.Spellings[0].Title, Is.EqualTo("Song 0.1"), "keeps the pack song to swap back in");
            Assert.That(tiers[0].Songs[0].StandIn, Is.False);
        }

        [Test]
        public void FillGaps_PrefersAnotherSongByTheSameArtist()
        {
            var pack = MakePack();
            var lib = Library(pack, new[] { "1.2" }, Chart("z", "Zed", "Z"), Chart("same", "artist V1", "Other Tune"));
            var tiers = PackTiers.Build(pack, Defs(), new SongIndex(lib));

            PackTiers.FillGaps(tiers, lib);

            Assert.That(tiers[1].Songs[2].SongHash, Is.EqualTo("same"));
        }

        [Test]
        public void FillGaps_PicksTheClosestDifficulty()
        {
            var pack = MakePack();
            var easy = Chart("easy", "Zed", "Easy"); easy.Score = 0.2;
            var close = Chart("close", "Zed", "Close"); close.Score = 1.6;
            var lib = Library(pack, new[] { "0.0" }, easy, close);
            var tiers = PackTiers.Build(pack, Defs(), new SongIndex(lib));

            PackTiers.FillGaps(tiers, lib);

            Assert.That(tiers[0].Songs[0].SongHash, Is.EqualTo("close"));
        }

        [Test]
        public void FillGaps_NotEnoughSongs_LeavesTheRestMissing()
        {
            var pack = MakePack();
            var lib = Library(pack, new[] { "0.1", "0.2" }, Chart("x1", "Zed", "One"));
            var tiers = PackTiers.Build(pack, Defs(), new SongIndex(lib));

            Assert.That(PackTiers.FillGaps(tiers, lib), Is.EqualTo(1));
            Assert.That(tiers[0].Songs.Count(t => !t.IsInstalled), Is.EqualTo(1));
        }

        [Test]
        public void Rematch_StandInSwapsToTheRealSongOnceInstalled()
        {
            var pack = MakePack();
            var lib = Library(pack, new[] { "0.1" }, Chart("x1", "Zed", "One"));
            var tiers = PackTiers.Build(pack, Defs(), new SongIndex(lib));
            PackTiers.FillGaps(tiers, lib);
            var save = new CareerSave { Tiers = tiers, PackName = "Test Pack" };
            tiers[0].Songs[1].Passed = true;

            lib.Add(Chart("h01", "Artist v0", "Song 0.1"));
            int changed = PackTiers.Rematch(save, new SongIndex(lib));

            var spot = tiers[0].Songs[1];
            Assert.That(changed, Is.EqualTo(1));
            Assert.That(spot.SongHash, Is.EqualTo("h01"));
            Assert.That(spot.Title, Is.EqualTo("Song 0.1"));
            Assert.That(spot.StandIn, Is.False);
            Assert.That(spot.Passed, Is.True, "results are kept");
        }

        [Test]
        public void Rematch_StandInStaysWhileTheRealSongIsMissing()
        {
            var pack = MakePack();
            var lib = Library(pack, new[] { "0.1" }, Chart("x1", "Zed", "One"));
            var tiers = PackTiers.Build(pack, Defs(), new SongIndex(lib));
            PackTiers.FillGaps(tiers, lib);
            var save = new CareerSave { Tiers = tiers, PackName = "Test Pack" };

            Assert.That(PackTiers.Rematch(save, new SongIndex(lib)), Is.EqualTo(0));
            Assert.That(tiers[0].Songs[1].SongHash, Is.EqualTo("x1"));
            Assert.That(tiers[0].Songs[1].StandIn, Is.True);
        }

        [Test]
        public void Rematch_StandInRemovedToo_BecomesMissing()
        {
            var pack = MakePack();
            var lib = Library(pack, new[] { "0.1" }, Chart("x1", "Zed", "One"));
            var tiers = PackTiers.Build(pack, Defs(), new SongIndex(lib));
            PackTiers.FillGaps(tiers, lib);
            var save = new CareerSave { Tiers = tiers, PackName = "Test Pack" };

            lib.RemoveAll(x => x.Hash == "x1");
            Assert.That(PackTiers.Rematch(save, new SongIndex(lib)), Is.EqualTo(1));
            Assert.That(tiers[0].Songs[1].IsInstalled, Is.False);
            Assert.That(tiers[0].Songs[1].Title, Is.EqualTo("Song 0.1"));
            Assert.That(tiers[0].Songs[1].StandIn, Is.False);
        }

        [Test]
        public void Build_MapsVenuesOntoStockSlots()
        {
            var pack = MakePack();
            var tiers = PackTiers.Build(pack, Defs(), IndexWithout(pack));
            var indices = TierLayout.DefinitionIndices(3);
            Assert.That(tiers.Select(t => t.DefinitionIndex), Is.EqualTo(indices));
            Assert.That(tiers.Select(t => t.VenueFile), Is.EqualTo(indices.Select(i => "V" + i)));
            Assert.That(tiers.Select(t => t.Name), Is.EqualTo(new[] { "Venue 0", "Venue 1", "Venue 2" }));
            Assert.That(tiers[0].Theme, Is.EqualTo("mood 0"));
            Assert.That(tiers[1].Theme, Is.EqualTo("T" + indices[1]));
            Assert.That(tiers[2].Theme, Is.EqualTo("mood 2"));
            Assert.That(tiers[0].Songs.Select(s => s.SongHash), Is.EqualTo(new[] { "h00", "h01", "h02", "h03" }));
            Assert.That(tiers[0].Encore.SongHash, Is.EqualTo("h0e"));
            Assert.That(tiers[0].Songs[0].Year, Is.EqualTo("2004"));
            Assert.That(tiers[0].Songs[0].DifficultyScore, Is.EqualTo(1.5));
            Assert.That(tiers[0].Songs[0].Spellings[0].Title, Is.EqualTo("Song 0.0"));
        }

        [Test]
        public void Build_MissingSpotHasEmptyHashAndPackSpelling()
        {
            var pack = MakePack();
            var tiers = PackTiers.Build(pack, Defs(), IndexWithout(pack, "1.2", "2.e"));
            var spot = tiers[1].Songs[2];
            Assert.That(spot.SongHash, Is.EqualTo(""));
            Assert.That(spot.IsInstalled, Is.False);
            Assert.That(spot.Title, Is.EqualTo("Song 1.2"));
            Assert.That(spot.Artist, Is.EqualTo("Artist v1"));
            Assert.That(spot.Spellings, Is.Not.Null);
            Assert.That(tiers[2].Encore.SongHash, Is.EqualTo(""));
            Assert.That(tiers[2].Encore.Title, Is.EqualTo("Encore 2"));
            Assert.That(tiers[1].Songs[1].IsInstalled, Is.True);
        }

        [Test]
        public void Build_OnlyFirstTierUnlocked()
        {
            var pack = MakePack();
            var tiers = PackTiers.Build(pack, Defs(), IndexWithout(pack));
            Assert.That(tiers.Select(t => t.Unlocked), Is.EqualTo(new[] { true, false, false }));
        }

        [Test]
        public void Readiness_CountsReadyAndFirstVenueMissing()
        {
            var pack = MakePack();
            var r = PackTiers.Readiness(pack, IndexWithout(pack, "0.1", "0.e", "2.3"));
            Assert.That(r.Ready, Is.EqualTo(12));
            Assert.That(r.Total, Is.EqualTo(15));
            Assert.That(r.MissingFirstVenue.Count, Is.EqualTo(2));
            Assert.That(r.CanStart, Is.False);
            Assert.That(PackTiers.Readiness(pack, IndexWithout(pack, "2.3")).CanStart, Is.True);
        }

        [Test]
        public void ReadinessText_Wording()
        {
            Assert.That(PackTiers.ReadinessText(new PackReadiness { Ready = 31, Total = 40 }),
                Is.EqualTo("31 of 40 songs ready — 9 will be locked until you install them"));
            Assert.That(PackTiers.ReadinessText(new PackReadiness { Ready = 40, Total = 40 }),
                Is.EqualTo("All 40 songs ready"));
        }

        [Test]
        public void StartGateText_Wording()
        {
            var two = new PackReadiness { MissingFirstVenue = new List<PackSong> { new PackSong(), new PackSong() } };
            var one = new PackReadiness { MissingFirstVenue = new List<PackSong> { new PackSong() } };
            Assert.That(PackTiers.StartGateText(two, "The Suburban Garage"),
                Is.EqualTo("Install the 2 missing The Suburban Garage songs to start"));
            Assert.That(PackTiers.StartGateText(one, "The Suburban Garage"),
                Is.EqualTo("Install the missing The Suburban Garage song to start"));
        }

        private static CareerSave PackSave(CareerPack pack, SongIndex index)
        {
            return new CareerSave
            {
                PackName = pack.Name, PackFile = pack.FileName, Tiers = PackTiers.Build(pack, Defs(), index),
            };
        }

        [Test]
        public void Rematch_KeepsTheChosenChart()
        {
            var pack = MakePack();
            var songs = new List<ScoredSong> { Chart("b", "Artist v0", "Song 0.0") };
            var save = PackSave(pack, new SongIndex(songs));
            var spot = save.Tiers[0].Songs[0];
            Assume.That(spot.SongHash, Is.EqualTo("b"));

            // A second chart of the same song with a lower hash does not take the spot.
            songs.Add(Chart("a", "Artist v0", "Song 0.0"));
            Assert.That(PackTiers.Rematch(save, new SongIndex(songs)), Is.EqualTo(0));
            Assert.That(spot.SongHash, Is.EqualTo("b"));

            // The chosen chart is gone: re-pick.
            songs.RemoveAll(c => c.Hash == "b");
            Assert.That(PackTiers.Rematch(save, new SongIndex(songs)), Is.EqualTo(0));
            Assert.That(spot.SongHash, Is.EqualTo("a"));
        }

        [Test]
        public void Rematch_InstallsNewlyAddedSong()
        {
            var pack = MakePack();
            var save = PackSave(pack, IndexWithout(pack, "1.2"));
            Assert.That(PackTiers.Rematch(save, IndexWithout(pack)), Is.EqualTo(1));
            var spot = save.Tiers[1].Songs[2];
            Assert.That(spot.SongHash, Is.EqualTo("h12"));
            Assert.That(spot.Year, Is.EqualTo("2004"));
            Assert.That(spot.DifficultyScore, Is.EqualTo(1.5));
        }

        [Test]
        public void Rematch_RemovedChartKeepsPassAndStars()
        {
            var pack = MakePack();
            var save = PackSave(pack, IndexWithout(pack));
            var spot = save.Tiers[0].Songs[1];
            spot.Passed = true;
            spot.BestStars = 4;
            spot.BestExactStars = 4.2f;
            spot.BestAccuracy = 0.9f;
            spot.Title = "Changed";

            Assert.That(PackTiers.Rematch(save, IndexWithout(pack, "0.1")), Is.EqualTo(1));
            Assert.That(spot.SongHash, Is.EqualTo(""));
            Assert.That(spot.Title, Is.EqualTo("Song 0.1"));
            Assert.That(spot.Passed, Is.True);
            Assert.That(spot.BestStars, Is.EqualTo(4));
            Assert.That(spot.BestExactStars, Is.EqualTo(4.2f));
            Assert.That(spot.BestAccuracy, Is.EqualTo(0.9f));
        }

        [Test]
        public void Rematch_KeepsEncoreOpenAndVenueComplete()
        {
            var pack = MakePack();
            var save = PackSave(pack, IndexWithout(pack, "0.3", "1.3"));
            save.Tiers[1].Unlocked = true;
            foreach (var t in save.Tiers.Take(2))
            {
                foreach (var s in t.Songs.Where(s => s.IsInstalled))
                {
                    s.Passed = true;
                }
            }
            save.Tiers[1].Encore.Passed = true;
            Assert.That(CareerProgress.IsEncoreUnlocked(save.Tiers[0]), Is.True);
            Assert.That(CareerProgress.IsTierComplete(save.Tiers[1]), Is.True);

            Assert.That(PackTiers.Rematch(save, IndexWithout(pack)), Is.EqualTo(2));
            Assert.That(save.Tiers[0].Songs[3].IsInstalled, Is.True);
            Assert.That(CareerProgress.IsEncoreUnlocked(save.Tiers[0]), Is.True);
            Assert.That(CareerProgress.IsTierComplete(save.Tiers[1]), Is.True);
        }

        [Test]
        public void Rematch_DoesNotFreezeLockedVenue()
        {
            // Venue 2 is locked and entirely missing: it is "complete" only because nothing is installed.
            var pack = MakePack();
            var save = PackSave(pack, IndexWithout(pack, "2.0", "2.1", "2.2", "2.3", "2.e"));
            Assert.That(CareerProgress.IsTierComplete(save.Tiers[2]), Is.True);

            PackTiers.Rematch(save, IndexWithout(pack));
            Assert.That(CareerProgress.IsEncoreUnlocked(save.Tiers[2]), Is.False);
            Assert.That(CareerProgress.IsTierComplete(save.Tiers[2]), Is.False);
        }
    }
}
