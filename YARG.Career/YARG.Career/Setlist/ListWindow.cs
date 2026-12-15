using System;

namespace YARG.Career.Setlist
{
    /// <summary>
    /// A cursor plus a fixed-size window over a list, for a list page that reuses its rows.
    /// Invariant while Count > 0: Top &lt;= Index &lt; Top + PageSize. Index is -1 when empty.
    /// </summary>
    public class ListWindow
    {
        public ListWindow(int pageSize)
        {
            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize));
            }
            PageSize = pageSize;
            Index = -1;
        }

        public int PageSize { get; }
        public int Count { get; private set; }
        public int Index { get; private set; }
        public int Top { get; private set; }

        private int MaxTop => Math.Max(0, Count - PageSize);

        public void SetCount(int count)
        {
            Count = Math.Max(0, count);
            if (Count == 0)
            {
                Index = -1;
                Top = 0;
                return;
            }

            Index = Math.Min(Math.Max(Index, 0), Count - 1);
            Top = Math.Min(Math.Max(Top, 0), MaxTop);
            Follow();
        }

        public bool Move(int delta)
        {
            if (Count == 0)
            {
                return false;
            }

            int old = Index;
            Index = Math.Min(Math.Max(Index + delta, 0), Count - 1);
            Follow();
            return Index != old;
        }

        public bool Page(int direction) => Move(Math.Sign(direction) * PageSize);

        public void Scroll(int rows)
        {
            if (Count == 0)
            {
                return;
            }

            Top = Math.Min(Math.Max(Top + rows, 0), MaxTop);
            Index = Math.Min(Math.Max(Index, Top), Top + PageSize - 1);
        }

        private void Follow()
        {
            if (Index < Top)
            {
                Top = Index;
            }
            else if (Index >= Top + PageSize)
            {
                Top = Index - PageSize + 1;
            }
        }
    }
}
