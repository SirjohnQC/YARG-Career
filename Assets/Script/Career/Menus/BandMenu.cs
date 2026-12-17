using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Career.Setlist;
using YARG.Career.Story;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The Band tab: on the left the band (name, origin, members); on the right the manager's past notes, newest
    /// first, a page at a time. Green on a note reopens it in the zine pop-up.
    /// </summary>
    public class BandMenu : CareerMenuBase
    {
        private const int PageSize = 7;
        private const float RowHeight = 80f;
        private const float RowGap = 4f;
        private const float RowsTop = 120f;
        private const int WheelRows = 3;

        protected override CareerTab? Tab => CareerTab.Band;

        private CareerSave _save;
        private int _beatCount = -1;
        private IReadOnlyList<BandLogEntry> _messages = Array.Empty<BandLogEntry>();
        private ListWindow _window = new ListWindow(PageSize);

        private readonly GarageControl[] _rows = new GarageControl[PageSize];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[PageSize];

        private TextMeshProUGUI _bandName;
        private TextMeshProUGUI _origin;
        private TextMeshProUGUI _members;
        private TextMeshProUGUI _empty;
        private TextMeshProUGUI _pageLine;
        private TextMeshProUGUI _hint;
        private bool _rebinding;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, CareerTabs.Chapter(CareerTab.Band));

            // Left sheet: the band.
            var left = GarageDays.PaperSheet(transform, -0.6f);
            GarageDays.At(left, 70, 170, 700, 820);
            _bandName = GarageDays.TitleBanner(left, "");
            GarageDays.At((RectTransform) _bandName.transform.parent, -24, 30, 620, 104);
            _bandName.enableAutoSizing = true;
            _bandName.fontSizeMin = 40;
            _bandName.fontSizeMax = 84;

            _origin = GarageDays.Hand(left, "", 32, GarageDays.Brown);
            _origin.alignment = TextAlignmentOptions.TopLeft;
            _origin.textWrappingMode = TextWrappingModes.Normal;
            _origin.overflowMode = TextOverflowModes.Truncate;
            GarageDays.At(_origin.rectTransform, 44, 160, 620, 90);

            _members = GarageDays.Text("Members", left, GarageDays.TypeFont, 32, GarageDays.DarkText);
            _members.alignment = TextAlignmentOptions.TopLeft;
            _members.textWrappingMode = TextWrappingModes.Normal;
            _members.overflowMode = TextOverflowModes.Truncate;
            _members.enableAutoSizing = true;
            _members.fontSizeMin = 22;
            _members.fontSizeMax = 32;
            _members.lineSpacing = 20;
            GarageDays.At(_members.rectTransform, 44, 270, 620, 360);

            // What the band page will hold later.
            var note = GarageDays.StickyNote(transform, -2.5f, out var noteText);
            noteText.text = "Coming soon: logo, guitar, lane";
            GarageDays.At(note, 330, 820, 400, 140);

            // Right sheet: the manager's notes.
            var right = GarageDays.PaperSheet(transform, 0.8f);
            GarageDays.At(right, 830, 170, 1020, 800);
            var tape = GarageDays.Tape(right, -4f);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1);
            tape.anchoredPosition = new Vector2(0, 6);

            // An unrotated page on top of the sheet for the rows, so clicks and hover line up with what's drawn.
            var page = CareerMenus.NewRect("Page", transform);
            GarageDays.At(page, 830, 170, 1020, 800);

            var heading = GarageDays.Text("Heading", page, GarageDays.TitleFont, 56, GarageDays.DarkText);
            heading.text = "FROM THE MANAGER";
            heading.fontStyle = FontStyles.Italic;
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(heading.rectTransform, 44, 34, 600, 72);

            _pageLine = GarageDays.Hand(page, "", 28, GarageDays.Red);
            _pageLine.alignment = TextAlignmentOptions.MidlineRight;
            GarageDays.At(_pageLine.rectTransform, 640, 40, 340, 60);
            _pageLine.rectTransform.localRotation = Quaternion.Euler(0, 0, 3f);

            // The rows' container takes the mouse wheel (a clear image under the rows catches it between them).
            var rows = CareerMenus.NewRect("Rows", page);
            GarageDays.At(rows, 30, RowsTop, 960, PageSize * (RowHeight + RowGap));
            var catcher = CareerMenus.NewImage("WheelCatcher", rows, Color.clear);
            GarageDays.Stretch(catcher.rectTransform);
            rows.gameObject.AddComponent<WheelCatcher>().OnWheel = OnWheel;

            for (int i = 0; i < PageSize; i++)
            {
                int index = i;
                var row = GarageControl.SetlistRow(rows, "Row" + i, out var label, out _);
                label.fontSize = 30;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.lineSpacing = -14;
                GarageDays.Stretch(label.rectTransform, 12, 0, 12, 0);
                CareerMenus.Place((RectTransform) row.transform, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(14, -(i * (RowHeight + RowGap)) - RowHeight), new Vector2(-14, -(i * (RowHeight + RowGap))));
                row.OnConfirm = () => OpenRow(index);
                _rows[i] = row;
                _labels[i] = label;
                AddNavigatable(row, "");
            }

            _empty = GarageDays.Hand(page, "No word from the manager yet.", 40, GarageDays.Red);
            _empty.alignment = TextAlignmentOptions.Center;
            _empty.textWrappingMode = TextWrappingModes.Normal;
            GarageDays.At(_empty.rectTransform, 60, 300, 900, 160);
            _empty.gameObject.SetActive(false);

            _hint = GarageDays.Hand(page, "Green: read again  ·  Left/Right: page", 24, GarageDays.Brown);
            _hint.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(_hint.rectTransform, 60, 728, 900, 40);

            UseStatusViews(null, null, null, null);
            Group.SelectionChanged += (selected, _) => OnRowSelected();
        }

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            // The base's Up/Down step the navigation group; here the rows are reused, so the window moves instead.
            var entries = base.BuildScheme();
            entries.RemoveAll(e => e.Action == MenuAction.Up || e.Action == MenuAction.Down);
            entries.Add(new NavigationScheme.Entry(MenuAction.Up, "Menu.Common.Up", context => MoveBy(-1, context.IsRepeat)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Down, "Menu.Common.Down", context => MoveBy(1, context.IsRepeat)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Left, "Menu.Common.Previous", context => PageBy(-1, context.IsRepeat)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Right, "Menu.Common.Next", context => PageBy(1, context.IsRepeat)));
            return entries;
        }

        protected override void OnShown()
        {
            _save = CareerMenus.TabSave;
            _window = new ListWindow(PageSize);
            ShowBand();
            if (_save?.Story != null)
            {
                RebuildMessages();
            }
            else
            {
                _beatCount = -1;
                _messages = Array.Empty<BandLogEntry>();
                _window.SetCount(0);
                Rebind();
            }
        }

        protected override void Update()
        {
            base.Update();
            // A manager note can land while this tab is open: rebuild the list when the story grows.
            if (_save?.Story != null && !Busy && _save.Story.Beats.Count != _beatCount)
            {
                RebuildMessages();
            }
        }

        private void RebuildMessages()
        {
            _beatCount = _save.Story.Beats.Count;
            _messages = BandLog.Messages(_save);
            _window.SetCount(_messages.Count);
            Rebind();
        }

        private void ShowBand()
        {
            if (_save == null)
            {
                _bandName.text = "";
                _origin.text = "";
                _members.text = "";
                return;
            }

            _bandName.text = _save.BandName ?? "";
            _origin.text = _save.Story?.Band?.Origin ?? "";
            var members = BandLog.Members(_save);
            if (members.Count == 0)
            {
                _members.text = "The manager's still getting to know you.";
                return;
            }
            var lines = new List<string>(members.Count);
            foreach (var (role, name) in members)
            {
                lines.Add($"{role} — {name}");
            }
            _members.text = string.Join("\n", lines);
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
            _window.Scroll(-Math.Sign(deltaY) * WheelRows);
            Rebind();
        }

        /// <summary>A mouse hover moved the selection: the cursor follows it.</summary>
        private void OnRowSelected()
        {
            if (_rebinding || Group.SelectedIndex is not { } row)
            {
                return;
            }
            int index = _window.Top + row;
            if (index >= _messages.Count || index == _window.Index)
            {
                return;
            }
            _window.Move(index - _window.Index);
            Rebind();
        }

        /// <summary>Green or a click on a row: reopens that note in the zine pop-up.</summary>
        private void OpenRow(int row)
        {
            if (Busy || _save == null)
            {
                return;
            }
            int index = _window.Top + row;
            if (index < 0 || index >= _messages.Count)
            {
                return;
            }
            // A click lands on a row that may not be the cursor yet.
            _window.Move(index - _window.Index);
            Rebind();
            ShowNote(_messages[index].Beat).Forget();
        }

        private async UniTaskVoid ShowNote(StoryBeat beat)
        {
            Busy = true;
            try
            {
                await StoryPanel.ShowAsync(_save, beat.Kind, beat.TierIndex, null,
                    StoryNotes.Title(_save, beat.Kind, beat.TierIndex), beat.Text, Lifetime);
            }
            catch (OperationCanceledException)
            {
                // Left the page.
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: reopening a manager's note failed");
            }
            finally
            {
                Busy = false;
            }
        }

        // ---- View ----

        /// <summary>Puts the window's notes on the rows, selects the cursor's row and updates the page line.</summary>
        private void Rebind()
        {
            _rebinding = true;
            try
            {
                for (int i = 0; i < PageSize; i++)
                {
                    int index = _window.Top + i;
                    bool has = index < _messages.Count;
                    _rows[i].gameObject.SetActive(has);
                    if (has)
                    {
                        _labels[i].text = RowText(_messages[index]);
                    }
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

            _empty.gameObject.SetActive(_messages.Count == 0);
            _hint.gameObject.SetActive(_messages.Count > 0);
            int shown = Math.Min(PageSize, _messages.Count - _window.Top);
            _pageLine.text = _messages.Count > PageSize
                ? $"{_window.Top + 1}–{_window.Top + shown} of {_messages.Count}"
                : "";
        }

        private static string RowText(BandLogEntry entry)
        {
            string head = string.IsNullOrEmpty(entry.Venue) ? entry.Kind : $"{entry.Venue} · {entry.Kind}";
            return $"<size=22><color=#87735B>{head}</color></size>\n{entry.FirstLine}";
        }

        /// <summary>Hands mouse-wheel events on the rows to the menu.</summary>
        private sealed class WheelCatcher : MonoBehaviour, IScrollHandler
        {
            public Action<float> OnWheel;

            public void OnScroll(PointerEventData eventData)
            {
                OnWheel?.Invoke(eventData.scrollDelta.y);
            }
        }
    }
}
