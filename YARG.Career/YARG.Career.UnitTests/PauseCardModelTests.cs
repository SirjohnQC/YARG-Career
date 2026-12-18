using System.Collections.Generic;
using NUnit.Framework;
using YARG.Career.Gig;
using YARG.Career.Model;

namespace YARG.Career.UnitTests
{
    public class PauseCardModelTests
    {
        private static TierSong Song(string hash) => new TierSong { SongHash = hash, Title = hash };

        private static (CareerSave save, List<TierSong> songs) Garage()
        {
            var songs = new List<TierSong> { Song("a"), Song("b"), Song("c"), Song("d"), Song("e") };
            var save = new CareerSave();
            save.Tiers.Add(new CareerTier { Name = "The Garage", Songs = songs, Encore = Song("x") });
            return (save, songs);
        }

        [Test]
        public void Heading_RegularSong_ShowsVenueAndPosition()
        {
            var (save, songs) = Garage();
            Assert.That(PauseCardModel.Heading(save, 0, songs[1], false), Is.EqualTo("THE GARAGE · SONG 2 OF 5"));
        }

        [Test]
        public void Heading_MatchesByHashWhenNotSameInstance()
        {
            var (save, _) = Garage();
            Assert.That(PauseCardModel.Heading(save, 0, Song("b"), false), Is.EqualTo("THE GARAGE · SONG 2 OF 5"));
        }

        [Test]
        public void Heading_Encore_ShowsEncore()
        {
            var (save, _) = Garage();
            Assert.That(PauseCardModel.Heading(save, 0, Song("x"), true), Is.EqualTo("THE GARAGE · ENCORE"));
        }

        [Test]
        public void Heading_SongNotInTier_ShowsVenueOnly()
        {
            var (save, _) = Garage();
            Assert.That(PauseCardModel.Heading(save, 0, Song("zzz"), false), Is.EqualTo("THE GARAGE"));
        }

        [Test]
        public void Heading_BadTierIndex_ReturnsEmpty()
        {
            var (save, songs) = Garage();
            Assert.That(PauseCardModel.Heading(save, 9, songs[0], false), Is.EqualTo(""));
            Assert.That(PauseCardModel.Heading(null, 0, songs[0], false), Is.EqualTo(""));
        }

        [Test]
        public void Choices_Pause_HasFourInOrder()
        {
            Assert.That(PauseCardModel.Choices(false), Is.EqualTo(new[]
                { PauseChoice.Resume, PauseChoice.Retry, PauseChoice.SaveReplay, PauseChoice.BackToVenue }));
            Assert.That(PauseCardModel.Label(PauseChoice.SaveReplay), Is.EqualTo("Save replay"));
            Assert.That(PauseCardModel.Label(PauseChoice.BackToVenue), Is.EqualTo("Back to venue"));
        }

        [Test]
        public void Choices_Failed_RetryThenBack()
        {
            Assert.That(PauseCardModel.Choices(true), Is.EqualTo(new[] { PauseChoice.Retry, PauseChoice.BackToVenue }));
        }

        [Test]
        public void Move_HeldStopsAtEnds()
        {
            Assert.That(PauseCardModel.Move(0, -1, 4, held: true), Is.EqualTo(0));
            Assert.That(PauseCardModel.Move(3, 1, 4, held: true), Is.EqualTo(3));
            Assert.That(PauseCardModel.Move(1, 1, 4, held: true), Is.EqualTo(2));
        }

        [Test]
        public void Move_Wraps()
        {
            Assert.That(PauseCardModel.Move(0, -1, 4), Is.EqualTo(3));
            Assert.That(PauseCardModel.Move(3, 1, 4), Is.EqualTo(0));
            Assert.That(PauseCardModel.Move(1, 1, 4), Is.EqualTo(2));
            Assert.That(PauseCardModel.Move(0, 1, 0), Is.EqualTo(0));
        }
    }
}
