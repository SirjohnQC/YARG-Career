using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class ManagerMoodsTests
    {
        private static AttemptRecord Pass(int stars) => new AttemptRecord { Passed = true, Stars = stars };

        [TestCase(6, ManagerMood.Thrilled)]
        [TestCase(5, ManagerMood.Thrilled)]
        [TestCase(4, ManagerMood.Happy)]
        [TestCase(3, ManagerMood.Smug)]
        [TestCase(2, ManagerMood.Unimpressed)]
        [TestCase(0, ManagerMood.Unimpressed)]
        public void SongReaction_FollowsStars(int stars, ManagerMood expected)
        {
            Assert.That(ManagerMoods.For(StoryBeatKind.SongReaction, Pass(stars)), Is.EqualTo(expected));
        }

        [Test]
        public void SongReaction_FailIsAngry()
        {
            Assert.That(ManagerMoods.For(StoryBeatKind.SongReaction, new AttemptRecord { Passed = false, Stars = 3 }),
                Is.EqualTo(ManagerMood.Angry));
        }

        [Test]
        public void SongReaction_NoAttemptIsSmug()
        {
            Assert.That(ManagerMoods.For(StoryBeatKind.SongReaction, null), Is.EqualTo(ManagerMood.Smug));
        }

        [TestCase(StoryBeatKind.CareerIntro, ManagerMood.Smug)]
        [TestCase(StoryBeatKind.TierIntro, ManagerMood.Smug)]
        [TestCase(StoryBeatKind.EncoreIntro, ManagerMood.Happy)]
        [TestCase(StoryBeatKind.TierOutro, ManagerMood.Happy)]
        [TestCase(StoryBeatKind.ManagerWall, ManagerMood.Unimpressed)]
        [TestCase(StoryBeatKind.ManagerCallback, ManagerMood.Thrilled)]
        public void OtherBeats(StoryBeatKind kind, ManagerMood expected)
        {
            Assert.That(ManagerMoods.For(kind, null), Is.EqualTo(expected));
        }

        [Test]
        public void SpriteName_IsLowercaseMood()
        {
            Assert.That(ManagerMoods.SpriteName(ManagerMood.Unimpressed), Is.EqualTo("manager_unimpressed"));
        }
    }
}
