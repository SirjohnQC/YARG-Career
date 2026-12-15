using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YARG.Career.Setlist;

namespace YARG.Career.UnitTests.Setlist
{
    public class PickerListTests
    {
        private static ScoredSong S(string hash, string artist = "A", string title = null, double score = 0, double len = 200) =>
            new ScoredSong { Hash = hash, Artist = artist, Title = title ?? hash, Score = score, LengthSeconds = len };

        private static List<ScoredSong> Many(int n) =>
            Enumerable.Range(0, n).Select(i => S("h" + i, "Artist", "Song " + i.ToString("D2"), i)).ToList();

        [Test]
        public void Visible_SortedByArtistThenTitle()
        {
            var list = new PickerList(new[] { S("1", "b", "x"), S("2", "A", "z"), S("3", "a", "y") }, null);
            Assert.That(list.Visible.Select(s => s.Artist + s.Title), Is.EqualTo(new[] { "ay", "Az", "bx" }));
        }

        [Test]
        public void Visible_DropsLongSongs()
        {
            var list = new PickerList(new[] { S("ok"), S("long", len: 601) }, null);
            Assert.That(list.Visible.Select(s => s.Hash), Is.EqualTo(new[] { "ok" }));
        }

        [Test]
        public void Search_MatchesTitleOrArtistCaseInsensitive()
        {
            var list = new PickerList(new[] { S("1", "Led Zeppelin", "Kashmir"), S("2", "Queen", "Bohemian") }, null);
            list.Search = "  ZEP ";
            Assert.That(list.Visible.Select(s => s.Hash), Is.EqualTo(new[] { "1" }));
            list.Search = "bohem";
            Assert.That(list.Visible.Select(s => s.Hash), Is.EqualTo(new[] { "2" }));
            list.Search = "";
            Assert.That(list.Visible.Count, Is.EqualTo(2));
        }

        [Test]
        public void Search_NoMatch_Empty()
        {
            var list = new PickerList(Many(5), null) { Search = "nothing like this" };
            Assert.That(list.Visible, Is.Empty);
        }

        [Test]
        public void PickedOnly_ShowsOnlyPicked()
        {
            var list = new PickerList(Many(5), new[] { "h1", "h3" }) { PickedOnly = true };
            Assert.That(list.Visible.Select(s => s.Hash), Is.EqualTo(new[] { "h1", "h3" }));
        }

        [Test]
        public void PickedOnly_UntickRemovesAndCursorClamps()
        {
            var list = new PickerList(Many(5), new[] { "h0", "h1", "h2" }) { PickedOnly = true };
            var window = new ListWindow(12);
            window.SetCount(list.Visible.Count);
            window.Move(2);
            Assert.That(window.Index, Is.EqualTo(2));

            list.Toggle(list.Visible[2].Hash);
            window.SetCount(list.Visible.Count);

            Assert.That(list.Visible.Count, Is.EqualTo(2));
            Assert.That(window.Index, Is.EqualTo(1));
        }

        [Test]
        public void PickedCount_IgnoresUneligibleButKeepsThem()
        {
            var list = new PickerList(new[] { S("h1") }, new[] { "h1", "gone" });
            Assert.That(list.PickedEligibleCount, Is.EqualTo(1));
            Assert.That(list.AllPicked, Does.Contain("gone"));
        }

        [Test]
        public void Toggle_AddsThenRemoves()
        {
            var list = new PickerList(Many(3), null);
            list.Toggle("h1");
            Assert.That(list.IsPicked("h1"), Is.True);
            Assert.That(list.PickedEligibleCount, Is.EqualTo(1));
            list.Toggle("h1");
            Assert.That(list.IsPicked("h1"), Is.False);
            Assert.That(list.PickedEligibleCount, Is.EqualTo(0));
        }

        [Test]
        public void Dots_ByQuintile()
        {
            var songs = Many(10);
            var list = new PickerList(songs, null);
            Assert.That(list.Dots(songs[0]), Is.EqualTo(1));
            Assert.That(list.Dots(songs[2]), Is.EqualTo(2));
            Assert.That(list.Dots(songs[9]), Is.EqualTo(5));

            var one = S("only");
            Assert.That(new PickerList(new[] { one }, null).Dots(one), Is.EqualTo(1));
        }

        [Test]
        public void Counter_Texts()
        {
            Assert.That(PickerList.Counter(12), Is.EqualTo("12 picked · need 15"));
            Assert.That(PickerList.Counter(15), Is.EqualTo("15 picked · 3 venues"));
            Assert.That(PickerList.Counter(40), Is.EqualTo("40 picked · 8 venues"));
            Assert.That(PickerList.Counter(41), Is.EqualTo("41 picked · 8 venues · extras used for rerolls"));
        }

        [Test]
        public void SearchLine_TellsHowToClear()
        {
            var list = new PickerList(Many(3), null);
            Assert.That(list.SearchLine(), Is.EqualTo(""));
            list.Search = "zep";
            Assert.That(list.SearchLine(), Is.EqualTo("search: \"zep\"  (Yellow clears)"));
            list.PickedOnly = true;
            Assert.That(list.SearchLine(), Is.EqualTo("search: \"zep\"  (Yellow clears)  ·  picked only"));
            list.Search = "";
            Assert.That(list.SearchLine(), Is.EqualTo("picked only"));
        }
    }
}
