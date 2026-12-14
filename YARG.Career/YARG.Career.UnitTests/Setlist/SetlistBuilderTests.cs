using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Model;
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
        public void Build_RampHolds_MaxScoreOfTierK_LessOrEqual_MinScoreOfTierKPlus1()
        {
            var tiers = SetlistBuilder.Build(Songs(60), Defs(), 7);
            for (int k = 0; k < tiers.Count - 1; k++)
            {
                var max = All(new[] { tiers[k] }).Max(s => s.DifficultyScore);
                var min = All(new[] { tiers[k + 1] }).Min(s => s.DifficultyScore);
                Assert.That(max, Is.LessThanOrEqualTo(min));
            }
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
            // Tier index 2 of 8 over 60 songs: bucket is [60*2/8, 60*3/8) = [15, 22).
            Assert.That(tier.Songs.Concat(new[] { tier.Encore }).All(s => IndexOf(songs, s.SongHash) >= 15 && IndexOf(songs, s.SongHash) < 22), Is.True);
            Assert.That(All(save.Tiers).Select(s => s.SongHash).Distinct().Count(), Is.EqualTo(40));
        }
        [Test]
        public void ReplaceMissing_MissingEncore_IsReplacedFromSameBucket()
        {
            var songs = Songs(60);
            var save = new CareerSave { Seed = 4 };
            save.Tiers = SetlistBuilder.Build(songs, Defs(), save.Seed);
            var tier = save.Tiers[5]; // bucket [37, 45)
            string oldEncore = tier.Encore.SongHash;
            var lib = new HashSet<string>(songs.Select(s => s.Hash));
            lib.Remove(oldEncore);

            int replaced = SetlistBuilder.ReplaceMissing(save, lib, songs);

            Assert.That(replaced, Is.EqualTo(1));
            Assert.That(tier.Encore.SongHash, Is.Not.EqualTo(oldEncore));
            int idx = IndexOf(songs, tier.Encore.SongHash);
            Assert.That(idx, Is.InRange(37, 44));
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
            var tier = save.Tiers[2]; // bucket [15, 22): 5 used, 2 unused
            var used = All(save.Tiers).Select(s => s.SongHash).ToHashSet();
            var unused = songs.GetRange(15, 7).Select(s => s.Hash).Where(h => !used.Contains(h)).ToList();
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
    }
}
