using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YARG.Career.Gig;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Gameplay.HUD;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The Garage Days pause and fail cards for career gigs. Sits as a component on YARG's QuickPlayPause or
    /// FailPause menu object (so it shows and hides with it), hides that menu's own children, draws the card on
    /// its own overlay canvas, owns the navigation scheme, and calls the same <see cref="GenericPause"/> actions
    /// YARG's buttons call. If the card can't be drawn, YARG's menu is restored and used instead.
    /// </summary>
    public class CareerPauseCard : MonoBehaviour
    {
        /// <summary>Over the gameplay HUD and pause menu, under the help bar (100, 101) and YARG dialogs (103).</summary>
        private const int SortingOrder = 90;

        private const float FailInputDelay = 0.5f;

        private static readonly Vector2 PauseCardPosition = new(77, 173);
        private static readonly Vector2 PauseCardSize = new(557, 734);
        private static readonly Vector2 FailCardSize = new(730, 756);

        private const float RowHeight = 86f;

        private static bool _warned;

        private GenericPause _pause;
        private bool _failed;
        private readonly List<GameObject> _hiddenChildren = new();

        private GameObject _canvasRoot;
        private TextMeshProUGUI _heading;
        private TextMeshProUGUI _song;
        private readonly List<TextMeshProUGUI> _labels = new();
        private RectTransform _ring;
        private RectTransform _pointer;

        private IReadOnlyList<PauseChoice> _choices;
        private int _selected;
        private float _enabledAt;
        private bool _schemePushed;
        private GameObject _hiddenHeader;

        /// <summary>
        /// Attaches (or refreshes) the card on a pause menu object. Does nothing outside a career gig or for any
        /// menu other than QuickPlayPause and FailPause. Called before the menu object is activated.
        /// </summary>
        public static void Attach(GameObject menu)
        {
            if (menu == null || !CareerSession.Active)
            {
                return;
            }

            var kind = menu.GetComponent<PauseMenuObject>()?.Menu ?? PauseMenuManager.Menu.None;
            if (kind != PauseMenuManager.Menu.QuickPlayPause && kind != PauseMenuManager.Menu.FailPause)
            {
                return;
            }

            var card = menu.GetComponent<CareerPauseCard>();
            if (card != null)
            {
                card.Refresh();
                return;
            }

            card = menu.AddComponent<CareerPauseCard>();
            try
            {
                card.Build(menu, kind == PauseMenuManager.Menu.FailPause);
            }
            catch (Exception e)
            {
                Warn(e);
                card.Restore();
                DestroyImmediate(card);
            }
        }

        /// <summary>True when a career card handles this pause menu (YARG's own scheme must then stay out).</summary>
        public static bool Handles(GameObject menu)
        {
            return menu != null && menu.TryGetComponent<CareerPauseCard>(out var card) && card._canvasRoot != null;
        }

        private void Build(GameObject menu, bool failed)
        {
            _pause = menu.GetComponent<GenericPause>();
            if (_pause == null)
            {
                throw new InvalidOperationException($"{menu.name} has no GenericPause");
            }
            _failed = failed;
            _choices = PauseCardModel.Choices(failed);

            foreach (Transform child in menu.transform)
            {
                if (child.gameObject.activeSelf)
                {
                    _hiddenChildren.Add(child.gameObject);
                }
            }

            _canvasRoot = new GameObject("CareerPauseCard", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(_canvasRoot, menu.scene);
            _canvasRoot.layer = menu.layer;
            var canvas = _canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = _canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRoot.AddComponent<GraphicRaycaster>();

            var root = CareerMenus.NewRect("Root", _canvasRoot.transform);
            GarageDays.Stretch(root);

            var tint = CareerMenus.NewImage("Tint", root,
                new Color(GarageDays.Charcoal.r, GarageDays.Charcoal.g, GarageDays.Charcoal.b, 0.6f));
            GarageDays.Stretch(tint.rectTransform);

            var size = failed ? FailCardSize : PauseCardSize;
            var position = failed ? new Vector2((1920 - size.x) / 2f, (1080 - size.y) / 2f) : PauseCardPosition;
            var paper = GarageDays.PaperSheet(root, failed ? 1f : 2f);
            GarageDays.At(paper, position.x, position.y, size.x, size.y);

            var tape = GarageDays.Tape(paper, failed ? 5f : 4f);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1f);
            tape.anchoredPosition = new Vector2(0, 6);

            // Content tilts with the paper; positions are from the card's top-left.
            var content = CareerMenus.NewRect("Content", paper);
            GarageDays.Stretch(content);
            float pad = 48f;
            float width = size.x - pad * 2;
            float y = 50f;

            if (!failed)
            {
                var title = GarageDays.Text("Title", content, GarageDays.TitleFont, 76, GarageDays.Red);
                title.text = "Gig paused";
                title.fontStyle = FontStyles.Italic | FontStyles.UpperCase;
                Place(title.rectTransform, pad, y, width, 90);
                y += 100;
            }

            _heading = GarageDays.Text("Heading", content, GarageDays.TypeFont, 24, GarageDays.DarkText);
            Place(_heading.rectTransform, pad, y, width, 34);
            y += 40;

            _song = GarageDays.Text("Song", content, GarageDays.HandFont, 34, GarageDays.DarkText);
            Place(_song.rectTransform, pad, y, width, 50);
            y += 68;

            if (failed)
            {
                var stamp = GarageDays.Stamp(content, "FAILED", -10f);
                stamp.fontSizeMax = 130;
                var stampRect = (RectTransform) stamp.transform.parent;
                Place(stampRect, (size.x - 420) / 2f, y + 20, 420, 160);
                y += 240;
            }
            else
            {
                var rule = GarageDays.Img("Rule", content, "dash_stroke",
                    new Color(GarageDays.Brown.r, GarageDays.Brown.g, GarageDays.Brown.b, 0.7f),
                    new Color(GarageDays.Brown.r, GarageDays.Brown.g, GarageDays.Brown.b, 0.4f));
                Place(rule.rectTransform, pad, y, width, 8);
                y += 30;
            }

            _ring = GarageDays.Img("Ring", content, "scribble_ring", GarageDays.Red, Color.clear).rectTransform;
            _pointer = GarageDays.Text("Pointer", content, GarageDays.TitleFont, 40, GarageDays.Red).rectTransform;
            _pointer.GetComponent<TextMeshProUGUI>().text = ">";

            float labelX = failed ? (size.x - 360) / 2f : pad + 40;
            for (int i = 0; i < _choices.Count; i++)
            {
                int index = i;
                var row = CareerMenus.NewImage("Choice " + PauseCardModel.Label(_choices[i]), content, Color.clear);
                row.raycastTarget = true;
                Place(row.rectTransform, labelX, y + i * RowHeight, 360, RowHeight);
                var button = row.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    _selected = index;
                    ShowSelection();
                    Confirm();
                });

                var label = GarageDays.Hand(row.transform, PauseCardModel.Label(_choices[i]), 46, GarageDays.DarkText);
                label.alignment = TextAlignmentOptions.Left;
                GarageDays.Stretch(label.rectTransform);
                _labels.Add(label);
            }

            Refresh();
        }

        /// <summary>Texts and selection for this pause (the menu object is reused across pauses and retries).</summary>
        private void Refresh()
        {
            if (_canvasRoot == null)
            {
                return;
            }
            _heading.text = PauseCardModel.Heading(CareerSession.Save, CareerSession.TierIndex, CareerSession.Song,
                CareerSession.IsEncore);
            _song.text = CareerSession.Song?.Title ?? string.Empty;
            _selected = 0;
            ShowSelection();
        }

        private void OnEnable()
        {
            if (_canvasRoot == null)
            {
                return;
            }

            foreach (var child in _hiddenChildren)
            {
                if (child != null)
                {
                    child.SetActive(false);
                }
            }
            _canvasRoot.SetActive(true);
            _selected = 0;
            ShowSelection();
            _enabledAt = Time.unscaledTime;
            HideSongHeader();

            var entries = new List<NavigationScheme.Entry>
            {
                new(MenuAction.Up, "Menu.Common.Up", context => MoveBy(-1, context.IsRepeat)),
                new(MenuAction.Down, "Menu.Common.Down", context => MoveBy(1, context.IsRepeat)),
                new(MenuAction.Green, "Menu.Common.Confirm", Confirm),
            };
            if (!_failed)
            {
                entries.Add(new NavigationScheme.Entry(MenuAction.Red, "Menu.Common.Back", () => Choose(PauseChoice.Resume)));
            }
            Navigator.Instance.PushScheme(new NavigationScheme(entries, false));
            _schemePushed = true;
        }

        private void OnDisable()
        {
            if (_schemePushed)
            {
                _schemePushed = false;
                Navigator.Instance?.PopScheme();
            }
            if (_canvasRoot != null)
            {
                _canvasRoot.SetActive(false);
            }
            if (_hiddenHeader != null)
            {
                _hiddenHeader.SetActive(true);
                _hiddenHeader = null;
            }
        }

        private void OnDestroy()
        {
            if (_canvasRoot != null)
            {
                Destroy(_canvasRoot);
            }
        }

        private bool InputBlocked => _failed && Time.unscaledTime - _enabledAt < FailInputDelay;

        private void MoveBy(int delta, bool held)
        {
            if (InputBlocked)
            {
                return;
            }
            int next = PauseCardModel.Move(_selected, delta, _choices.Count, held);
            if (next == _selected)
            {
                return; // held at an end: no click
            }
            _selected = next;
            CareerSounds.Play(delta < 0 ? CareerSound.Up : CareerSound.Down);
            ShowSelection();
        }

        private void Confirm()
        {
            if (InputBlocked || _choices == null || _choices.Count == 0)
            {
                return;
            }
            Choose(_choices[_selected]);
        }

        private void Choose(PauseChoice choice)
        {
            if (InputBlocked)
            {
                return;
            }
            CareerSounds.Play(CareerSound.Select);
            switch (choice)
            {
                case PauseChoice.Resume:      _pause.Back(); break;
                case PauseChoice.Retry:       _pause.Restart(); break;
                case PauseChoice.SaveReplay:  _pause.SaveReplay(); break;
                case PauseChoice.BackToVenue: _pause.BackToLibrary(); break;
            }
        }

        private void ShowSelection()
        {
            for (int i = 0; i < _labels.Count; i++)
            {
                _labels[i].color = i == _selected ? GarageDays.Red : GarageDays.DarkText;
            }
            if (_labels.Count == 0)
            {
                return;
            }

            var row = (RectTransform) _labels[_selected].transform.parent;
            float textWidth = Mathf.Min(_labels[_selected].GetPreferredValues().x, row.rect.width);
            // Ring around the label, pointer just left of it; both sit in the same content space as the rows.
            _ring.SetParent(row.parent, false);
            _ring.anchorMin = _ring.anchorMax = row.anchorMin;
            _ring.pivot = new Vector2(0.5f, 0.5f);
            _ring.sizeDelta = new Vector2(textWidth + 70, RowHeight + 10);
            _ring.anchoredPosition = row.anchoredPosition + new Vector2(textWidth / 2f - row.sizeDelta.x / 2f, 0);
            _ring.SetSiblingIndex(row.GetSiblingIndex());

            _pointer.anchorMin = _pointer.anchorMax = row.anchorMin;
            _pointer.sizeDelta = new Vector2(40, RowHeight);
            _pointer.anchoredPosition = row.anchoredPosition + new Vector2(-row.sizeDelta.x / 2f - 30, 0);
        }

        private void HideSongHeader()
        {
            var manager = FindAnyObjectByType<PauseMenuManager>();
            var header = manager != null ? manager.CareerSongHeader : null;
            // Never hide a container that also holds this menu.
            if (header != null && header.activeSelf && !transform.IsChildOf(header.transform))
            {
                header.SetActive(false);
                _hiddenHeader = header;
            }
        }

        private void Restore()
        {
            foreach (var child in _hiddenChildren)
            {
                if (child != null)
                {
                    child.SetActive(true);
                }
            }
            _hiddenChildren.Clear();
            if (_canvasRoot != null)
            {
                Destroy(_canvasRoot);
                _canvasRoot = null;
            }
        }

        /// <summary>Places by top-left corner and size inside a parent stretched over the card.</summary>
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x + width / 2f, -(y + height / 2f));
        }

        private static void Warn(Exception e)
        {
            if (_warned)
            {
                return;
            }
            _warned = true;
            YargLogger.LogWarning($"Career: could not draw the pause card; YARG's menu is used. {e.Message}");
        }
    }
}
