using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Career.Story;
using YARG.Core.Logging;
using YARG.Menu.Persistent;

namespace YARG.Career.Menus
{
    /// <summary>
    /// Shows the manager's notes once the story queue has them ready: a card in the bottom-right corner for everyday
    /// beats (Orange reads it in full), the zine pop-up for venue switches. Only in career menus, never mid-gig, never
    /// over another dialog or a page turn.
    /// </summary>
    public class CareerNotifier : MonoBehaviour
    {
        private const float CardWidth = 560f;
        private const float CardHeight = 150f;
        private const float EdgeMargin = 32f;
        private const float BottomMargin = 96f; // above the help bar
        private const float SlideSeconds = 0.25f;
        private const float HoldSeconds = 6f;
        private const float FadeSeconds = 0.5f;

        public static CareerNotifier Instance { get; private set; }

        private RectTransform _card;
        private CanvasGroup _cardGroup;
        private Image _face;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _line;
        private ToldBeat _cardBeat;
        private Sequence _cardTween;
        private bool _popupOpen;
        private CancellationTokenSource _cts;

        // The filter TryTake runs, cached so an idle frame allocates nothing.
        private int _openVenue;
        private bool _cardFree;
        private Func<ToldBeat, bool> _canShow;

        public static CareerNotifier Create(Transform menuManager)
        {
            var go = new GameObject("Career Notifier", typeof(RectTransform));
            go.layer = menuManager.gameObject.layer;
            go.transform.SetParent(menuManager, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 102; // over the menus and help bar (100, 101), under YARG dialogs (103)
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            var notifier = go.AddComponent<CareerNotifier>();
            notifier.BuildCard((RectTransform) go.transform);
            Instance = notifier;
            return notifier;
        }

        private void BuildCard(RectTransform root)
        {
            _card = CareerMenus.NewRect("Note Card", root);
            _card.anchorMin = _card.anchorMax = new Vector2(1, 0);
            _card.pivot = new Vector2(1, 0);
            _card.sizeDelta = new Vector2(CardWidth, CardHeight);
            _card.anchoredPosition = new Vector2(-EdgeMargin, BottomMargin);
            _cardGroup = _card.gameObject.AddComponent<CanvasGroup>();
            _cardGroup.interactable = false;
            _cardGroup.blocksRaycasts = false;

            var paper = GarageDays.PaperSheet(_card, -1.5f);
            GarageDays.Stretch(paper);

            _face = CareerMenus.NewImage("Face", _card, Color.white);
            GarageDays.At(_face.rectTransform, 16, 15, 120, 120);
            _face.preserveAspect = true;

            _name = GarageDays.Text("Name", _card, GarageDays.TitleFont, 30, GarageDays.DarkText);
            _line = GarageDays.Text("Line", _card, GarageDays.HandFont, 26, GarageDays.Ink);
            _line.textWrappingMode = TextWrappingModes.Normal;
            var hint = GarageDays.Text("Hint", _card, GarageDays.TypeFont, 18, GarageDays.Brown);
            hint.text = "Orange: read";
            hint.alignment = TextAlignmentOptions.BottomRight;
            GarageDays.At(hint.rectTransform, CardWidth - 216, CardHeight - 34, 200, 26);

            _card.gameObject.SetActive(false);
        }

        private void PlaceTexts(bool hasFace)
        {
            float left = hasFace ? 152 : 20;
            GarageDays.At(_name.rectTransform, left, 12, CardWidth - left - 20, 38);
            GarageDays.At(_line.rectTransform, left, 50, CardWidth - left - 20, 66);
        }

        private void OnEnable()
        {
            _cts = new CancellationTokenSource();
        }

        private void OnDisable()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _popupOpen = false;
            HideCard();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Not New Career: no career is open there, and its creation ends in an automatic page turn.
        private static bool InCareerMenu()
        {
            return Active(CareerMenus.Slots) || Active(CareerMenus.TierMap) || Active(CareerMenus.Tier) ||
                Active(CareerMenus.Fame) || Active(CareerMenus.SongPicker) || Active(CareerMenus.Band) ||
                Active(CareerMenus.Settings);
        }

        private static bool Active(Component menu) => menu != null && menu.gameObject.activeInHierarchy;

        /// <summary>A showing career page is awaiting work of its own (a save, a reroll, a gig launch).</summary>
        private static bool AnyMenuBusy()
        {
            return Busy(CareerMenus.Slots) || Busy(CareerMenus.NewCareer) || Busy(CareerMenus.TierMap) ||
                Busy(CareerMenus.Tier) || Busy(CareerMenus.Fame) || Busy(CareerMenus.SongPicker) ||
                Busy(CareerMenus.Band) || Busy(CareerMenus.Settings);
        }

        private static bool Busy(CareerMenuBase menu) => Active(menu) && menu.IsBusy;

        private void Update()
        {
            try
            {
                ShowNextIfReady();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: notifier failed");
            }
        }

        private void ShowNextIfReady()
        {
            var open = CareerStory.OpenCareer;
            if (open == null || _popupOpen || !InCareerMenu() || AnyMenuBusy() || CareerStory.Queue.Paused)
            {
                return;
            }
            if (DialogManager.Instance != null && DialogManager.Instance.IsDialogShowing)
            {
                return;
            }
            if (CareerPageTurn.Instance != null && CareerPageTurn.Instance.Turning)
            {
                return;
            }

            _openVenue = Active(CareerMenus.Tier) ? CareerMenus.Tier.TierIndex : -1;
            _cardFree = _cardBeat == null;
            _canShow ??= b => StoryNotes.CanShowNow(b.Kind, b.TierIndex, _openVenue) &&
                (StoryNotes.StyleOf(b.Kind) == NoteStyle.Popup || _cardFree);
            if (!CareerStory.Queue.TryTake(open, _canShow, out var beat))
            {
                return;
            }

            if (StoryNotes.StyleOf(beat.Kind) == NoteStyle.Popup)
            {
                ShowPopup(beat).Forget();
            }
            else
            {
                ShowCard(beat);
            }
        }

        private async UniTaskVoid ShowPopup(ToldBeat beat)
        {
            _popupOpen = true;
            try
            {
                var ct = _cts?.Token ?? CancellationToken.None;
                await StoryPanel.ShowAsync(beat.Save, beat.Kind, beat.TierIndex, beat.Attempt,
                    StoryNotes.Title(beat.Save, beat.Kind, beat.TierIndex), beat.Text, ct);
            }
            catch (OperationCanceledException)
            {
                // Left the menus.
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: story pop-up failed");
            }
            finally
            {
                _popupOpen = false;
            }
        }

        private void ShowCard(ToldBeat beat)
        {
            _cardBeat = beat;
            var photo = GarageDays.ManagerPhoto(ManagerMoods.For(beat.Kind, beat.Attempt));
            _face.sprite = photo;
            _face.gameObject.SetActive(photo != null);
            PlaceTexts(photo != null);
            _name.text = StoryNotes.Title(beat.Save, beat.Kind, beat.TierIndex);
            _line.text = StoryNotes.FirstLine(beat.Text);

            _cardTween?.Kill();
            _card.gameObject.SetActive(true);
            _cardGroup.alpha = 1f;
            _card.anchoredPosition = new Vector2(CardWidth + EdgeMargin, BottomMargin);
            CareerSounds.Play(CareerSound.Tick);

            _cardTween = DOTween.Sequence()
                .Append(_card.DOAnchorPosX(-EdgeMargin, SlideSeconds).SetEase(Ease.OutCubic))
                .AppendInterval(HoldSeconds)
                .Append(_cardGroup.DOFade(0f, FadeSeconds))
                .OnComplete(HideCard)
                .SetUpdate(true)
                .SetLink(_card.gameObject);
        }

        private void HideCard()
        {
            _cardTween?.Kill();
            _cardTween = null;
            _cardBeat = null;
            if (_card != null)
            {
                _card.gameObject.SetActive(false);
            }
        }

        /// <summary>Orange: opens the corner note on screen in full. Does nothing when no card is showing.</summary>
        public void ReadLatest()
        {
            var beat = _cardBeat;
            if (beat == null || _popupOpen || AnyMenuBusy() ||
                (DialogManager.Instance != null && DialogManager.Instance.IsDialogShowing))
            {
                return;
            }
            HideCard();
            ShowPopup(beat).Forget();
        }
    }
}
