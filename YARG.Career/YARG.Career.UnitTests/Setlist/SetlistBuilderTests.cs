using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Career.Setlist;

namespace YARG.Career.UnitTests.Setlist
{
    public class SetlistBuilderTests
    {
        private static List<ScoredSong> Songs(int n, double length = 200)
        {
            var list = new List<ScoredSong>();
            for (int i = 0; i < n; i++)
            {
                list.Add(new ScoredSong
                {
                    Hash = "h" + i.ToString("D3"), Title = "T" + i, Artist = "A", Year = "2000",
                    LengthSeconds = length, Score = i * 1.5,
                });
            }
            return list;
        }

        private static List<TierDefinition> Defs()
        {
            var d = new List<TierDefinition>();
            for (int i = 0; i < 8; i++)
            {
                d.Add(new TierDefinition { Name = "N" + i, Theme = "T" + i, VenueFile = "V" + i });
            }
            return d;
        }

        private static IEnumerable<TierSong> All(IEnumerable<CareerTier> tiers) =>
            tiers.SelectMany(t => t.Songs.Concat(new[] { t.Encore }));

        [Test]
        public void Build_NoDuplicateSongsAcrossCareer()
        {
            var tiers = SetlistBuilder.Build(Songs(60), Defs(), 1);
            var hashes = All(tiers).Select(s => s.SongHash).ToList();
            Assert.That(hashes.Count, Is.EqualTo(40));
            Assert.That(hashes.Distinct().Count(), Is.EqualTo(40));
        }

        [Test]
        public void Build_LooseRamp_AverageRises_AndNoSongJumpsTwoVenues()
        {
            var tiers = SetlistBuilder.Build(Songs(60), Defs(), 7);
            for (int k = 0; k < tiers.Count - 1; k++)
            {
                Assert.That(All(new[] { tiers[k] }).Average(s => s.DifficultyScore),
                    Is.LessThan(All(new[] { tiers[k + 1] }).Average(s => s.DifficultyScore)));
            }
            for (int k = 0; k < tiers.Count - 2; k++)
            {
                var max = All(new[] { tiers[k] }).Max(s => s.DifficultyScore);
                var min = All(new[] { tiers[k + 2] }).Min(s => s.DifficultyScore);
                Assert.That(max, Is.LessThanOrEqualTo(min));
            }
        }

        [Test]
        public void Build_FirstVenue_VariesAcrossSeeds_EvenWhenEverySongIsUsed()
        {
            // 15 picked songs = 3 venues, so every song is used; only the slices can vary.
            var firstVenueSongs = new HashSet<string>();
            for (int seed = 0; seed < 40; seed++)
            {
                var garage = SetlistBuilder.Build(Songs(15), Defs(), seed)[0];
                foreach (var s in All(new[] { garage }))
                {
                    firstVenueSongs.Add(s.SongHash);
                }
            }
            Assert.That(firstVenueSongs.Count, Is.GreaterThan(5)); // was always the same 5
        }

        [Test]
        public void Build_EncoreIsHardestOfTier()
        {
            foreach (var t in SetlistBuilder.Build(Songs(60), Defs(), 3))
            {
                Assert.That(t.Songs.Count, Is.EqualTo(4));
                Assert.That(t.Encore.DifficultyScore, Is.GreaterThan(t.Songs.Max(s => s.DifficultyScore)));
                Assert.That(t.Songs.Select(s => s.DifficultyScore), Is.Ordered);
            }
        }

        [Test]
        public void Build_SameSeed_SameCareer_DifferentSeed_Differs()
        {
            string Key(int seed) => string.Join(",", All(SetlistBuilder.Build(Songs(60), Defs(), seed)).Select(s => s.SongHash));
            Assert.That(Key(5), Is.EqualTo(Key(5)));
            Assert.That(Key(5), Is.Not.EqualTo(Key(6)));
        }

