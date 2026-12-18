using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Packs;
using YARG.Career.Persistence;
using YARG.Career.Progression;
using YARG.Career.Setlist;
using YARG.Career.UnitTests.Packs;
using CoreDifficulty = YARG.Core.Difficulty;

namespace YARG.Career.UnitTests.Progression
{
    public class PackProgressTests
    {
        private static AttemptRecord Pass(int tier, string hash, float stars, bool encore = false)
        {
            return new AttemptRecord
            {
                TierIndex = tier, SongHash = hash, IsEncore = encore, Passed = true,
                Stars = (int) stars, ExactStars = stars, Accuracy = 0.9f, At = DateTime.UtcNow,
            };
        }

        /// <summary>A 3-venue pack save; <paramref name="missing"/> names absent spots as "v.s" or "v.e".</summary>
        private static CareerSave PackSave(CoreDifficulty difficulty, params string[] missing)
        {
            var pack = PackTiersTests.MakePack();
            return new CareerSave
            {
                Difficulty = difficulty,
                PackName = pack.Name,
                PackFile = pack.FileName,
                Tiers = PackTiers.Build(pack, PackTiersTests.Defs(), PackTiersTests.IndexWithout(pack, missing)),
            };
        }

        [Test]
        public void EncoreOpensWhenInstalledSongsPassed()
        {
            var save = PackSave(CoreDifficulty.Easy, "0.1", "0.3");
            var tier = save.Tiers[0];
            Assert.That(CareerProgress.IsEncoreUnlocked(tier), Is.False);
            CareerProgress.Record(save, Pass(0, "h00", 4f));
            var outcome = CareerProgress.Record(save, Pass(0, "h02", 4f));
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.EncoreUnlocked));
            Assert.That(CareerProgress.IsEncoreUnlocked(tier), Is.True);
        }

        [Test]
        public void EncoreOpensAtOnceWhenAllSongsMissing()
        {
            var save = PackSave(CoreDifficulty.Easy, "0.0", "0.1", "0.2", "0.3");
            Assert.That(CareerProgress.IsEncoreUnlocked(save.Tiers[0]), Is.True);
            Assert.That(CareerProgress.IsTierComplete(save.Tiers[0]), Is.False);
        }

        [Test]
        public void MissingEncore_VenueCompletesOnLastInstalledPass()
        {
            var save = PackSave(CoreDifficulty.Easy, "0.e");
            for (int s = 0; s < 3; s++)
            {
                Assert.That(CareerProgress.Record(save, Pass(0, $"h0{s}", 4f)).Progress, Is.EqualTo(ProgressEvent.None));
            }
            var outcome = CareerProgress.Record(save, Pass(0, "h03", 4f));
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.TierCompleted));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.None));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
            Assert.That(save.Tiers[2].Unlocked, Is.False);
            Assert.That(save.Tiers[0].CompletedKept, Is.True);
        }

        [Test]
        public void MissingEncore_LastVenue_CompletesCareer()
        {
            var save = PackSave(CoreDifficulty.Easy, "2.e");
            save.Tiers[2].Unlocked = true;
            AttemptOutcome outcome = default;
            for (int s = 0; s < 4; s++)
            {
                outcome = CareerProgress.Record(save, Pass(2, $"h2{s}", 4f));
            }
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.CareerCompleted));
        }

        [Test]
        public void MissingEncore_FameWallStillApplies()
        {
            var save = PackSave(CoreDifficulty.Medium, "0.e");
            AttemptOutcome outcome = default;
            for (int s = 0; s < 4; s++)
            {
                outcome = CareerProgress.Record(save, Pass(0, $"h0{s}", 2f));
            }
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.TierCompleted));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.Wall));
            Assert.That(save.Tiers[1].Unlocked, Is.False);
        }

        [Test]
        public void Settle_CascadesThroughEmptyVenue()
        {
            var save = PackSave(CoreDifficulty.Easy, "1.0", "1.1", "1.2", "1.3", "1.e");
            for (int s = 0; s < 4; s++)
            {
                CareerProgress.Record(save, Pass(0, $"h0{s}", 4f));
            }
            var outcome = CareerProgress.Record(save, Pass(0, "h0e", 4f, encore: true));
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.TierCompleted));
            Assert.That(save.Tiers[1].Unlocked, Is.True);
            Assert.That(save.Tiers[2].Unlocked, Is.True);
        }

        [Test]
        public void Settle_StopsAtFame()
        {
            // Medium: fame needed for venue 2 equals venue 1's (venue 2 has nothing installed before it but venue 1).
            var save = PackSave(CoreDifficulty.Medium, "1.0", "1.1", "1.2", "1.3", "1.e");
            save.Tiers[1].Unlocked = true;
            Assert.That(CareerProgress.Settle(save), Is.EqualTo(0)); // venue 1 is open and complete, but no fame yet for venue 2
            Assert.That(save.Tiers[2].Unlocked, Is.False);

            save.Tiers[0].Songs.ForEach(s => s.Passed = true);
            save.Tiers[0].Encore.Passed = true; // complete, but zero stars: no fame
            Assert.That(CareerProgress.Settle(save), Is.EqualTo(0));
            Assert.That(save.Tiers[2].Unlocked, Is.False);
        }

        [Test]
        public void LockedEmptyVenue_IsNotWaitingOnFame()
        {
            // Venue 1 is locked and all missing (so it reads as complete); venue 0 is still being played.
            var save = PackSave(CoreDifficulty.Medium, "1.0", "1.1", "1.2", "1.3", "1.e");
            CareerProgress.Record(save, Pass(0, "h00", 5f));
            var outcome = CareerProgress.Record(save, Pass(0, "h01", 5f));
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.None));
            Assert.That(save.Tiers[1].Unlocked, Is.False);
            Assert.That(save.Tiers[2].Unlocked, Is.False);
            Assert.That(Fame.WaitingTier(save), Is.EqualTo(-1));
        }

        [Test]
        public void Record_SameChartTwice_PassesTheNextUnpassedSpot()
        {
            // Backstop for a save whose venue lists one chart twice (the parser now rejects such packs).
            var save = PackSave(CoreDifficulty.Easy);
            var tier = save.Tiers[0];
            tier.Songs[1].SongHash = "h00";
            CareerProgress.Record(save, Pass(0, "h00", 4f));
            Assert.That(tier.Songs[0].Passed, Is.True);
            Assert.That(tier.Songs[1].Passed, Is.False);
            CareerProgress.Record(save, Pass(0, "h00", 4f));
            Assert.That(tier.Songs[1].Passed, Is.True);
            CareerProgress.Record(save, Pass(0, "h02", 4f));
            var outcome = CareerProgress.Record(save, Pass(0, "h03", 4f));
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.EncoreUnlocked));

            // Both passed: a replay still lands on the first spot.
            CareerProgress.Record(save, Pass(0, "h00", 5f));
            Assert.That(tier.Songs[0].BestStars, Is.EqualTo(5));
            Assert.That(tier.Songs[1].BestStars, Is.EqualTo(4));
        }

        [Test]
        public void LastVenueAllMissing_EncorePassBeforeIt_CompletesCareer()
        {
            var save = PackSave(CoreDifficulty.Easy, "2.0", "2.1", "2.2", "2.3", "2.e");
            save.Tiers[1].Unlocked = true;
            for (int s = 0; s < 4; s++)
            {
                CareerProgress.Record(save, Pass(1, $"h1{s}", 4f));
            }
            var outcome = CareerProgress.Record(save, Pass(1, "h1e", 4f, encore: true));
            Assert.That(save.Tiers[2].Unlocked, Is.True);
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.CareerCompleted));
        }

        [Test]
        public void LastVenueAllMissing_FameReachOpensIt_CompletesCareer()
        {
            // Medium: venue 1 is passed but fame is short; a replay that adds the fame opens the empty last venue.
            var save = PackSave(CoreDifficulty.Medium, "2.0", "2.1", "2.2", "2.3", "2.e");
            save.Tiers[1].Unlocked = true;
            AttemptOutcome outcome = default;
            for (int s = 0; s < 4; s++)
            {
                CareerProgress.Record(save, Pass(1, $"h1{s}", 1f));
            }
            outcome = CareerProgress.Record(save, Pass(1, "h1e", 1f, encore: true));
            Assume.That(outcome.Fame, Is.EqualTo(FameEvent.Wall));
            Assume.That(save.Tiers[2].Unlocked, Is.False);

            for (int s = 0; s < 4 && !save.Tiers[2].Unlocked; s++)
            {
                outcome = CareerProgress.Record(save, Pass(0, $"h0{s}", 5f));
            }
            Assert.That(save.Tiers[2].Unlocked, Is.True);
            Assert.That(outcome.Fame, Is.EqualTo(FameEvent.Reached));
            Assert.That(outcome.ReachedTier, Is.EqualTo(2));
            Assert.That(outcome.Progress, Is.EqualTo(ProgressEvent.CareerCompleted));
        }

        [Test]
        public void StockCareer_LastEncoreStillCompletesCareer_AndTierCompletionIsUnchanged()
        {
            var save = PackSave(CoreDifficulty.Easy);
            save.PackName = null;
            save.PackFile = null;
            Assume.That(save.IsPack, Is.False);
            for (int s = 0; s < 4; s++)
            {
                CareerProgress.Record(save, Pass(0, $"h0{s}", 4f));
            }
            Assert.That(CareerProgress.Record(save, Pass(0, "h0e", 4f, encore: true)).Progress,
                Is.EqualTo(ProgressEvent.TierCompleted));
        }

        [Test]
        public void Record_RejectsEmptyHash()
        {
            var save = PackSave(CoreDifficulty.Easy, "0.1");
            Assert.Throws<ArgumentException>(() => CareerProgress.Record(save, Pass(0, "", 4f)));
            Assert.Throws<ArgumentException>(() => CareerProgress.Record(save, Pass(0, null!, 4f)));
            Assert.That(save.Tiers[0].Songs[1].Passed, Is.False);
        }

        [Test]
        public void FameRequired_CountsInstalledOnly()
        {
            var save = PackSave(CoreDifficulty.Medium, "0.0");
            Assert.That(Fame.Required(save, 1),
                Is.EqualTo((int) Math.Round(Fame.Curve(3.5f) * 4, MidpointRounding.AwayFromZero)));
        }

        [Test]
        public void CanReroll_FalseForPack()
        {
            var save = PackSave(CoreDifficulty.Easy);
            Assert.That(SetlistBuilder.CanReroll(save, 0, save.Tiers[0].Songs[0]), Is.False);
            save.PackName = null;
            Assert.That(SetlistBuilder.CanReroll(save, 0, save.Tiers[0].Songs[0]), Is.True);
        }

        [Test]
        public void OldSaveJson_LoadsAsNonPack()
        {
            var dir = Path.Combine(Path.GetTempPath(), "career_pack_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "career_slot1.json"),
                    "{\"Version\":1,\"BandName\":\"Old\",\"Tiers\":[{\"Name\":\"Garage\",\"Unlocked\":true," +
                    "\"Songs\":[{\"SongHash\":\"a\",\"Title\":\"A\"}],\"Encore\":{\"SongHash\":\"e\",\"Title\":\"E\"}}]}");
                var save = new CareerStore(dir).Load(1);
                Assert.That(save, Is.Not.Null);
                Assert.That(save.IsPack, Is.False);
                Assert.That(save.PackFile, Is.Null);
                Assert.That(save.Tiers[0].Songs[0].Spellings, Is.Null);
                Assert.That(save.Tiers[0].Encore.Spellings, Is.Null);
                Assert.That(save.Tiers[0].Songs[0].IsInstalled, Is.True);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }
    }
}
