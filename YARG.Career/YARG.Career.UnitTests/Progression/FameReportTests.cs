using System;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Progression;

namespace YARG.Career.UnitTests.Progression
{
    public class FameReportTests
    {
        private static void Pass(TierSong s, float stars)
        {
            s.Passed = true;
            s.BestStars = (int) stars;
            s.BestExactStars = stars;
        }

        [Test]
        public void FameReport_NewCareer_ListsUnplayedAtFullRoom()
        {
            var save = FameTests.MakeSave(3);
            var venues = FameReport.Venues(save);
            Assert.That(venues, Has.Count.EqualTo(1));
            Assert.That(venues[0].Songs, Has.Count.EqualTo(save.Tiers[0].Songs.Count), "encore still locked");
            Assert.That(venues[0].Songs.All(l => l.Fame == 0), Is.True);
            Assert.That(venues[0].Subtotal, Is.EqualTo(0));
            Assert.That(venues[0].Venue, Is.EqualTo("Venue 0"));

            var more = FameReport.WhereToGetMore(save);
            Assert.That(more, Has.Count.EqualTo(Math.Min(6, save.Tiers[0].Songs.Count)));
            Assert.That(more.All(l => l.Room == 100), Is.True);
        }

        [Test]
        public void Venues_SkipLockedEncoreAndVenue()
        {
            var save = FameTests.MakeSave(3);
            for (int s = 0; s < 4; s++) Pass(save.Tiers[0].Songs[s], 3f);
            var before = FameReport.Venues(save);
            Assert.That(before, Has.Count.EqualTo(1));
            Assert.That(before[0].Songs.Any(l => l.IsEncore), Is.False);

            Pass(save.Tiers[0].Songs[4], 3f);
            var after = FameReport.Venues(save);
            Assert.That(after, Has.Count.EqualTo(1), "venue 1 still locked");
            var encore = after[0].Songs.Last();
            Assert.That(encore.IsEncore, Is.True);
            Assert.That(encore.Slot, Is.EqualTo(-1));
            Assert.That(encore.Song, Is.SameAs(save.Tiers[0].Encore));
        }

        [Test]
        public void Venues_SubtotalSumsSongs()
        {
            var save = FameTests.MakeSave(2);
            Pass(save.Tiers[0].Songs[0], 4f);
            Pass(save.Tiers[0].Songs[1], 4f);
            Assert.That(FameReport.Venues(save)[0].Subtotal, Is.EqualTo(102));
        }

        [Test]
        public void Venues_RerolledSongShowsZero()
        {
            var save = FameTests.MakeSave(2);
            var song = save.Tiers[0].Songs[2];
            Pass(song, 4f);
            song.Passed = false;
            song.Rerolled = true;
            song.BestStars = 0;
            song.BestExactStars = 0;
            var line = FameReport.Venues(save)[0].Songs.Single(l => l.Song == song);
            Assert.That(line.Fame, Is.EqualTo(0));
            Assert.That(line.Room, Is.EqualTo(100));
        }

        [Test]
        public void WhereToGetMore_RanksByRoomThenOrder()
        {
            var save = FameTests.MakeSave(2);
            Pass(save.Tiers[0].Songs[0], 4f); // room 49
            Pass(save.Tiers[0].Songs[1], 2f); // room 94
            var more = FameReport.WhereToGetMore(save);
            Assert.That(more.Select(l => l.Slot), Is.EqualTo(new[] { 2, 3, 4, 1, 0 }));
            Assert.That(more.Select(l => l.Room), Is.EqualTo(new[] { 100, 100, 100, 94, 49 }));
            Assert.That(FameReport.WhereToGetMore(save, 2).Select(l => l.Slot), Is.EqualTo(new[] { 2, 3 }));
        }

        [Test]
        public void WhereToGetMore_AllMaxed_IsEmpty()
        {
            var save = FameTests.MakeSave(2);
            foreach (var s in save.Tiers[0].Songs) Pass(s, 5f);
            Pass(save.Tiers[0].Encore, 5f);
            Assert.That(FameReport.WhereToGetMore(save), Is.Empty);
            Assert.That(FameReport.ManagerTip(save), Is.EqualTo("Keep the crowds coming."));
        }

        [Test]
        public void ManagerTip_NamesTopSongAndWaitingVenue()
        {
            var save = FameTests.MakeSave(3);
            foreach (var s in save.Tiers[0].Songs) Pass(s, 2f);
            Pass(save.Tiers[0].Encore, 2f);
            Assume.That(Fame.WaitingTier(save), Is.EqualTo(1));
            var top = FameReport.WhereToGetMore(save)[0];
            var tip = FameReport.ManagerTip(save);
            Assert.That(tip, Does.Contain(top.Song.Title));
            Assert.That(tip, Does.Contain(save.Tiers[1].Name));
        }

        [Test]
        public void MissingPackSpot_IsNeverSuggestedToReplay()
        {
            var save = FameTests.MakeSave(3);
            var missing = save.Tiers[0].Songs[0];
            missing.SongHash = "";
            missing.Title = "Missing Song";
            for (int s = 1; s < 5; s++) Pass(save.Tiers[0].Songs[s], 2f);
            Pass(save.Tiers[0].Encore, 2f);
            Assume.That(missing.IsInstalled, Is.False);
            Assume.That(Fame.WaitingTier(save), Is.EqualTo(1));

            Assert.That(FameReport.WhereToGetMore(save).Select(l => l.Song), Does.Not.Contain(missing));
            Assert.That(FameReport.WhereToGetMore(save, 1)[0].Song, Is.Not.SameAs(missing));
            Assert.That(FameReport.ManagerTip(save), Does.Not.Contain("Missing Song"));
        }
    }
}
