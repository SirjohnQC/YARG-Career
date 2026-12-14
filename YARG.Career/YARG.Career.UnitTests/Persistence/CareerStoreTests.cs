using System;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Persistence;
using YARG.Core;

namespace YARG.Career.UnitTests.Persistence
{
    public class CareerStoreTests
    {
        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "career_store_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, true);
            }
        }

        private static CareerSave MakeSave()
        {
            var save = new CareerSave
            {
                Slot = 2,
                ProfileId = Guid.NewGuid(),
                BandName = "The Testers",
                Instrument = Instrument.FiveFretGuitar,
                Difficulty = Difficulty.Hard,
                Seed = 1234,
                Cash = 987654321012L,
                CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                BossProgress = new JObject { ["phase"] = 3 },
            };
            var tier = new CareerTier
            {
                DefinitionIndex = 1, Name = "Garage", Theme = "80s", VenueFile = "v.yarground", Unlocked = true,
            };
            tier.Songs.Add(new TierSong
            {
                SongHash = "abc", Title = "T", Artist = "A", Year = "1999", DifficultyScore = 2.5,
                Passed = true, BestStars = 4, BestAccuracy = 0.75f,
            });
            tier.Encore = new TierSong { SongHash = "enc", Title = "E", Artist = "A2" };
            save.Tiers.Add(tier);
            save.Inventory.Add("pick");
            save.Story.Band = new BandSheet { Origin = "Town" };
            save.Story.Band.Members["guitar"] = "Sam";
            save.Story.Cast.Add(new CastMember { Name = "N", Role = "R", Description = "D" });
            save.Story.Summary = "sum";
            save.Story.History.Add(new AttemptRecord
            {
                TierIndex = 0, SongHash = "abc", Title = "T", IsEncore = true, Passed = true, Stars = 5,
                Accuracy = 0.9f, MaxCombo = 100, PercentReached = 1f, At = new DateTime(2026, 2, 3, 0, 0, 0, DateTimeKind.Utc),
            });
            save.Story.Beats.Add(new StoryBeat { Kind = StoryBeatKind.EncoreIntro, TierIndex = 0, Text = "hi", FromFallback = true });
            return save;
        }

        [Test]
        public void SaveThenLoad_RoundTripsAllFields()
        {
            var store = new CareerStore(_dir);
            var save = MakeSave();
            store.Save(save);

            Assert.That(store.GetSlotState(2), Is.EqualTo(SlotState.Ok));
            var loaded = store.Load(2);
            Assert.That(loaded, Is.Not.Null);
            Assert.That(JToken.DeepEquals(JObject.FromObject(loaded), JObject.FromObject(save)), Is.True);
            Assert.That(loaded.ProfileId, Is.EqualTo(save.ProfileId));
            Assert.That(loaded.Instrument, Is.EqualTo(Instrument.FiveFretGuitar));
            Assert.That(loaded.Cash, Is.EqualTo(987654321012L));
            Assert.That(loaded.CreatedAt, Is.EqualTo(save.CreatedAt));
            Assert.That(loaded.BossProgress["phase"].Value<int>(), Is.EqualTo(3));
            Assert.That(loaded.Tiers, Has.Count.EqualTo(1));
            Assert.That(loaded.Tiers[0].Songs, Has.Count.EqualTo(1));
            Assert.That(loaded.Inventory, Has.Count.EqualTo(1));
            Assert.That(loaded.Story.History, Has.Count.EqualTo(1));
            Assert.That(loaded.Story.Beats, Has.Count.EqualTo(1));
            Assert.That(loaded.Story.Cast, Has.Count.EqualTo(1));
            Assert.That(loaded.Story.Band.Members["guitar"], Is.EqualTo("Sam"));
            Assert.That(File.ReadAllText(Path.Combine(_dir, "career_slot2.json")), Does.Contain("\"FiveFretGuitar\""));
        }

        [Test]
        public void Save_LeavesNoTmpFile()
        {
            var store = new CareerStore(_dir);
            var save = MakeSave();
            store.Save(save);
            store.Save(save);
            Assert.That(Directory.GetFiles(_dir, "*.tmp"), Is.Empty);
        }

        [Test]
        public void EmptySlot_IsEmpty_AndLoadIsNull()
        {
            var store = new CareerStore(_dir);
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
            Assert.That(store.Load(1), Is.Null);
        }

        [Test]
        public void CorruptFile_ReportsDamaged_AndLoadRenamesToCorrupt_AndSlotBecomesEmpty()
        {
            var path = Path.Combine(_dir, "career_slot1.json");
            File.WriteAllText(path, "{not json");
            var store = new CareerStore(_dir);

            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Damaged));
            Assert.That(store.Load(1), Is.Null);
            Assert.That(File.Exists(path + ".corrupt"), Is.True);
            Assert.That(File.Exists(path), Is.False);
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Empty));
        }

        [Test]
        public void FutureVersion_IsDamaged_AndFileUntouched()
        {
            var path = Path.Combine(_dir, "career_slot3.json");
            const string text = "{\"Version\": 2, \"Slot\": 3}";
            File.WriteAllText(path, text);
            var store = new CareerStore(_dir);

            Assert.That(store.GetSlotState(3), Is.EqualTo(SlotState.Damaged));
            Assert.That(store.Load(3), Is.Null);
            Assert.That(File.ReadAllText(path), Is.EqualTo(text));
            Assert.That(File.Exists(path + ".corrupt"), Is.False);
        }

        [Test]
        public void MissingVersion_TreatedAsV1()
        {
            File.WriteAllText(Path.Combine(_dir, "career_slot1.json"), "{\"Slot\": 1, \"BandName\": \"X\"}");
            var store = new CareerStore(_dir);
            Assert.That(store.GetSlotState(1), Is.EqualTo(SlotState.Ok));
            Assert.That(store.Load(1).BandName, Is.EqualTo("X"));
        }

        [Test]
        public void Delete_RemovesSlot()
        {
            var store = new CareerStore(_dir);
            var save = MakeSave();
            store.Save(save);
            store.Delete(2);
            Assert.That(store.GetSlotState(2), Is.EqualTo(SlotState.Empty));
            Assert.DoesNotThrow(() => store.Delete(2));
        }

        [TestCase(0)]
        [TestCase(4)]
        public void OutOfRangeSlot_Throws(int slot)
        {
            var store = new CareerStore(_dir);
            Assert.Throws<ArgumentOutOfRangeException>(() => store.GetSlotState(slot));
            Assert.Throws<ArgumentOutOfRangeException>(() => store.Load(slot));
            Assert.Throws<ArgumentOutOfRangeException>(() => store.Delete(slot));
            Assert.Throws<ArgumentOutOfRangeException>(() => store.Save(new CareerSave { Slot = slot }));
        }
    }
}
