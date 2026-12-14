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
            var bucketSize = 60 / 8;
            var idx = songs.FindIndex(s => s.Hash == tier.Songs[1].SongHash);
            Assert.That(idx / bucketSize == 2 || idx >= 2 * 60 / 8 && idx < 3 * 60 / 8, Is.True);
            Assert.That(All(save.Tiers).Select(s => s.SongHash).Distinct().Count(), Is.EqualTo(40));
        }
    }
}