        [Test]
        public void Build_ExcludesSongsOver600s()
        {
            var songs = Songs(30);
            songs.AddRange(Songs(30, 601).Select(s => { s.Hash = "long" + s.Hash; return s; }));
            var tiers = SetlistBuilder.Build(songs, Defs(), 1);
            Assert.That(All(tiers).Any(s => s.SongHash.StartsWith("long")), Is.False);
            Assert.That(tiers.Count, Is.EqualTo(6));
        }

        [Test]
        public void Build_UsesDefinitionNamesFromLayout()
        {
            var tiers = SetlistBuilder.Build(Songs(25), Defs(), 1);
            Assert.That(tiers.Select(t => t.Name), Is.EqualTo(new[] { "N0", "N2", "N4", "N6", "N7" }));
            Assert.That(tiers.Select(t => t.DefinitionIndex), Is.EqualTo(new[] { 0, 2, 4, 6, 7 }));
            Assert.That(tiers[0].Unlocked, Is.True);
            Assert.That(tiers[1].Unlocked, Is.False);
        }

        [Test]
        public void Build_TooFewDefs_Throws()
        {
            Assert.Throws<ArgumentException>(() => SetlistBuilder.Build(Songs(60), Defs().Take(5).ToList(), 1));
        }

        [Test]
        public void Build_TooFewSongs_ReturnsEmpty()
        {
            Assert.That(SetlistBuilder.Build(Songs(14), Defs(), 1), Is.Empty);
        }

        [Test]
        public void ParseList_ParsesAndThrowsFormatException()
        {
            var l = TierDefinition.ParseList("[{\"Name\":\"a\",\"Theme\":\"b\",\"VenueFile\":\"c\"}]");
            Assert.That(l[0].VenueFile, Is.EqualTo("c"));
            Assert.Throws<FormatException>(() => TierDefinition.ParseList("{nope"));
        }

        private static int IndexOf(List<ScoredSong> songs, string hash) => songs.FindIndex(x => x.Hash == hash);

        private static HashSet<string> Pool(List<ScoredSong> songs, int seed, int tier, int tierCount) =>
            SetlistBuilder.TierPool(songs, seed, tier, tierCount).Select(x => x.Hash).ToHashSet();

        [Test]
        public void ReplaceMissing_SwapsUnpassedSongFromSameBucket_LeavesPassedSongAlone()
        {
            var songs = Songs(60);
            var save = new CareerSave { Seed = 9 };
            save.Tiers = SetlistBuilder.Build(songs, Defs(), save.Seed);
            var tier = save.Tiers[2];
            var passed = tier.Songs[0];
            passed.Passed = true;
            var missingPassed = passed.SongHash;
            var missingUnpassed = tier.Songs[1].SongHash;
            var lib = new HashSet<string>(songs.Select(s => s.Hash));
            lib.Remove(missingPassed);
            lib.Remove(missingUnpassed);

            int replaced = SetlistBuilder.ReplaceMissing(save, lib, songs);

            Assert.That(replaced, Is.EqualTo(1));
            Assert.That(tier.Songs.Any(s => s.SongHash == missingPassed), Is.True);
            Assert.That(tier.Songs.Any(s => s.SongHash == missingUnpassed), Is.False);
            Assert.That(tier.Songs.Count, Is.EqualTo(4));
            Assert.That(tier.Songs.Select(s => s.DifficultyScore), Is.Ordered);
            var pool = Pool(songs, save.Seed, 2, 8);
            Assert.That(tier.Songs.Concat(new[] { tier.Encore }).All(s => pool.Contains(s.SongHash)), Is.True);
            Assert.That(All(save.Tiers).Select(s => s.SongHash).Distinct().Count(), Is.EqualTo(40));
        }
        [Test]
        public void ReplaceMissing_MissingEncore_IsReplacedFromSameBucket()
        {
            var songs = Songs(60);
            var save = new CareerSave { Seed = 4 };
            save.Tiers = SetlistBuilder.Build(songs, Defs(), save.Seed);
            var tier = save.Tiers[5];
            string oldEncore = tier.Encore.SongHash;
            var lib = new HashSet<string>(songs.Select(s => s.Hash));
            lib.Remove(oldEncore);

            int replaced = SetlistBuilder.ReplaceMissing(save, lib, songs);

            Assert.That(replaced, Is.EqualTo(1));
            Assert.That(tier.Encore.SongHash, Is.Not.EqualTo(oldEncore));
            Assert.That(Pool(songs, save.Seed, 5, 8).Contains(tier.Encore.SongHash), Is.True);
            Assert.That(All(save.Tiers).Select(s => s.SongHash).Distinct().Count(), Is.EqualTo(40));
        }

