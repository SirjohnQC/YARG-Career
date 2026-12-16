using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using YARG.Career.Model;
using YARG.Career.Persistence;
using YARG.Career.Setlist;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// "Pick your songs": a Garage Days setlist sheet listing every song the career could use, with tick
    /// boxes. Twelve rows are reused as the list scrolls, so a big library stays smooth. Back keeps the picks.
    /// </summary>
    public class SongPickerMenu : CareerMenuBase
    {
        private const int PageSize = 12;
        private const float RowHeight = 52f;
        private const float RowGap = 2f;
        private const float RowsTop = 196f;
        private const float WheelRows = 3;

        private PickerList _list;
        private Action<PickerList> _onClosed;
        private ListWindow _window = new ListWindow(PageSize);

        private readonly SetlistPreview _preview = new();
        private readonly GarageControl[] _rows = new GarageControl[PageSize];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[PageSize];
        private readonly UnityEngine.UI.Image[][] _dots = new UnityEngine.UI.Image[PageSize][];
        private static readonly Color DotFaint = new Color(GarageDays.Brown.r, GarageDays.Brown.g, GarageDays.Brown.b, 0.35f);

        private TextMeshProUGUI _counter;
        private TextMeshProUGUI _searchLine;
        private TextMeshProUGUI _empty;
        private bool _rebinding;

        /// <summary>Sets the songs to list and the current picks. Call before pushing the menu.</summary>
        public void SetContext(IReadOnlyList<ScoredSong> eligible, IEnumerable<string> picked, Action<PickerList> onClosed)
        {
            _list = new PickerList(eligible, picked);
            _onClosed = onClosed;
        }

        // The highlighted song plays its preview, so YARG's menu music is off here.
        protected override bool AllowsMusicPlayer => false;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, "<color=#A13B30>01</color> / THE SETLIST");

            var sheet = GarageDays.PaperSheet(transform, -0.8f);
            GarageDays.At(sheet, 60, 120, 1150, 870);

            var page = CareerMenus.NewRect("Page", transform);
            GarageDays.At(page, 60, 120, 1150, 870);

            var banner = GarageDays.TitleBanner(page, "PICK YOUR SONGS.");
            var bannerRect = (RectTransform) banner.transform.parent;
            GarageDays.At(bannerRect, -24, 36, 640, 112);
            bannerRect.localRotation = Quaternion.Euler(0, 0, 1.2f);

            _counter = GarageDays.Hand(page, "", 32, GarageDays.Red);
            _counter.alignment = TextAlignmentOptions.MidlineRight;
            GarageDays.At(_counter.rectTransform, 640, 60, 470, 60);
            _counter.rectTransform.localRotation = Quaternion.Euler(0, 0, 3f);

            _searchLine = GarageDays.Hand(page, "", 26, GarageDays.Brown);
            _searchLine.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(_searchLine.rectTransform, 70, 152, 1000, 38);

            // The rows' container takes the mouse wheel (a clear image under the rows catches it between them).
            var rows = CareerMenus.NewRect("Rows", page);
            GarageDays.At(rows, 40, RowsTop, 1070, PageSize * (RowHeight + RowGap));
            CareerMenus.NewImage("WheelCatcher", rows, Color.clear);
            GarageDays.Stretch((RectTransform) rows.GetChild(0));
            rows.gameObject.AddComponent<WheelCatcher>().OnWheel = OnWheel;

            for (int i = 0; i < PageSize; i++)
            {
                int index = i;
                var row = GarageControl.SetlistRow(rows, "Row" + i, out var label, out var stars);
                label.fontSize = 30;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                CareerMenus.Place((RectTransform) row.transform, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(30, -(i * (RowHeight + RowGap)) - RowHeight), new Vector2(-30, -(i * (RowHeight + RowGap))));
                row.OnConfirm = () => ToggleRow(index);
                _rows[i] = row;
                _labels[i] = label;
                // Five difficulty dots per row, made once and recoloured as the row is reused.
                var dots = GarageDays.Stars(stars, 0, 5, 28);
                dots.anchorMin = dots.anchorMax = new Vector2(1, 0.5f);
                dots.pivot = new Vector2(1, 0.5f);
                dots.anchoredPosition = Vector2.zero;
                _dots[i] = dots.GetComponentsInChildren<UnityEngine.UI.Image>(true);
                AddNavigatable(row, "");
            }

            _empty = GarageDays.Hand(rows, "", 30, GarageDays.Brown);
            _empty.alignment = TextAlignmentOptions.Center;
            GarageDays.At(_empty.rectTransform, 0, 120, 1070, 60);

            var hint = GarageDays.Hand(page, "Green: tick  ·  Yellow: search  ·  Blue: picked only  ·  Left/Right: page",
                24, GarageDays.Brown);
            hint.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(hint.rectTransform, 70, 810, 1000, 40);

            // The highlighted song, on a sticky note beside the sheet.
            var note = GarageDays.StickyNote(transform, 2.5f, out var noteText);
            GarageDays.At(note, 1320, 300, 460, 240);
            UseStatusViews(null, null, null, noteText);

            Group.SelectionChanged += (selected, _) => OnRowSelected();
        }

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            return new List<NavigationScheme.Entry>
            {
                NavigationScheme.Entry.NavigateSelect,
                new NavigationScheme.Entry(MenuAction.Up, "Menu.Common.Up", context => MoveBy(-1, context.IsRepeat)),
                new NavigationScheme.Entry(MenuAction.Down, "Menu.Common.Down", context => MoveBy(1, context.IsRepeat)),
                new NavigationScheme.Entry(MenuAction.Left, "Menu.Common.Previous", context => PageBy(-1, context.IsRepeat)),
                new NavigationScheme.Entry(MenuAction.Right, "Menu.Common.Next", context => PageBy(1, context.IsRepeat)),
                new NavigationScheme.Entry(MenuAction.Red, "Menu.Common.Back", Back),
                new NavigationScheme.Entry(MenuAction.Yellow, "Menu.MusicLibrary.Search", () => EditSearch().Forget()),
                new NavigationScheme.Entry(MenuAction.Blue, "Menu.Common.PickedOnly", TogglePickedOnly),
                new NavigationScheme.Entry(MenuAction.Orange, "Menu.Common.ReadNote",
                    () => CareerNotifier.Instance?.ReadLatest(), hide: true), // the card itself says "Orange: read"
            };
        }

        protected override void OnShown()
        {
            _preview.Stop(fade: false);
            _window = new ListWindow(PageSize);
            if (_list == null)
            {
                _list = new PickerList(Array.Empty<ScoredSong>(), null);
            }
            _window.SetCount(_list.Visible.Count);
            Rebind();
        }

        protected override void OnDisable()
        {
            _preview.Stop(fade: false);
            base.OnDisable();
        }

        protected override void Back()
        {
            if (Busy && !BackCancelsBusy)
            {
                return;
            }

            if (_list != null)
            {
                try
                {
                    PicksStore.Save(CareerRuntime.CareerDir, _list.AllPicked);
                }
                catch (Exception e)
                {
                    YargLogger.LogException(e, "Career: couldn't save the song picks");
                }
                _onClosed?.Invoke(_list);
            }
            TurnBack(Manager.PopMenu);
        }

        // ---- Input ----

        private void MoveBy(int delta, bool isRepeat)
        {
            if (Busy)
            {
                return;
            }
            if (_window.Move(delta))
            {
                if (!isRepeat)
                {
                    CareerSounds.Play(CareerSound.Tick);
                }
                Rebind();
            }
        }

        private void PageBy(int direction, bool isRepeat)
        {
            if (Busy)
            {
                return;
            }
            if (_window.Page(direction))
            {
                if (!isRepeat)
                {
                    CareerSounds.Play(CareerSound.Tick);
                }
                Rebind();
            }
        }

        private void OnWheel(float deltaY)
        {
            if (Busy || deltaY == 0f)
            {
                return;
            }
            _window.Scroll(-Math.Sign(deltaY) * (int) WheelRows);
            Rebind();
        }

        /// <summary>Green or a click on a row: tick or untick its song.</summary>
        private void ToggleRow(int row)
        {
            if (Busy || _list == null)
            {
                return;
            }
            int index = _window.Top + row;
            if (index < 0 || index >= _list.Visible.Count)
            {
                return;
            }

            // A click lands on a row that may not be the cursor yet.
            _window.Move(index - _window.Index);
            _list.Toggle(_list.Visible[index].Hash);
            _rows[row].Stamp();
            // Picked-only may have just removed the row.
            _window.SetCount(_list.Visible.Count);
            Rebind();
        }

        private void TogglePickedOnly()
        {
            if (Busy || _list == null)
            {
                return;
            }
            CareerSounds.Play(CareerSound.Select);
            _list.PickedOnly = !_list.PickedOnly;
            _window.SetCount(_list.Visible.Count);
            Rebind();
        }

        private async UniTaskVoid EditSearch()
        {
            if (Busy || _list == null)
            {
                return;
            }
            // YARG's text prompt ignores an empty entry, so Yellow on an active search clears it instead.
            if (_list.Search.Length > 0)
            {
                CareerSounds.Play(CareerSound.Select);
                _list.Search = "";
                _window.SetCount(_list.Visible.Count);
                Rebind();
                return;
            }

            Busy = true;
            _preview.Stop(fade: true);
            string text;
            try
            {
                text = await CareerDialogs.TextAsync("Search songs", Lifetime);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                Busy = false;
            }

            if (text != null)
            {
                _list.Search = text;
                _window.SetCount(_list.Visible.Count);
            }
            Rebind();
        }

        /// <summary>A mouse hover moved the selection: the cursor follows it (onto rows that hold a song).</summary>
        private void OnRowSelected()
        {
            if (_rebinding || _list == null || Group.SelectedIndex is not { } row)
            {
                return;
            }
            int index = _window.Top + row;
            if (index >= _list.Visible.Count || index == _window.Index)
            {
                return;
            }
            _window.Move(index - _window.Index);
            Rebind();
        }

        // ---- View ----

        /// <summary>Puts the window's songs on the twelve rows, selects the cursor's row and updates the header.</summary>
        private void Rebind()
        {
            if (_list == null)
            {
                return;
            }

            _rebinding = true;
            try
            {
                var visible = _list.Visible;
                for (int i = 0; i < PageSize; i++)
                {
                    int index = _window.Top + i;
                    bool has = index < visible.Count;
                    _rows[i].gameObject.SetActive(has);
                    if (!has)
                    {
                        continue;
                    }

                    var song = visible[index];
                    string box = _list.IsPicked(song.Hash) ? "<color=#A13B30>[x]</color>" : "[  ]";
                    _labels[i].text = $"{box} {song.Title} — {song.Artist}";
                    int lit = _list.Dots(song);
                    for (int d = 0; d < _dots[i].Length; d++)
                    {
                        _dots[i][d].color = d < lit ? GarageDays.Red : DotFaint;
                    }
                    SetDetails(_rows[i], Details(song));
                }

                if (_window.Index >= 0)
                {
                    SelectRow(_window.Index - _window.Top);
                }
            }
            finally
            {
                _rebinding = false;
            }

            _counter.text = _list.Counter();
            _searchLine.text = _list.SearchLine();
            _empty.text = _list.Visible.Count > 0 ? ""
                : _list.PickedOnly && _list.Search.Length == 0 ? "Nothing picked yet."
                : "No songs match.";

            PreviewCursor();
        }

        private void PreviewCursor()
        {
            if (Busy || !isActiveAndEnabled || _window.Index < 0 || _window.Index >= _list.Visible.Count)
            {
                _preview.Stop(fade: true);
                return;
            }
            _preview.Play(new TierSong { SongHash = _list.Visible[_window.Index].Hash });
        }

        private static string Details(ScoredSong song)
        {
            int minutes = (int) (song.LengthSeconds / 60);
            int seconds = (int) (song.LengthSeconds % 60);
            string year = string.IsNullOrEmpty(song.Year) ? "" : $"  ·  {song.Year}";
            return $"{song.Title}\n{song.Artist}{year}\n{minutes}:{seconds:00}";
        }

        /// <summary>Hands mouse-wheel events on the rows to the menu.</summary>
        private class WheelCatcher : MonoBehaviour, IScrollHandler
        {
            public Action<float> OnWheel;

            public void OnScroll(PointerEventData eventData)
            {
                OnWheel?.Invoke(eventData.scrollDelta.y);
            }
        }
    }
}
