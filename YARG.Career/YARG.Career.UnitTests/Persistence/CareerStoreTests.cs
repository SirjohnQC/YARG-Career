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
            File.WriteAllText(Path.Combine(_dir, "career_slot1.json"),
                "{\"Slot\": 1, \"BandName\": \"X\", \"Tiers\": [{\"Songs\": [], \"Encore\": {\"SongHash\": \"e\"}}]}");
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

        private string WriteJson(int slot, Action<JObject> edit)
        {
            var obj = JObject.FromObject(MakeSave(), Newtonsoft.Json.JsonSerializer.Create(JsonFile.Settings));
            edit(obj);
            var path = Path.Combine(_dir, $"career_slot{slot}.json");
            File.WriteAllText(path, obj.ToString());
            return path;
        }

        private void AssertDamagedAndRenamed(string path, int slot)
        {
            var store = new CareerStore(_dir);
            Assert.That(store.GetSlotState(slot), Is.EqualTo(SlotState.Damaged));
            Assert.That(store.Load(slot), Is.Null);
            Assert.That(File.Exists(path + ".corrupt"), Is.True);
            Assert.That(File.Exists(path), Is.False);
        }

        [Test]
        public void TiersNull_IsCorrupt()
        {
            AssertDamagedAndRenamed(WriteJson(1, o => o["Tiers"] = JValue.CreateNull()), 1);
        }

        [Test]
        public void TiersEmpty_IsCorrupt()
        {
            AssertDamagedAndRenamed(WriteJson(1, o => o["Tiers"] = new JArray()), 1);
        }

        [Test]
        public void TierNull_IsCorrupt()
        {
            AssertDamagedAndRenamed(WriteJson(1, o => ((JArray) o["Tiers"]).Add(JValue.CreateNull())), 1);
        }

        [Test]
        public void TierSongsNull_IsCorrupt()
        {
            AssertDamagedAndRenamed(WriteJson(1, o => o["Tiers"][0]["Songs"] = JValue.CreateNull()), 1);
        }

        [Test]
        public void SongEntryNull_IsCorrupt()
        {
            AssertDamagedAndRenamed(WriteJson(1, o => ((JArray) o["Tiers"][0]["Songs"]).Add(JValue.CreateNull())), 1);
        }

        [Test]
        public void EncoreNull_IsCorrupt()
        {
            AssertDamagedAndRenamed(WriteJson(1, o => o["Tiers"][0]["Encore"] = JValue.CreateNull()), 1);
        }

        [Test]
        public void StoryNull_NormalizedToEmpty()
        {
            WriteJson(1, o => o["Story"] = JValue.CreateNull());
            var save = new CareerStore(_dir).Load(1);
            Assert.That(save.Story, Is.Not.Null);
            Assert.That(save.Story.History, Is.Empty);
            Assert.That(save.Story.Beats, Is.Empty);
            Assert.That(save.Story.Cast, Is.Empty);
        }

        [Test]
        public void StoryListsNull_NormalizedToEmpty()
        {
            WriteJson(1, o =>
            {
                o["Story"]["History"] = JValue.CreateNull();
                o["Story"]["Beats"] = JValue.CreateNull();
                o["Story"]["Cast"] = JValue.CreateNull();
                o["Inventory"] = JValue.CreateNull();
            });
            var save = new CareerStore(_dir).Load(1);
            Assert.That(save, Is.Not.Null);
            Assert.That(save.Story.History, Is.Empty);
            Assert.That(save.Story.Beats, Is.Empty);
            Assert.That(save.Story.Cast, Is.Empty);
            Assert.That(save.Inventory, Is.Empty);
        }

        [Test]
        public void Load_SetsSlotFromRequestedSlot_NotFromFile()
        {
            var store = new CareerStore(_dir);
            store.Save(MakeSave()); // Slot = 2
            File.Copy(Path.Combine(_dir, "career_slot2.json"), Path.Combine(_dir, "career_slot3.json"));
            var loaded = store.Load(3);
            Assert.That(loaded.Slot, Is.EqualTo(3));
            store.Save(loaded);
            Assert.That(store.Load(2).Slot, Is.EqualTo(2));
        }

        [Test]
        public void Load_MissingSlotInFile_StillSavable()
        {
            WriteJson(1, o => o.Remove("Slot"));
            var store = new CareerStore(_dir);
            var loaded = store.Load(1);
            Assert.That(loaded.Slot, Is.EqualTo(1));
            Assert.DoesNotThrow(() => store.Save(loaded));
        }

        [Test]
        public void LockedFile_IsDamaged_LoadReturnsNull_AndIsNotRenamed()
        {
            var store = new CareerStore(_dir);
            store.Save(MakeSave());
            var path = Path.Combine(_dir, "career_slot2.json");
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.That(store.GetSlotState(2), Is.EqualTo(SlotState.Damaged));
                Assert.That(store.Load(2), Is.Null);
                Assert.That(JsonFile.TryRead<CareerSave>(path, out _), Is.False);
            }
            Assert.That(File.Exists(path), Is.True);
            Assert.That(File.Exists(path + ".corrupt"), Is.False);
            Assert.That(store.GetSlotState(2), Is.EqualTo(SlotState.Ok));
        }

        [Test]
        public void DateLikeBandName_RoundTripsUnchanged()
        {
            var store = new CareerStore(_dir);
            var save = MakeSave();
            save.BandName = "2024-01-01T00:00:00Z";
            save.Story.Summary = "2024-01-01T00:00:00Z";
            store.Save(save);
            var loaded = store.Load(2);
            Assert.That(loaded.BandName, Is.EqualTo("2024-01-01T00:00:00Z"));
            Assert.That(loaded.Story.Summary, Is.EqualTo("2024-01-01T00:00:00Z"));
            Assert.That(loaded.CreatedAt, Is.EqualTo(save.CreatedAt));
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