        [Test]
        public void ReplaceMissing_NoCandidate_LeavesSongAndCountsZero()
        {
            var songs = Songs(60);
            var save = new CareerSave { Seed = 4 };
            save.Tiers = SetlistBuilder.Build(songs, Defs(), save.Seed);
            var used = All(save.Tiers).Select(s => s.SongHash).ToHashSet();
            var eligible = songs.Where(s => used.Contains(s.Hash)).ToList(); // every library song is already in use
            string missing = save.Tiers[1].Songs[2].SongHash;
            var lib = new HashSet<string>(used);
            lib.Remove(missing);

            int replaced = SetlistBuilder.ReplaceMissing(save, lib, eligible);

            Assert.That(replaced, Is.EqualTo(0));
            Assert.That(save.Tiers[1].Songs.Any(s => s.SongHash == missing), Is.True);
        }

        [Test]
        public void ReplaceMissing_CandidateNotInLibrary_IsSkipped()
        {
            var songs = Songs(60);
            var save = new CareerSave { Seed = 4 };
            save.Tiers = SetlistBuilder.Build(songs, Defs(), save.Seed);
            var tier = save.Tiers[2]; // a pool of 7: 5 used, 2 unused
            var used = All(save.Tiers).Select(s => s.SongHash).ToHashSet();
            var unused = SetlistBuilder.TierPool(songs, save.Seed, 2, 8).Select(s => s.Hash).Where(h => !used.Contains(h)).ToList();
            Assert.That(unused.Count, Is.EqualTo(2));
            string missing = tier.Songs[0].SongHash;
            var lib = new HashSet<string>(songs.Select(s => s.Hash));
            lib.Remove(missing);
            lib.Remove(unused[0]); // not installed, must be skipped

            int replaced = SetlistBuilder.ReplaceMissing(save, lib, songs);

            Assert.That(replaced, Is.EqualTo(1));
            Assert.That(tier.Songs.Any(s => s.SongHash == unused[1]), Is.True);
            Assert.That(tier.Songs.Any(s => s.SongHash == unused[0]), Is.False);
        }

        /// <summary>Easy by default: one free reroll per spot, no fame. Medium and up pay fame (FameRerollTests).</summary>
        private static CareerSave RerollSave(List<ScoredSong> songs, YARG.Core.Difficulty difficulty = YARG.Core.Difficulty.Easy)
        {
            var save = new CareerSave { Seed = 11, Difficulty = difficulty };
            save.Tiers = SetlistBuilder.Build(songs, Defs(), save.Seed);
            return save;
        }

        private static AttemptOutcome Play(CareerSave save, int tier, TierSong song, float stars)
        {
            return CareerProgress.Record(save, new AttemptRecord
            {
                TierIndex = tier, SongHash = song.SongHash, IsEncore = save.Tiers[tier].Encore == song,
                Passed = true, Stars = (int) stars, ExactStars = stars, At = DateTime.UtcNow,
            });
        }

        private static void ClearTier(CareerSave save, int tier, float stars)
        {
            foreach (var song in save.Tiers[tier].Songs.ToList())
            {
                Play(save, tier, song, stars);
            }
            Play(save, tier, save.Tiers[tier].Encore, stars);
        }

