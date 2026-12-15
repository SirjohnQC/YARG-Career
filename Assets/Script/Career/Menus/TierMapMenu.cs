using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Career.Story;
using YARG.Core.Input;
using YARG.Menu;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The tour as a hand-drawn road map: one pinned venue per tier along a marker road, from the garage
    /// to the stadium. The red road runs up to the current venue (and draws itself on when it moves); the
    /// selected venue's photo and notes sit on the right.
    /// </summary>
    public class TierMapMenu : CareerMenuBase
    {
        // Where the red road reached last time each career's map was shown (memory only, never saved).
        private static readonly Dictionary<(int Slot, DateTime CreatedAt), int> LastSeenTier = new();

        private CareerSave _save;
        private int _selected = -1;

        private RectTransform _routeArea;
        private RectTransform _pinLayer;
        private RouteLine _route;
        private RectTransform _photoSlot;
        private readonly List<GarageControl> _pins = new();

        // Fame (Medium and up): the meter under the map and the manager's note while a venue waits on fame.
        private RectTransform _meter;
        private RectTransform _meterFill;
        private RectTransform _meterMark;
        private TextMeshProUGUI _meterText;
        private RectTransform _managerNote;
        private TextMeshProUGUI _managerText;
        // The venue waiting on fame (its previous encore is passed), or -1.
        private int _waiting = -1;

        /// <summary>Sets the career to show; <paramref name="selected"/> is the tier to select (-1: current).</summary>
        public void SetSave(CareerSave save, int selected = -1)
        {
            _save = save;
            _selected = selected;
        }

        /// <summary>Next time the map opens, select the current (newest unlocked) tier.</summary>
        public void FocusCurrentTier()
        {
            _selected = -1;
        }

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, "<color=#A13B30>02</color> / THE ROAD");

            var sheet = GarageDays.MapSheet(transform, -0.8f);
            GarageDays.At(sheet, 60, 170, 1180, 760);
            // Inset so every pin (200×250, centred on its point) stays on the paper.
            _routeArea = CareerMenus.NewRect("RouteArea", sheet);
            GarageDays.Stretch(_routeArea, 90, 120, 90, 125);
            _pinLayer = CareerMenus.NewRect("Pins", sheet);
            GarageDays.Stretch(_pinLayer, 90, 120, 90, 125);

            _photoSlot = CareerMenus.NewRect("Photo", transform);
            GarageDays.At(_photoSlot, 1300, 190, 560, 640);
            _photoSlot.localRotation = Quaternion.Euler(0, 0, 2.5f);

            var note = GarageDays.StickyNote(transform, -3f, out var noteText);
            GarageDays.At(note, 1320, 820, 420, 150);

            var status = GarageDays.Hand(transform, "", 32, GarageDays.Paper);
            status.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(status.rectTransform, 70, 932, 820, 40);
            BuildMeter();

            _managerNote = GarageDays.StickyNote(transform, 3f, out _managerText);
            GarageDays.At(_managerNote, 930, 880, 360, 175);
            _managerNote.gameObject.SetActive(false);
            UseStatusViews(status, null, null, noteText);

            Group.SelectionChanged += (selected, _) => ShowVenue(selected);
        }

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            var entries = base.BuildScheme();
            entries.Add(new NavigationScheme.Entry(MenuAction.Left,
                "Menu.Common.Previous", () => GarageControl.Step(Group.SelectedBehaviour as GarageControl, false)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Right,
                "Menu.Common.Next", () => GarageControl.Step(Group.SelectedBehaviour as GarageControl, true)));
            return entries;
        }

        protected override void OnShown()
        {
            ClearMap();
            if (_save == null)
            {
                SetStatus("No career loaded.");
                return;
            }

            bool fame = Fame.Applies(_save);
            _waiting = fame ? Fame.WaitingTier(_save) : -1;
            SetStatus(fame
                ? $"{_save.BandName}  ·  {Fame.BandFame(_save)} fame"
                : $"{_save.BandName}  ·  {CareerProgress.TotalStars(_save)} stars");
            ShowMeter(fame);
            ShowManagerNote();
            int count = _save.Tiers.Count;
            int current = Mathf.Clamp(_save.CurrentTierIndex, 0, Mathf.Max(0, count - 1));

            _route = RouteLine.Create(_routeArea);
            DrawRoad(count, current);
            if (_waiting > 0)
            {
                // The road to the venue fame hasn't reached yet stays red and dashed.
                _route.MarkClosed(ReachOf(_waiting - 1, count), ReachOf(_waiting, count));
            }

            var points = TourRoute.Points(count);
            // Pins at 80% fit eight venues apart on the road; longer tours get smaller still.
            float scale = count > 8 ? Mathf.Max(0.6f, 6.4f / count) : 0.8f;
            for (int i = 0; i < count; i++)
            {
                // The holder carries the crowd scale: GarageControl resets its own scale on selection.
                var holder = CareerMenus.NewRect($"PinHolder {i + 1}", _pinLayer);
                holder.sizeDelta = new Vector2(200, 250);
                holder.localScale = Vector3.one * scale;
                RouteLine.Place(holder, _pinLayer, points[i]);
                var pin = BuildPin(i, holder);
                _pins.Add(pin);
                AddNavigatable(pin, Details(i));
            }

            if (count > 0)
            {
                // "x you are here" sits beside the current venue's photo.
                var here = GarageDays.YouAreHere(_pins[current].transform);
                here.anchorMin = here.anchorMax = new Vector2(0.5f, 1f);
                here.sizeDelta = new Vector2(150, 166);
                here.anchoredPosition = new Vector2(0, -76);
                here.DOPunchRotation(new Vector3(0, 0, 3f), 0.3f, 6, 0.5f).SetUpdate(true).SetLink(here.gameObject);
            }

            SelectRow(_selected >= 0 ? _selected : current);
            ShowVenue(Group.SelectedBehaviour);
        }

        private GarageControl BuildPin(int index, Transform parent)
        {
            var tier = _save.Tiers[index];
            var pin = GarageControl.Pin(parent, $"Venue {index + 1}", GarageDays.VenuePhoto(index, _save.Seed), tier.Name, out var badge);
            if (!tier.Unlocked)
            {
                pin.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                var stamp = GarageDays.Stamp(badge, "LOCKED", -8f);
                GarageDays.Stretch((RectTransform) stamp.transform.parent, 18, 2, 18, 2);
                pin.OnConfirm = () => Guarded(() => Locked(index).Forget());
                if (index == _waiting)
                {
                    // A red ✕ on the holder, so the locked pin's fade doesn't dim it.
                    var cross = GarageDays.Hand(parent, "X", 72, GarageDays.Red);
                    cross.alignment = TextAlignmentOptions.Center;
                    var crossRect = cross.rectTransform;
                    crossRect.anchorMin = crossRect.anchorMax = new Vector2(1, 1);
                    crossRect.sizeDelta = new Vector2(80, 80);
                    crossRect.anchoredPosition = new Vector2(-24, -28);
                    crossRect.localRotation = Quaternion.Euler(0, 0, 8f);
                }
            }
            else
            {
                // One inked star and the count: a tier holds too many stars to draw them all.
                var star = GarageDays.Stars(badge, 1, 1, 30);
                star.anchorMin = star.anchorMax = new Vector2(0.5f, 0.5f);
                star.anchoredPosition = new Vector2(-30, 0);
                var stars = GarageDays.Hand(badge, CareerFlow.TierStars(tier).ToString(), 28, GarageDays.Red);
                stars.alignment = TextAlignmentOptions.MidlineLeft;
                stars.rectTransform.anchorMin = stars.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                stars.rectTransform.sizeDelta = new Vector2(80, 40);
                stars.rectTransform.anchoredPosition = new Vector2(30, 0);
                pin.OnConfirm = () => Guarded(() => OpenTier(index));
                pin.OpensPage = true;
            }
            pin.OnLeft = () => Guarded(() => Group.SelectAt(Mathf.Max(0, index - 1)));
            pin.OnRight = () => Guarded(() => Group.SelectAt(Mathf.Min(_pins.Count - 1, index + 1)));
            return pin;
        }

        private string Details(int index)
        {
            var tier = _save.Tiers[index];
            if (!tier.Unlocked)
            {
                return index == _waiting
                    ? $"Locked: need {FameNeeded()} more fame.\nReplay songs for better stars to get booked here."
                    : "Locked.\nPass the previous venue's encore to get booked here.";
            }
            int passed = tier.Songs.Count(s => s.Passed) + (tier.Encore != null && tier.Encore.Passed ? 1 : 0);
            int total = tier.Songs.Count + (tier.Encore != null ? 1 : 0);
            string done = CareerProgress.IsTierComplete(tier) ? "  ·  done!" : "";
            return $"{tier.Theme}\n{passed} of {total} songs passed  ·  {CareerFlow.TierStars(tier)} stars{done}";
        }

        /// <summary>The big Polaroid on the right follows the selected venue.</summary>
        private void ShowVenue(NavigatableBehaviour selected)
        {
            if (_photoSlot == null)
            {
                return;
            }
            ClearChildren(_photoSlot);
            int index = selected is GarageControl pin ? _pins.IndexOf(pin) : -1;
            if (_save == null || index < 0 || index >= _save.Tiers.Count)
            {
                return;
            }
            var polaroid = GarageDays.Polaroid(_photoSlot, GarageDays.VenuePhoto(index, _save.Seed), _save.Tiers[index].Name);
            GarageDays.Stretch(polaroid);
            var tape = GarageDays.Tape(polaroid, -4f);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1f);
            tape.anchoredPosition = new Vector2(0, 4);
        }

        private static float ReachOf(int tier, int count) => count <= 1 ? 1f : tier / (float) (count - 1);

        /// <summary>Red road up to the current venue; if the band moved on since last time, it draws itself on.</summary>
        private void DrawRoad(int count, int current)
        {
            var key = (_save.Slot, _save.CreatedAt);
            if (LastSeenTier.TryGetValue(key, out int seen) && seen < current)
            {
                _route.Reach = ReachOf(seen, count);
                _route.DrawTo(ReachOf(current, count), 0.8f);
            }
            else
            {
                _route.Reach = ReachOf(current, count);
            }
            LastSeenTier[key] = current;
        }

        private void ClearMap()
        {
            ClearRows();
            _pins.Clear();
            if (_route != null)
            {
                DOTween.Kill(_route);
                _route.gameObject.SetActive(false);
                Destroy(_route.gameObject);
                _route = null;
            }
            ClearChildren(_pinLayer);
            ClearChildren(_photoSlot);
        }

        private static void ClearChildren(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            parent.DetachChildren();
        }

        protected override void OnDisable()
        {
            if (_route != null)
            {
                // Leaving mid-draw: finish the road at once.
                DOTween.Kill(_route);
                if (_save != null)
                {
                    int count = _save.Tiers.Count;
                    _route.Reach = ReachOf(Mathf.Clamp(_save.CurrentTierIndex, 0, Mathf.Max(0, count - 1)), count);
                }
            }
            base.OnDisable();
        }

        /// <summary>Runs an input action unless a story or dialog is in progress.</summary>
        private void Guarded(Action action)
        {
            if (!Busy)
            {
                action();
            }
        }

        private void OpenTier(int index)
        {
            _selected = index;
            CareerMenus.Tier.SetContext(_save, index, null, null);
            TurnForward(() => Manager.PushMenu(MenuManager.Menu.CareerTier));
        }

        private int FameNeeded()
        {
            return _waiting < 0 ? 0 : Math.Max(0, Fame.Required(_save, _waiting) - Fame.BandFame(_save));
        }

        /// <summary>"FAME", an ink track with a red fill and a mark at the next venue's requirement, and the numbers.</summary>
        private void BuildMeter()
        {
            _meter = CareerMenus.NewRect("FameMeter", transform);
            GarageDays.At(_meter, 70, 978, 820, 74);
            var label = GarageDays.Hand(_meter, "FAME", 30, GarageDays.Paper);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(label.rectTransform, 0, 0, 110, 40);

            var track = CareerMenus.NewImage("Track", _meter, GarageDays.Input);
            track.raycastTarget = false;
            GarageDays.At(track.rectTransform, 120, 13, 640, 14);
            var fill = CareerMenus.NewImage("Fill", track.rectTransform, GarageDays.Red);
            fill.raycastTarget = false;
            _meterFill = fill.rectTransform;
            _meterFill.anchorMin = Vector2.zero;
            _meterFill.anchorMax = new Vector2(0, 1);
            _meterFill.offsetMin = _meterFill.offsetMax = Vector2.zero;
            var mark = CareerMenus.NewImage("Mark", track.rectTransform, GarageDays.Ink);
            mark.raycastTarget = false;
            _meterMark = mark.rectTransform;
            _meterMark.anchorMin = _meterMark.anchorMax = new Vector2(0, 0.5f);
            _meterMark.sizeDelta = new Vector2(5, 28);

            _meterText = GarageDays.Text("Numbers", _meter, GarageDays.TypeFont, 22, GarageDays.Paper);
            _meterText.alignment = TextAlignmentOptions.MidlineLeft;
            _meterText.textWrappingMode = TextWrappingModes.NoWrap;
            GarageDays.At(_meterText.rectTransform, 120, 36, 700, 34);
            _meter.gameObject.SetActive(false);
        }

        private void ShowMeter(bool show)
        {
            if (_meter == null)
            {
                return;
            }
            _meter.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            int fame = Fame.BandFame(_save);
            int goal = Fame.NextGoalTier(_save);
            if (goal < 0)
            {
                _meterFill.anchorMax = new Vector2(1, 1);
                _meterMark.gameObject.SetActive(false);
                _meterText.text = $"{fame} fame";
                return;
            }

            // The track runs past the requirement so its mark reads as a line to cross, not the end of the bar.
            int required = Fame.Required(_save, goal);
            float max = Mathf.Max(required * 1.25f, fame, 1f);
            _meterFill.anchorMax = new Vector2(Mathf.Clamp01(fame / max), 1);
            _meterMark.gameObject.SetActive(true);
            float at = Mathf.Clamp01(required / max);
            _meterMark.anchorMin = _meterMark.anchorMax = new Vector2(at, 0.5f);
            _meterMark.anchoredPosition = Vector2.zero;
            string venue = _save.Tiers[goal].Name;
            _meterText.text = fame >= required
                ? $"{fame} / {required}  ·  enough for {venue}"
                : $"{fame} / {required}  ·  <color=#{ColorUtility.ToHtmlStringRGB(GarageDays.Red)}>need {required - fame} more for {venue}</color>";
        }

        /// <summary>While a venue waits on fame, the manager's last word on it, taped by the meter.</summary>
        private void ShowManagerNote()
        {
            if (_managerNote == null)
            {
                return;
            }
            var beat = _waiting < 0
                ? null
                : _save.Story.Beats.LastOrDefault(b => b != null && b.Kind == StoryBeatKind.ManagerWall && b.TierIndex == _waiting);
            _managerNote.gameObject.SetActive(beat != null && !string.IsNullOrWhiteSpace(beat.Text));
            if (beat != null)
            {
                _managerText.text = $"\"{beat.Text.Trim()}\"\n<size=70%>— Your manager</size>";
            }
        }

        private async UniTaskVoid Locked(int index)
        {
            Busy = true;
            try
            {
                string text = index == _waiting
                    ? $"{StoryPromptBuilder.Capitalize(StoryPromptBuilder.ManagerName(_save))} says {_save.Tiers[index].Name} " +
                      $"isn't ready for you yet. Need {FameNeeded()} more fame."
                    : "Pass the previous venue's encore to get booked here.";
                await CareerDialogs.MessageAsync("Locked", text, Lifetime);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                Busy = false;
            }
        }
    }
}
