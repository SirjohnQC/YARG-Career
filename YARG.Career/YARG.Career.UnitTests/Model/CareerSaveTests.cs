using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Persistence;

namespace YARG.Career.UnitTests.Model
{
    public class CareerSaveTests
    {
        [Test]
        public void NewSave_HasVersion1_AndEmptyCollections()
        {
            var save = new CareerSave();
            Assert.That(save.Version, Is.EqualTo(1));
            Assert.That(save.Cash, Is.EqualTo(0));
            Assert.That(save.Inventory, Is.Not.Null.And.Empty);
            Assert.That(save.Tiers, Is.Not.Null.And.Empty);
            Assert.That(save.Story.History, Is.Not.Null.And.Empty);
            Assert.That(save.Story.Beats, Is.Not.Null.And.Empty);
            Assert.That(save.Story.Cast, Is.Not.Null.And.Empty);
        }

        [Test]
        public void CurrentTierIndex_IsLastUnlocked()
        {
            var save = new CareerSave();
            save.Tiers.Add(new CareerTier { Unlocked = true });
            save.Tiers.Add(new CareerTier { Unlocked = true });
            save.Tiers.Add(new CareerTier { Unlocked = false });
            Assert.That(save.CurrentTierIndex, Is.EqualTo(1));
        }

        [Test]
        public void OldSave_VoiceIsMale()
        {
            const string json = "{\"Version\":1,\"Slot\":1,\"BandName\":\"Old\",\"Seed\":7,\"Tiers\":[]}";
            var save = JsonConvert.DeserializeObject<CareerSave>(json, JsonFile.Settings);
            Assert.That(save.Voice, Is.EqualTo(CareerVoice.Male));
        }

        [Test]
        public void Voice_RoundTrips()
        {
            var save = new CareerSave { Voice = CareerVoice.Female };
            string json = JsonConvert.SerializeObject(save, JsonFile.Settings);
            Assert.That(JsonConvert.DeserializeObject<CareerSave>(json, JsonFile.Settings).Voice,
                Is.EqualTo(CareerVoice.Female));
        }

        [TestCase(null, "male")]
        [TestCase("", "male")]
        [TestCase("Female", "female")]
        [TestCase("robot", "male")]
        public void CareerVoice_Normalize(string input, string expected)
        {
            Assert.That(CareerVoice.Normalize(input), Is.EqualTo(expected));
        }

        [Test]
        public void OldSave_LoadsWithNullPool()
        {
            const string json = "{\"Version\":1,\"Slot\":1,\"BandName\":\"Old\",\"Seed\":7,\"Tiers\":[]}";
            var save = JsonConvert.DeserializeObject<CareerSave>(json, JsonFile.Settings);
            Assert.That(save.SongPool, Is.Null);
        }

        [Test]
        public void SongPool_RoundTrips()
        {
            var save = new CareerSave { SongPool = new List<string> { "h1", "h2" } };
            string json = JsonConvert.SerializeObject(save, JsonFile.Settings);
            var back = JsonConvert.DeserializeObject<CareerSave>(json, JsonFile.Settings);
            Assert.That(back.SongPool, Is.EqualTo(new[] { "h1", "h2" }));
        }
    }
}