        [Test]
        public void Reroll_PicksUnusedSongFromSameBucket()
        {
            var songs = Songs(60);
            var save = RerollSave(songs);
            var tier = save.Tiers[2];
            var slot = tier.Songs[1];
            string old = slot.SongHash;
            var lib = new HashSet<string>(songs.Select(x => x.Hash));

            Assert.That(SetlistBuilder.Reroll(save, 2, slot, lib, songs, new Random(1)), Is.True);

            Assert.That(slot.SongHash, Is.Not.EqualTo(old));
            Assert.That(Pool(songs, save.Seed, 2, 8).Contains(slot.SongHash), Is.True);
            Assert.That(All(save.Tiers).Select(x => x.SongHash).Distinct().Count(), Is.EqualTo(40));
        }

        [Test]
        public void Reroll_FirstSong_StaysInItsSpot()
        {
            var songs = Songs(60);
            var save = RerollSave(songs);
            var tier = save.Tiers[0];
            var others = tier.Songs.Skip(1).Select(x => x.SongHash).ToList();
            var lib = new HashSet<string>(songs.Select(x => x.Hash));

            for (int seed = 0; seed < 10; seed++)
            {
                var fresh = RerollSave(songs);
                var first = fresh.Tiers[0].Songs[0];
                Assert.That(SetlistBuilder.Reroll(fresh, 0, first, lib, songs, new Random(seed)), Is.True);
                Assert.That(fresh.Tiers[0].Songs[0], Is.SameAs(first));
                Assert.That(fresh.Tiers[0].Songs.Skip(1).Select(x => x.SongHash), Is.EqualTo(others));
            }
        }

        [Test]
        public void Reroll_ResetsResultsAndMarksRerolled()
        {
            var songs = Songs(60);
            var save = RerollSave(songs);
            var slot = save.Tiers[0].Songs[0];
            Play(save, 0, slot, 4f);
            int before = Fame.BandFame(save);
            var lib = new HashSet<string>(songs.Select(x => x.Hash));

            Assert.That(SetlistBuilder.Reroll(save, 0, slot, lib, songs, new Random(1)), Is.True);

            Assert.That(slot.Passed, Is.False);
            Assert.That(slot.BestStars, Is.EqualTo(0));
            Assert.That(slot.BestExactStars, Is.EqualTo(0f));
            Assert.That(slot.BestAccuracy, Is.EqualTo(0f));
            Assert.That(slot.Rerolled, Is.True);
            Assert.That(before, Is.EqualTo(Fame.SongFame(4f)));
            Assert.That(Fame.BandFame(save), Is.EqualTo(0));
        }

        [Test]
        public void Reroll_SecondTimeRefused()
        {
            var songs = Songs(60);
            var save = RerollSave(songs);
            var slot = save.Tiers[0].Songs[0];
            var lib = new HashSet<string>(songs.Select(x => x.Hash));
            Assert.That(SetlistBuilder.CanReroll(save, 0, slot), Is.True);
            SetlistBuilder.Reroll(save, 0, slot, lib, songs, new Random(1));
            string after = slot.SongHash;

            Assert.That(SetlistBuilder.CanReroll(save, 0, slot), Is.False);
            Assert.That(SetlistBuilder.Reroll(save, 0, slot, lib, songs, new Random(2)), Is.False);
            Assert.That(slot.SongHash, Is.EqualTo(after));
        }

        [Test]
        public void Reroll_NoCandidate_ChangesNothing()
        {
            var songs = Songs(60);
            var save = RerollSave(songs);
            var used = All(save.Tiers).Select(x => x.SongHash).ToHashSet();
            var eligible = songs.Where(x => used.Contains(x.Hash)).ToList();
            var slot = save.Tiers[1].Songs[2];
            Play(save, 0, save.Tiers[0].Songs[0], 3f);
            string old = slot.SongHash;

            Assert.That(SetlistBuilder.Reroll(save, 1, slot, used, eligible, new Random(1)), Is.False);
            Assert.That(slot.SongHash, Is.EqualTo(old));
            Assert.That(slot.Rerolled, Is.False);
        }

