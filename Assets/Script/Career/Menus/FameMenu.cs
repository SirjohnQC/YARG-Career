using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using TMPro;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YARG.Career.Model;
using YARG.Career.Packs;
using YARG.Career.Progression;
using YARG.Career.Story;
using YARG.Core.Input;
using YARG.Menu;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The Fame tab (Medium and up): on the left the band's fame, the meter and what every
    /// open song earns; on the right the songs with the most fame left to earn. Picking a song opens its
    /// setlist with that song selected. See docs/superpowers/specs/2026-12-15-career-fame-page-gig-report-design.md.
    /// </summary>
    public class FameMenu : CareerMenuBase
    {
        protected override CareerTab? Tab => CareerTab.Fame;

        private CareerSave _save;

        public void SetContext(CareerSave save)
        {
            _save = save;
        }

        private const float LedgerRowHeight = 52f;
        private const float HeadingHeight = 46f;
        private const float MoreRowHeight = 78f;
        private const float OutlinePad = 18f;

        private TextMeshProUGUI _total;
        private FameMeter _meter;
        private RectTransform _ledgerView;
        private RectTransform _ledgerContent;
        private RectTransform _moreList;
        // Only the focused column's rows take clicks; a click on the other column focuses it first.
        private CanvasGroup _ledgerClicks;
        private CanvasGroup _moreClicks;
        private TextMeshProUGUI _moreEmpty;
        private TextMeshProUGUI _tipText;

        // The two columns; only the focused one is in the navigation group, so Up/Down stay inside it.
        private readonly List<GarageControl> _ledgerRows = new();
        private readonly List<GarageControl> _moreRows = new();
        private bool _onLedger;
        private int _ledgerIndex;
        private int _moreIndex;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, CareerTabs.Chapter(CareerTab.Fame));

            // Left page: total, meter, ledger.
            var left = GarageDays.PaperSheet(transform, -0.6f);
            GarageDays.At(left, 70, 170, 860, 830);
            var banner = GarageDays.TitleBanner(left, "FAME");
            GarageDays.At((RectTransform) banner.transform.parent, -24, 30, 360, 104);

            _total = GarageDays.Hand(left, "", 104, GarageDays.Red);
            _total.alignment = TextAlignmentOptions.MidlineRight;
            _total.textWrappingMode = TextWrappingModes.NoWrap;
            _total.overflowMode = TextOverflowModes.Overflow;
            GarageDays.At(_total.rectTransform, 380, 10, 420, 130);

            _meter = FameMeter.Build(left, GarageDays.DarkText, 780);
            GarageDays.At(_meter.Root, 40, 150, 780, 74);

            _ledgerView = CareerMenus.NewRect("Ledger", left);
            GarageDays.At(_ledgerView, 30, 240, 800, 560);
            _ledgerView.gameObject.AddComponent<RectMask2D>();
            _ledgerContent = CareerMenus.NewRect("Content", _ledgerView);
            _ledgerContent.anchorMin = new Vector2(0, 1);
            _ledgerContent.anchorMax = new Vector2(1, 1);
            _ledgerContent.pivot = new Vector2(0.5f, 1);
            _ledgerContent.offsetMin = _ledgerContent.offsetMax = Vector2.zero;
            var scroll = _ledgerView.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = _ledgerView;
            scroll.content = _ledgerContent;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            var wheel = CareerMenus.NewImage("WheelCatcher", _ledgerView, Color.clear);
            wheel.transform.SetAsFirstSibling();
            GarageDays.Stretch(wheel.rectTransform);
            wheel.gameObject.AddComponent<ColumnClick>().OnClick = () => Focus(true);
            _ledgerClicks = _ledgerContent.gameObject.AddComponent<CanvasGroup>();

            // Right page: where to get more.
            var right = GarageDays.PaperSheet(transform, 1f);
            GarageDays.At(right, 990, 170, 860, 690);
            var tape = GarageDays.Tape(right, -4f);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1);
            tape.anchoredPosition = new Vector2(0, 6);

            var heading = GarageDays.Text("Heading", right, GarageDays.TitleFont, 56, GarageDays.DarkText);
            heading.text = "WHERE TO GET MORE";
            heading.fontStyle = FontStyles.Italic;
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(heading.rectTransform, 44, 34, 780, 72);

            var moreCatcher = CareerMenus.NewImage("ColumnCatcher", right, Color.clear);
            GarageDays.At(moreCatcher.rectTransform, 30, 120, 800, 540);
            moreCatcher.gameObject.AddComponent<ColumnClick>().OnClick = () => Focus(false);
            _moreList = CareerMenus.NewRect("More", right);
            GarageDays.At(_moreList, 30, 120, 800, 540);
            _moreClicks = _moreList.gameObject.AddComponent<CanvasGroup>();
            _moreEmpty = GarageDays.Hand(right, "Every song is maxed out. Legend status.", 40, GarageDays.Red);
            _moreEmpty.alignment = TextAlignmentOptions.Center;
            _moreEmpty.textWrappingMode = TextWrappingModes.Normal;
            GarageDays.At(_moreEmpty.rectTransform, 60, 260, 740, 160);
            _moreEmpty.gameObject.SetActive(false);

            // The manager's tip, stuck under the right page.
            var note = GarageDays.StickyNote(transform, -2.5f, out _tipText);
            GarageDays.At(note, 1280, 860, 480, 170);

            UseStatusViews(null, null, null, null);
            Group.SelectionChanged += (selected, _) => OnSelected(selected);
        }

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            var entries = base.BuildScheme();
            entries.Add(new NavigationScheme.Entry(MenuAction.Left, "Menu.Common.Previous", () => Focus(true)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Right, "Menu.Common.Next", () => Focus(false)));
            return entries;
        }

        protected override void OnShown()
        {
            Clear();
            if (_save == null)
            {
                return;
            }

            int fame = Progression.Fame.BandFame(_save);
            _total.text = fame.ToString();
            if (_save.FameSpent > 0)
            {
                // Spent fame is gone from the total; say where it went.
                _total.text = $"<size=22%><color=#87735B>{_save.FameSpent} spent on rerolls</color></size>  {fame}";
            }
            _meter.Show(_save);

            BuildLedger();
            BuildMore();

            string manager = StoryPromptBuilder.Capitalize(StoryPromptBuilder.ManagerName(_save));
            _tipText.text = $"{FameReport.ManagerTip(_save)}\n<size=70%>— {manager}</size>";

            // The right column first; with nothing left to earn there, the ledger.
            _ledgerIndex = Mathf.Clamp(_ledgerIndex, 0, Mathf.Max(0, _ledgerRows.Count - 1));
            _moreIndex = Mathf.Clamp(_moreIndex, 0, Mathf.Max(0, _moreRows.Count - 1));
            Focus(_moreRows.Count == 0 || (_onLedger && _ledgerRows.Count > 0), sound: false);
        }

        private void Clear()
        {
            ClearRows();
            _ledgerRows.Clear();
            _moreRows.Clear();
            foreach (var parent in new[] { _ledgerContent, _moreList })
            {
                if (parent == null)
                {
                    continue;
                }
                foreach (Transform child in parent)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
                parent.DetachChildren();
            }
        }

        private void BuildLedger()
        {
            float y = OutlinePad;
            var dim = new Color(GarageDays.DarkText.r, GarageDays.DarkText.g, GarageDays.DarkText.b, 0.6f);
            foreach (var group in FameReport.Venues(_save))
            {
                var head = GarageDays.Text("Venue", _ledgerContent, GarageDays.TypeFont, 26, dim);
                head.text = $"{group.Venue} — {group.Subtotal}";
                head.alignment = TextAlignmentOptions.BottomLeft;
                head.textWrappingMode = TextWrappingModes.NoWrap;
                head.overflowMode = TextOverflowModes.Ellipsis;
                Row(head.rectTransform, y, HeadingHeight, 12);
                y += HeadingHeight + 4;

                foreach (var line in group.Songs)
                {
                    string label = line.IsEncore ? $"Encore: {line.Song.Title}" : $"{line.Slot + 1}. {line.Song.Title}";
                    var row = SongRow(_ledgerContent, label, line, 30, LedgerRowHeight, $"{line.Fame}", ref y);
                    _ledgerRows.Add(row);
                }
                y += 10;
            }
            _ledgerContent.sizeDelta = new Vector2(0, y + OutlinePad);
            _ledgerContent.anchoredPosition = Vector2.zero;
        }

        private void BuildMore()
        {
            var more = FameReport.WhereToGetMore(_save);
            _moreEmpty.gameObject.SetActive(more.Count == 0);
            float y = OutlinePad;
            foreach (var line in more)
            {
                var row = SongRow(_moreList, $"{line.Song.Title} · {line.Venue}", line, 32, MoreRowHeight - 8, $"+{line.Room}", ref y);
                y += 8;
                _moreRows.Add(row);
            }
        }

        /// <summary>A song line: title on the left, whole stars (or "not played") and a red marker number on the right.</summary>
        private GarageControl SongRow(RectTransform parent, string label, FameSongLine line, float fontSize, float height,
            string number, ref float y)
        {
            var row = GarageControl.SetlistRow(parent, label, out var text, out var starsSlot);
            text.text = label;
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMin = 20;
            text.fontSizeMax = fontSize;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            GarageDays.Stretch(text.rectTransform, 12, 0, 310, 0);
            starsSlot.anchoredPosition = new Vector2(-110, 0);
            starsSlot.sizeDelta = new Vector2(190, 40);

            bool missing = !line.Song.IsInstalled;
            if (missing)
            {
                // A pack song the library lacks: no stars, no fame number.
                text.alpha = 0.45f;
                var none = GarageDays.Text("NotInstalled", starsSlot, GarageDays.TypeFont, 22,
                    new Color(GarageDays.DarkText.r, GarageDays.DarkText.g, GarageDays.DarkText.b, 0.6f));
                none.text = "not installed";
                none.alignment = TextAlignmentOptions.MidlineRight;
                none.textWrappingMode = TextWrappingModes.NoWrap;
                none.overflowMode = TextOverflowModes.Overflow;
                GarageDays.Stretch(none.rectTransform);
            }
            else if (line.Song.Passed)
            {
                var stars = GarageDays.Stars(starsSlot, line.Song.BestStars, 5, 26);
                stars.anchorMin = stars.anchorMax = new Vector2(1, 0.5f);
                stars.pivot = new Vector2(1, 0.5f);
                stars.anchoredPosition = Vector2.zero;
            }
            else
            {
                var none = GarageDays.Text("NotPlayed", starsSlot, GarageDays.TypeFont, 22,
                    new Color(GarageDays.DarkText.r, GarageDays.DarkText.g, GarageDays.DarkText.b, 0.6f));
                none.text = parent == _ledgerContent ? "—" : "not played";
                none.alignment = TextAlignmentOptions.MidlineRight;
                GarageDays.Stretch(none.rectTransform);
            }

            var fame = GarageDays.Hand(row.transform, missing ? "" : number, 34, GarageDays.Red);
            fame.alignment = TextAlignmentOptions.MidlineRight;
            fame.textWrappingMode = TextWrappingModes.NoWrap;
            fame.overflowMode = TextOverflowModes.Overflow;
            var rect = fame.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0.5f);
            rect.pivot = new Vector2(1, 0.5f);
            rect.sizeDelta = new Vector2(96, 40);
            rect.anchoredPosition = new Vector2(-8, 0);

            row.OpensPage = !missing;
            row.OnConfirm = () =>
            {
                if (Busy)
                {
                    return;
                }
                if (missing)
                {
                    SearchMissing(line.Song).Forget();
                }
                else
                {
                    OpenSong(line);
                }
            };
            Row((RectTransform) row.transform, y, height, 0);
            y += height + 4;
            return row;
        }

        /// <summary>Places a full-width row <paramref name="height"/> tall at <paramref name="y"/> from the top.</summary>
        private static void Row(RectTransform rect, float y, float height, float indent)
        {
            CareerMenus.Place(rect, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24 + indent, -y - height),
                new Vector2(-24, -y));
        }

        /// <summary>Moves the focus to the ledger (left) or the "where to get more" list (right).</summary>
        private void Focus(bool ledger, bool sound = true)
        {
            var rows = ledger ? _ledgerRows : _moreRows;
            if (rows.Count == 0 || Busy)
            {
                return;
            }
            bool moved = ledger != _onLedger;
            if (Group.SelectedIndex is int at)
            {
                // Remember where the column we leave was.
                if (_onLedger) _ledgerIndex = at;
                else _moreIndex = at;
            }
            _onLedger = ledger;
            // YARG's NavigationGroup never unsubscribes a removed row, so a click on a row outside the group
            // would throw: the unfocused column's rows ignore the pointer.
            _ledgerClicks.blocksRaycasts = ledger;
            _moreClicks.blocksRaycasts = !ledger;

            ClearRows();
            foreach (var row in rows)
            {
                AddNavigatable(row, null);
            }
            SelectRow(ledger ? _ledgerIndex : _moreIndex);
            if (sound && moved)
            {
                CareerSounds.Play(ledger ? CareerSound.Left : CareerSound.Right);
            }
        }

        private void OnSelected(NavigatableBehaviour selected)
        {
            if (selected == null || !_onLedger || _ledgerView == null)
            {
                return;
            }
            // Keep the selected ledger row in view.
            var rect = (RectTransform) selected.transform;
            float top = -rect.offsetMax.y;
            float bottom = -rect.offsetMin.y;
            float view = _ledgerView.rect.height;
            float offset = _ledgerContent.anchoredPosition.y;
            if (top - OutlinePad < offset)
            {
                offset = top - OutlinePad;
            }
            else if (bottom + OutlinePad > offset + view)
            {
                offset = bottom + OutlinePad - view;
            }
            offset = Mathf.Clamp(offset, 0f, Mathf.Max(0f, _ledgerContent.sizeDelta.y - view));
            _ledgerContent.anchoredPosition = new Vector2(0, offset);
        }

        private void OpenSong(FameSongLine line)
        {
            if (Group.SelectedIndex is int at)
            {
                if (_onLedger) _ledgerIndex = at;
                else _moreIndex = at;
            }
            CareerMenus.Tier.SetContext(_save, line.TierIndex, null, null, line.Song.SongHash);
            TurnForward(() => Manager.PushMenu(MenuManager.Menu.CareerTier));
        }

        private async UniTaskVoid SearchMissing(TierSong song)
        {
            Busy = true;
            try
            {
                var spelling = song.Spellings != null && song.Spellings.Count > 0
                    ? song.Spellings[0]
                    : new PackSpelling { Artist = song.Artist ?? "", Title = song.Title ?? "" };
                await CareerPacks.ShowSearch(spelling, Lifetime);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                Busy = false;
            }
        }

        /// <summary>A click on a column's empty area or its rows while unfocused: focuses that column.</summary>
        private sealed class ColumnClick : MonoBehaviour, IPointerDownHandler
        {
            public Action OnClick;

            public void OnPointerDown(PointerEventData eventData) => OnClick?.Invoke();
        }
    }
}
