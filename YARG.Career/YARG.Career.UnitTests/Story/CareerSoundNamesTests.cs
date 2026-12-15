using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class CareerSoundNamesTests
    {
        [Test]
        public void TryParseWin_Range()
        {
            Assert.That(CareerSoundNames.TryParseWin("venue1_2-3-stars", out int v, out int lo, out int hi), Is.True);
            Assert.That((v, lo, hi), Is.EqualTo((1, 2, 3)));
            Assert.That(CareerSoundNames.TryParseWin("venue1_4-5star", out v, out lo, out hi), Is.True);
            Assert.That((v, lo, hi), Is.EqualTo((1, 4, 5)));
        }

        [TestCase("venue2_1-star")]
        [TestCase("venue2_1star")]
        public void TryParseWin_Single(string name)
        {
            Assert.That(CareerSoundNames.TryParseWin(name, out int v, out int lo, out int hi), Is.True);
            Assert.That((v, lo, hi), Is.EqualTo((2, 1, 1)));
        }

        [Test]
        public void TryParseWin_CaseInsensitive()
        {
            Assert.That(CareerSoundNames.TryParseWin("Venue1_2-3-Stars", out _, out _, out _), Is.True);
        }

        [TestCase("venue0_1-star")]
        [TestCase("venue1_3-2-stars")]
        [TestCase("venue1_stars")]
        [TestCase("select")]
        [TestCase(null)]
        [TestCase("venue1_6-star")]
        public void TryParseWin_Rejects(string name)
        {
            Assert.That(CareerSoundNames.TryParseWin(name, out _, out _, out _), Is.False);
        }

        [Test]
        public void PickWin_GoldStarsCountAsFive()
        {
            var names = new[] { "venue1_2-3-stars", "venue1_4-5star" };
            Assert.That(CareerSoundNames.PickWin(names, 0, 6), Is.EqualTo("venue1_4-5star"));
        }

        [Test]
        public void PickWin_MatchesVenueAndStars()
        {
            var names = new[] { "venue1_2-3-stars", "venue1_4-5star" };
            Assert.That(CareerSoundNames.PickWin(names, 0, 3), Is.EqualTo("venue1_2-3-stars"));
            Assert.That(CareerSoundNames.PickWin(names, 0, 5), Is.EqualTo("venue1_4-5star"));
            Assert.That(CareerSoundNames.PickWin(names, 0, 1), Is.Null);
            Assert.That(CareerSoundNames.PickWin(names, 1, 4), Is.Null);
        }

        [Test]
        public void PickWin_NarrowestRangeWins()
        {
            Assert.That(CareerSoundNames.PickWin(new[] { "venue1_1-5-stars", "venue1_4-star" }, 0, 4),
                Is.EqualTo("venue1_4-star"));
            // Tie: ordinal-first name.
            Assert.That(CareerSoundNames.PickWin(new[] { "venue1_4-5star", "venue1_4-5-stars" }, 0, 4),
                Is.EqualTo("venue1_4-5-stars"));
        }

        [Test]
        public void PickWin_IgnoresUnparseable()
        {
            Assert.That(CareerSoundNames.PickWin(new[] { "select", "venue1_2-3-stars" }, 0, 2),
                Is.EqualTo("venue1_2-3-stars"));
        }

        private static AttemptRecord Attempt(string hash, bool passed) =>
            new AttemptRecord { SongHash = hash, Passed = passed };

        [Test]
        public void PickFail_FirstFail()
        {
            var history = new List<AttemptRecord> { Attempt("H", false) };
            Assert.That(CareerSoundNames.PickFail(history, "H", "male"), Is.EqualTo("ah_man_male"));
        }

        [Test]
        public void PickFail_Again()
        {
            var history = new List<AttemptRecord> { Attempt("H", false), Attempt("H", false) };
            Assert.That(CareerSoundNames.PickFail(history, "H", "male"), Is.EqualTo("ah_man_again_male"));
        }

        [Test]
        public void PickFail_OtherSongsAndPassesDontCount()
        {
            var history = new List<AttemptRecord>
            {
                Attempt("X", false), Attempt("H", true), Attempt("X", false), Attempt("H", false),
            };
            Assert.That(CareerSoundNames.PickFail(history, "H", "male"), Is.EqualTo("ah_man_male"));
        }

        [Test]
        public void PickFail_NullHistory()
        {
            Assert.That(CareerSoundNames.PickFail(null, "H", "male"), Is.EqualTo("ah_man_male"));
        }

        [TestCase(5, true, true)]
        [TestCase(6, true, true)]
        [TestCase(5, false, false)]
        [TestCase(4, true, false)]
        public void FiveStarHighScore_OnlyForFiveStarsAndAHighScore(int stars, bool highScore, bool expected)
        {
            Assert.That(CareerSoundNames.IsFiveStarHighScore(stars, highScore), Is.EqualTo(expected));
        }
    }
}