        [Test]
        public void Reroll_PassedSong_KeepsEncoreAndNextTierOpen()
        {
            var songs = Songs(60);
            var save = RerollSave(songs);
            ClearTier(save, 0, 5f);
            Assert.That(save.Tiers[1].Unlocked, Is.True);
            var lib = new HashSet<string>(songs.Select(x => x.Hash));

            Assert.That(SetlistBuilder.Reroll(save, 0, save.Tiers[0].Songs[0], lib, songs, new Random(1)), Is.True);

            Assert.That(CareerProgress.IsEncoreUnlocked(save.Tiers[0]), Is.True);
            Assert.That(CareerProgress.IsTierComplete(save.Tiers[0]), Is.True);
            Assert.That(save.Tiers[1].Unlocked, Is.True);
        }

        [Test]
        public void Reroll_Medium_ChargesRisingFameUntilSpareRunsOut()
        {
            var songs = Songs(60);
            var save = RerollSave(songs, YARG.Core.Difficulty.Medium);
            ClearTier(save, 0, 5f); // 5 spots x 100 = 500 fame; venue 1 opens
            Assert.That(save.Tiers[1].Unlocked, Is.True);
            Assert.That(Fame.Spare(save), Is.EqualTo(500 - Fame.Required(save, 2)));
            Assert.That(Fame.Spare(save), Is.EqualTo(157));
            var slot = save.Tiers[1].Songs[0];
            var lib = new HashSet<string>(songs.Select(x => x.Hash));

            Assert.That(SetlistBuilder.Reroll(save, 1, slot, lib, songs, new Random(1)), Is.True);
            Assert.That(save.FameSpent, Is.EqualTo(50));
            Assert.That(slot.Rerolls, Is.EqualTo(1));
            Assert.That(slot.Rerolled, Is.True);

            Assert.That(SetlistBuilder.Reroll(save, 1, slot, lib, songs, new Random(2)), Is.True);
            Assert.That(save.FameSpent, Is.EqualTo(150));
            Assert.That(slot.Rerolls, Is.EqualTo(2));
            Assert.That(Fame.Spare(save), Is.EqualTo(7));

            string kept = slot.SongHash;
            Assert.That(SetlistBuilder.Reroll(save, 1, slot, lib, songs, new Random(3)), Is.False); // 150 > 7
            Assert.That(slot.SongHash, Is.EqualTo(kept));
            Assert.That(save.FameSpent, Is.EqualTo(150));
            Assert.That(slot.Rerolls, Is.EqualTo(2));
        }

        [Test]
        public void Reroll_Medium_WalledBand_Refused()
        {
            var songs = Songs(60);
            var save = RerollSave(songs, YARG.Core.Difficulty.Medium);
            ClearTier(save, 0, 1f); // walled: next venue not reached, no spare fame
            Assert.That(Fame.WaitingTier(save), Is.EqualTo(1));
            var slot = save.Tiers[0].Encore;
            string old = slot.SongHash;
            var lib = new HashSet<string>(songs.Select(x => x.Hash));

            Assert.That(SetlistBuilder.Reroll(save, 0, slot, lib, songs, new Random(1)), Is.False);
            Assert.That(slot.SongHash, Is.EqualTo(old));
            Assert.That(save.FameSpent, Is.EqualTo(0));
        }

        [Test]
        public void Reroll_NoCandidate_ChargesNothing()
        {
            var songs = Songs(60);
            var save = RerollSave(songs, YARG.Core.Difficulty.Medium);
            ClearTier(save, 0, 5f);
            var used = All(save.Tiers).Select(x => x.SongHash).ToHashSet();
            var eligible = songs.Where(x => used.Contains(x.Hash)).ToList();
            var slot = save.Tiers[1].Songs[0];

            Assert.That(SetlistBuilder.Reroll(save, 1, slot, used, eligible, new Random(1)), Is.False);
            Assert.That(save.FameSpent, Is.EqualTo(0));
            Assert.That(slot.Rerolls, Is.EqualTo(0));
        }
    }
}
