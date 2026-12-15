using NUnit.Framework;
using YARG.Career.Setlist;

namespace YARG.Career.UnitTests.Setlist
{
    public class ListWindowTests
    {
        [Test]
        public void Window_EmptyList()
        {
            var w = new ListWindow(12);
            w.SetCount(0);
            Assert.That(w.Index, Is.EqualTo(-1));
            Assert.That(w.Move(1), Is.False);
            Assert.That(w.Page(1), Is.False);
            Assert.That(w.Index, Is.EqualTo(-1));
        }

        [Test]
        public void Move_PastWindowScrollsTop()
        {
            var w = new ListWindow(12);
            w.SetCount(30);
            for (int i = 0; i < 12; i++)
            {
                w.Move(1);
            }
            Assert.That(w.Index, Is.EqualTo(12));
            Assert.That(w.Top, Is.EqualTo(1));
        }

        [Test]
        public void Move_ClampsAtEnds()
        {
            var w = new ListWindow(12);
            w.SetCount(30);
            Assert.That(w.Move(-1), Is.False);
            Assert.That(w.Index, Is.EqualTo(0));
        }

        [Test]
        public void Page_ClampsAtEnd()
        {
            var w = new ListWindow(12);
            w.SetCount(30);
            w.Page(1);
            w.Page(1);
            w.Page(1);
            Assert.That(w.Index, Is.EqualTo(29));
            Assert.That(w.Top, Is.EqualTo(18));
        }

        [Test]
        public void SetCount_Smaller_ClampsIndexAndTop()
        {
            var w = new ListWindow(12);
            w.SetCount(30);
            w.Move(25);
            w.SetCount(5);
            Assert.That(w.Index, Is.EqualTo(4));
            Assert.That(w.Top, Is.EqualTo(0));
        }

        [Test]
        public void Scroll_IndexFollowsWindow()
        {
            var w = new ListWindow(12);
            w.SetCount(30);
            w.Scroll(5);
            Assert.That(w.Top, Is.EqualTo(5));
            Assert.That(w.Index, Is.EqualTo(5));
        }
    }
}
