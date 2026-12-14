using NUnit.Framework;
using YARG.Career.Model;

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
    }
}
