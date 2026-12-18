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

        [Test]
        public void TryParseWin_AnyVenueAndTakes()
        {
            Assert.That(CareerSoundNames.TryParseWin("any_2-4-stars_3", out int v, out int lo, out int hi), Is.True);
            Assert.That((v, lo, hi), Is.EqualTo((0, 2, 4)));
            Assert.That(CareerSoundNames.TryParseWin("any_5-stars", out v, out lo, out hi), Is.True);
            Assert.That((v, lo, hi), Is.EqualTo((0, 5, 5)));
            Assert.That(CareerSoundNames.TryParseWin("venue2_1-star_12", out v, out lo, out hi), Is.True);
            Assert.That((v, lo, hi), Is.EqualTo((2, 1, 1)));
            Assert.That(CareerSoundNames.TryParseWin("any_stars", out _, out _, out _), Is.False);
        }

        [Test]
        public void PickWin_AnyVenuePlaysEverywhere()
        {
            var names = new[] { "any_1-star_1", "any_2-4-stars_1", "any_5-stars_1" };
            Assert.That(CareerSoundNames.PickWin(names, 0, 1), Is.EqualTo("any_1-star_1"));
            Assert.That(CareerSoundNames.PickWin(names, 3, 3), Is.EqualTo("any_2-4-stars_1"));
            Assert.That(CareerSoundNames.PickWin(names, 7, 6), Is.EqualTo("any_5-stars_1"));
            Assert.That(CareerSoundNames.PickWin(names, 0, 0), Is.Null);
        }

        [Test]
        public void PickWin_VenueLineBeatsAnyVenue()
        {
            var names = new[] { "any_2-4-stars_1", "venue2_1-5-stars" };
            Assert.That(CareerSoundNames.PickWin(names, 1, 3), Is.EqualTo("venue2_1-5-stars"));
            Assert.That(CareerSoundNames.PickWin(names, 0, 3), Is.EqualTo("any_2-4-stars_1"));
        }

        [Test]
        public void PickWin_RandomTakeAmongEqualMatches()
        {
            var names = new[] { "any_2-4-stars_1", "any_2-4-stars_2", "any_2-4-stars_3", "any_1-5-stars" };
            var seen = new HashSet<string>();
            var rng = new System.Random(7);
            for (int i = 0; i < 200; i++)
            {
                seen.Add(CareerSoundNames.PickWin(names, 0, 3, rng));
            }
            Assert.That(seen, Is.EquivalentTo(new[] { "any_2-4-stars_1", "any_2-4-stars_2", "any_2-4-stars_3" }));
        }

        [Test]
        public void TryParseWin_VoiceTag()
        {
            Assert.That(CareerSoundNames.TryParseWin("any_2-4-stars_3_female", out int v, out int lo, out int hi,
                out string voice), Is.True);
            Assert.That((v, lo, hi, voice), Is.EqualTo((0, 2, 4, "female")));
            Assert.That(CareerSoundNames.TryParseWin("venue1_5-stars", out _, out _, out _, out voice), Is.True);
            Assert.That(voice, Is.Null);
        }

        [Test]
        public void PickWin_OnlyThisVoice()
        {
            var names = new[] { "any_5-stars_1_male", "any_5-stars_1_female", "any_5-stars_2_female" };
            var rng = new System.Random(3);
            for (int i = 0; i < 50; i++)
            {
                Assert.That(CareerSoundNames.PickWin(names, 0, 5, rng, "female"), Does.EndWith("_female"));
                Assert.That(CareerSoundNames.PickWin(names, 0, 5, rng, "male"), Is.EqualTo("any_5-stars_1_male"));
            }
        }

        [Test]
        public void PickWin_UntaggedLinesFitAnyVoice()
        {
            Assert.That(CareerSoundNames.PickWin(new[] { "venue1_1-5-stars" }, 0, 3, null, "female"),
                Is.EqualTo("venue1_1-5-stars"));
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
