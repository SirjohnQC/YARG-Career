using Newtonsoft.Json.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class StorySchemaTests
    {
        private static List<string> Required(JToken? t) => ((JArray) t!).Select(x => (string) x!).ToList();

        private static void AssertCastItem(JToken? newCast)
        {
            var item = newCast!["items"]!;
            Assert.That(Required(item["required"]), Is.EquivalentTo(new[] { "name", "role", "description" }));
            foreach (var f in new[] { "name", "role", "description" })
            {
                Assert.That((string?) item["properties"]![f]!["type"], Is.EqualTo("string"));
            }
        }

        [Test]
        public void CareerIntro_RequiresTextNewCastBand()
        {
            var s = StorySchema.For(StoryBeatKind.CareerIntro);
            Assert.That((string?) s["type"], Is.EqualTo("object"));
            Assert.That(Required(s["required"]), Is.EquivalentTo(new[] { "text", "newCast", "band" }));
            Assert.That((int) s["properties"]!["newCast"]!["minItems"]!, Is.EqualTo(1)); // the rival; the manager is fixed
            AssertCastItem(s["properties"]!["newCast"]);
            var band = s["properties"]!["band"]!;
            Assert.That(Required(band["required"]), Is.EquivalentTo(new[] { "origin", "members" }));
            Assert.That((string?) band["properties"]!["origin"]!["type"], Is.EqualTo("string"));
            Assert.That((string?) band["properties"]!["members"]!["type"], Is.EqualTo("object"));
            Assert.That((string?) band["properties"]!["members"]!["additionalProperties"]!["type"], Is.EqualTo("string"));
        }

        [TestCase(StoryBeatKind.TierIntro)]
        [TestCase(StoryBeatKind.SongReaction)]
        [TestCase(StoryBeatKind.EncoreIntro)]
        public void OtherBeats_OnlyTextRequired_NewCastOptional(StoryBeatKind kind)
        {
            var s = StorySchema.For(kind);
            Assert.That(Required(s["required"]), Is.EquivalentTo(new[] { "text" }));
            Assert.That((string?) s["properties"]!["text"]!["type"], Is.EqualTo("string"));
            AssertCastItem(s["properties"]!["newCast"]);
            Assert.That(s["properties"]!["summary"], Is.Null);
            Assert.That(s["properties"]!["band"], Is.Null);
        }

        [Test]
        public void TierOutro_RequiresTextAndSummary()
        {
            var s = StorySchema.For(StoryBeatKind.TierOutro);
            Assert.That(Required(s["required"]), Is.EquivalentTo(new[] { "text", "summary" }));
            Assert.That((string?) s["properties"]!["summary"]!["type"], Is.EqualTo("string"));
            AssertCastItem(s["properties"]!["newCast"]);
            Assert.That(s["properties"]!["band"], Is.Null);
        }

        [Test]
        public void ManagerMoments_UseTierIntroSchema()
        {
            string intro = StorySchema.For(StoryBeatKind.TierIntro).ToString();
            Assert.That(StorySchema.For(StoryBeatKind.ManagerWall).ToString(), Is.EqualTo(intro));
            Assert.That(StorySchema.For(StoryBeatKind.ManagerCallback).ToString(), Is.EqualTo(intro));
        }
    }
}
