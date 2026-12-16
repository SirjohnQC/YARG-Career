using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// A Garage Days focusable item for YARG's navigation: a hand-drawn outline (red tape on index cards)
    /// and a slight scale-up when selected, an ink "stamp" when its value changes. Green or a mouse click calls
    /// <see cref="OnConfirm"/>; the menu's Left/Right call <see cref="OnLeft"/>/<see cref="OnRight"/>
    /// (null on items that aren't selectors).
    /// </summary>
    public class GarageControl : NavigatableBehaviour
    {
        private const float FocusScale = 1.04f;
        private const float FocusSeconds = 0.12f;
        private const float StampSeconds = 0.15f;

        public Action OnConfirm;

        /// <summary>The career sound played on confirm (setlist songs use SelectGig).</summary>
        public CareerSound ConfirmSound = CareerSound.Select;

        /// <summary>True when confirming opens another career page: the page turn's sound plays instead.</summary>
        public bool OpensPage;
        public Action OnLeft;
        public Action OnRight;

        /// <summary>The part that scales on focus.</summary>
        public RectTransform Visual;

        /// <summary>The hand-drawn focus outline (shown while selected).</summary>
        public Image Outline;

        /// <summary>
        /// Tape that turns red while selected, in place of the outline (index cards: a dark outline is lost on
        /// the dark backdrop).
        /// </summary>
        public Image FocusTape;

        private Color _tapeIdle;
        private static readonly Color TapeSelected = new Color(GarageDays.Red.r, GarageDays.Red.g, GarageDays.Red.b, 0.95f);

        /// <summary>The text that gets the stamp effect.</summary>
        public TextMeshProUGUI StampTarget;

        public bool IsSelector => OnLeft != null || OnRight != null;

        /// <summary>The handlers play their own sound (e.g. per difficulty), so Left/Right and Confirm stay quiet.</summary>
        public bool PlaysOwnSounds;

        /// <summary>The menu's Left/Right on a control: its handler, with the career sound when it has one.</summary>
        public static void Step(GarageControl control, bool right)
        {
            var handler = control == null ? null : right ? control.OnRight : control.OnLeft;
            if (handler == null)
            {
                return;
            }
            if (!control.PlaysOwnSounds)
            {
                CareerSounds.Play(right ? CareerSound.Right : CareerSound.Left);
            }
            handler();
        }

        protected override void Awake()
        {
            // The base Awake drives a serialized selected-visual, which code-built items don't have.
            ShowSelected(Selected, false);
        }

        protected override void OnSelectionChanged(bool selected)
        {
            ShowSelected(selected, true);
        }

        public override void Confirm()
        {
            if (OnConfirm != null && !OpensPage && !PlaysOwnSounds)
            {
                CareerSounds.Play(ConfirmSound);
            }
            OnConfirm?.Invoke();
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            Confirm();
        }

        /// <summary>Ink-stamp the value text: it lands big and faint, then settles.</summary>
        public void Stamp()
        {
            if (StampTarget == null || !isActiveAndEnabled)
            {
                return;
            }
            var t = StampTarget.transform;
            t.DOKill();
            StampTarget.DOKill();
            t.localScale = Vector3.one * 1.2f;
            StampTarget.alpha = 0f;
            t.DOScale(1f, StampSeconds).SetEase(Ease.OutBack).SetUpdate(true);
            StampTarget.DOFade(1f, StampSeconds).SetUpdate(true);
        }

        private void ShowSelected(bool selected, bool animate)
        {
            if (Outline != null)
            {
                Outline.gameObject.SetActive(selected);
                Outline.transform.SetAsLastSibling(); // drawn over the item's own decorations
            }
            if (FocusTape != null)
            {
                FocusTape.color = selected ? TapeSelected : _tapeIdle;
            }
            if (Visual == null)
            {
                return;
            }
            Visual.DOKill();
            float scale = selected ? FocusScale : 1f;
            if (animate && isActiveAndEnabled)
            {
                Visual.DOScale(scale, FocusSeconds).SetEase(Ease.OutQuad).SetUpdate(true);
            }
            else
            {
                Visual.localScale = Vector3.one * scale;
            }
        }

        private void OnDisable()
        {
            if (Visual != null)
            {
                Visual.DOKill();
                Visual.localScale = Vector3.one * (Selected ? FocusScale : 1f);
            }
            if (StampTarget != null)
            {
                StampTarget.transform.DOKill();
                StampTarget.DOKill();
                StampTarget.transform.localScale = Vector3.one;
                StampTarget.alpha = 1f;
            }
        }

        // ---- Factories. Each returns an unplaced control; the menu positions it. ----

        private static GarageControl Make(string name, Transform parent, Color background, out Image body)
        {
            var rect = CareerMenus.NewRect(name, parent);
            body = rect.gameObject.AddComponent<Image>();
            body.color = background;
            body.raycastTarget = true; // clicks select and confirm, like YARG's own buttons

            var control = rect.gameObject.AddComponent<GarageControl>();
            control.Visual = rect;

            var outline = GarageDays.Img("FocusOutline", rect, "scribble_outline", GarageDays.DarkText,
                GarageDays.DarkText, Image.Type.Sliced);
            GarageDays.Stretch(outline.rectTransform, -16, -14, -16, -14);
            if (outline.sprite == null)
            {
                // No outline art: a plain frame would hide the field, so show a thin bar under it instead.
                CareerMenus.Place(outline.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, -10), new Vector2(0, -4));
            }
            outline.gameObject.SetActive(false);
            control.Outline = outline;
            return control;
        }

        /// <summary>An aged-paper strip holding handwritten text, with a red marker underline.</summary>
        public static GarageControl TextStrip(Transform parent, string name, out TextMeshProUGUI value)
        {
            var control = Make(name, parent, GarageDays.Input, out _);

            var underline = GarageDays.Img("Underline", control.transform, "underline", GarageDays.Red, GarageDays.Red);
            CareerMenus.Place(underline.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(16, 4), new Vector2(-16, 20));

            value = GarageDays.Hand(control.transform, "", 44, GarageDays.DarkText);
            value.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.Stretch(value.rectTransform, 22, 10, 22, 4);
            control.StampTarget = value;
            return control;
        }

        /// <summary>
        /// One rough label per option, charcoal; the selected one turns faded red. Call the returned
        /// <paramref name="select"/> with an option index to show it.
        /// </summary>
        public static GarageControl ChoiceRow(Transform parent, string name, IReadOnlyList<string> options,
            out Action<int> select)
        {
            var control = Make(name, parent, Color.clear, out _);
            var layout = control.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var chips = new Image[options.Count];
            var labels = new TextMeshProUGUI[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                var chip = CareerMenus.NewImage(options[i], control.transform, GarageDays.Charcoal);
                // Slightly crooked, never the same twice in a row.
                chip.rectTransform.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? -1f : 1f) * (0.8f + 0.4f * (i % 3)));
                var grain = GarageDays.Img("Grain", chip.transform, "grain", new Color(1, 1, 1, 0.18f), Color.clear,
                    Image.Type.Tiled);
                GarageDays.Stretch(grain.rectTransform);
                var label = GarageDays.Text("Text", chip.transform, GarageDays.TitleFont, 34, GarageDays.Paper);
                label.text = options[i];
                label.fontStyle = FontStyles.UpperCase;
                label.alignment = TextAlignmentOptions.Center;
                GarageDays.Stretch(label.rectTransform, 8, 0, 8, 0);
                chips[i] = chip;
                labels[i] = label;
            }

            // The outline is laid out by the group too unless it opts out.
            control.Outline.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            select = index =>
            {
                for (int i = 0; i < chips.Length; i++)
                {
                    chips[i].color = i == index ? GarageDays.Red : GarageDays.Charcoal;
                }
                control.StampTarget = index >= 0 && index < labels.Length ? labels[index] : null;
            };
            return control;
        }

        /// <summary>A dark strip with cream text between arrows.</summary>
        public static GarageControl ArrowSelector(Transform parent, string name, out TextMeshProUGUI value)
        {
            var control = Make(name, parent, GarageDays.Charcoal, out _);
            var grain = GarageDays.Img("Grain", control.transform, "grain", new Color(1, 1, 1, 0.18f), Color.clear,
                Image.Type.Tiled);
            GarageDays.Stretch(grain.rectTransform);

            var left = GarageDays.Text("Left", control.transform, GarageDays.TitleFont, 40, GarageDays.Red);
            left.text = "<";
            left.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.Stretch(left.rectTransform, 24, 0, 24, 0);

            var right = GarageDays.Text("Right", control.transform, GarageDays.TitleFont, 40, GarageDays.Red);
            right.text = ">";
            right.alignment = TextAlignmentOptions.MidlineRight;
            GarageDays.Stretch(right.rectTransform, 24, 0, 24, 0);

            value = GarageDays.Text("Value", control.transform, GarageDays.TitleFont, 38, GarageDays.Paper);
            value.fontStyle = FontStyles.UpperCase;
            value.characterSpacing = 6;
            value.alignment = TextAlignmentOptions.Center;
            GarageDays.Stretch(value.rectTransform, 70, 0, 70, 0);
            control.StampTarget = value;
            return control;
        }

        /// <summary>The big angular, distressed faded-red action button.</summary>
        public static GarageControl StampButton(Transform parent, string name, string text)
        {
            var control = Make(name, parent, GarageDays.Red, out var body);
            body.rectTransform.localRotation = Quaternion.Euler(0, 0, -1f);

            var wear = GarageDays.Img("Wear", control.transform, "grain", new Color(GarageDays.Charcoal.r,
                GarageDays.Charcoal.g, GarageDays.Charcoal.b, 0.55f), Color.clear, Image.Type.Tiled);
            GarageDays.Stretch(wear.rectTransform);
            var dots = GarageDays.Img("Halftone", control.transform, "halftone", new Color(0, 0, 0, 0.12f), Color.clear,
                Image.Type.Tiled);
            GarageDays.Stretch(dots.rectTransform);

            // Clipped corners: two charcoal wedges make the edges angular instead of square.
            Wedge(control.transform, new Vector2(0, 1), 45f);
            Wedge(control.transform, new Vector2(1, 0), 45f);

            var label = GarageDays.Text("Text", control.transform, GarageDays.TitleFont, 50, GarageDays.Paper);
            label.text = text;
            label.fontStyle = FontStyles.Italic | FontStyles.UpperCase;
            label.alignment = TextAlignmentOptions.Center;
            label.characterSpacing = 4;
            GarageDays.Stretch(label.rectTransform, 20, 0, 20, 0);
            control.StampTarget = label;
            return control;
        }

        /// <summary>
        /// A taped index card: a handwritten title, a typed body and a slot (bottom-right) for a thumbnail.
        /// </summary>
        public static GarageControl IndexCard(Transform parent, string name, out TextMeshProUGUI title,
            out TextMeshProUGUI body, out RectTransform thumb)
        {
            var control = Make(name, parent, GarageDays.PhotoWhite, out var card);
            var shadow = CareerMenus.NewImage("Shadow", control.transform, new Color(0, 0, 0, 0.45f));
            GarageDays.Stretch(shadow.rectTransform, 10, -14, -10, 14);
            shadow.transform.SetAsFirstSibling();
            // The card body is the control's own image; give it the paper grain and ruled lines.
            card.sprite = GarageDays.LoadSprite("paper");
            card.type = Image.Type.Tiled;
            card.color = card.sprite != null ? new Color(1f, 1f, 1f, 1f) : GarageDays.PhotoWhite;
            for (int i = 0; i < 9; i++)
            {
                var line = CareerMenus.NewImage("Rule", control.transform, new Color(0.35f, 0.47f, 0.6f, 0.22f));
                CareerMenus.Place(line.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(24, -150 - i * 44), new Vector2(-24, -148 - i * 44));
            }
            var margin = CareerMenus.NewImage("Margin", control.transform, new Color(GarageDays.Red.r, GarageDays.Red.g,
                GarageDays.Red.b, 0.35f));
            CareerMenus.Place(margin.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(70, 0), new Vector2(72, 0));

            var tape = GarageDays.Tape(control.transform, -3f);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1f);
            tape.anchoredPosition = new Vector2(0, 4);
            // Selection shows as red tape (plus the focus scale), not the dark outline.
            Destroy(control.Outline.gameObject);
            control.Outline = null;
            control.FocusTape = tape.GetComponent<Image>();
            control._tapeIdle = control.FocusTape.color;
            control.FocusTape.color = control.Selected ? TapeSelected : control._tapeIdle;

            title = GarageDays.Text("Title", control.transform, GarageDays.HandFont, 50, GarageDays.DarkText);
            title.alignment = TextAlignmentOptions.TopLeft;
            title.enableAutoSizing = true;
            title.fontSizeMin = 26;
            title.fontSizeMax = 50;
            CareerMenus.Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(90, -140), new Vector2(-28, -44));

            body = GarageDays.Text("Body", control.transform, GarageDays.TypeFont, 26, GarageDays.DarkText);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Truncate;
            body.lineSpacing = 18;
            CareerMenus.Place(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(90, 30), new Vector2(-28, -160));
            control.StampTarget = title;

            thumb = CareerMenus.NewRect("Thumb", control.transform);
            thumb.anchorMin = thumb.anchorMax = new Vector2(1, 0);
            thumb.pivot = new Vector2(1, 0);
            thumb.sizeDelta = new Vector2(170, 200);
            thumb.anchoredPosition = new Vector2(-26, 26);
            return control;
        }

        /// <summary>One line of a handwritten setlist: label on the left, a slot for stars on the right.</summary>
        public static GarageControl SetlistRow(Transform parent, string name, out TextMeshProUGUI label,
            out RectTransform starsSlot)
        {
            var control = Make(name, parent, new Color(GarageDays.Input.r, GarageDays.Input.g, GarageDays.Input.b, 0f), out _);
            label = GarageDays.Text("Label", control.transform, GarageDays.HandFont, 38, GarageDays.DarkText);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.Stretch(label.rectTransform, 12, 0, 230, 0);
            control.StampTarget = label;

            starsSlot = CareerMenus.NewRect("Stars", control.transform);
            starsSlot.anchorMin = starsSlot.anchorMax = new Vector2(1, 0.5f);
            starsSlot.pivot = new Vector2(1, 0.5f);
            starsSlot.sizeDelta = new Vector2(210, 40);
            starsSlot.anchoredPosition = new Vector2(-8, 0);
            return control;
        }

        /// <summary>
        /// A stop on the tour map: a pinned mini Polaroid (photo or an undeveloped frame) with the venue name
        /// in marker under it. <paramref name="badge"/> (under the name) takes stars or a LOCKED stamp.
        /// The control is 200×250; its centre is the pin.
        /// </summary>
        public static GarageControl Pin(Transform parent, string name, Sprite photo, string label, out RectTransform badge)
        {
            var control = Make(name, parent, new Color(0, 0, 0, 0f), out _);
            control.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 250);

            var frame = CareerMenus.NewImage("Frame", control.transform, GarageDays.PhotoWhite);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            frame.rectTransform.sizeDelta = new Vector2(124, 140);
            frame.rectTransform.anchoredPosition = new Vector2(0, -76);
            frame.rectTransform.localRotation = Quaternion.Euler(0, 0, ((name.GetHashCode() & 7) - 3.5f) * 1.2f);
            var shade = CareerMenus.NewImage("Shadow", frame.transform, new Color(0, 0, 0, 0.4f));
            GarageDays.Stretch(shade.rectTransform, 5, -7, -5, 7);
            shade.transform.SetAsFirstSibling();
            var pic = CareerMenus.NewImage("Photo", frame.transform, photo != null ? Color.white : GarageDays.Charcoal);
            pic.sprite = photo;
            pic.preserveAspect = photo != null;
            GarageDays.Stretch(pic.rectTransform, 8, 24, 8, 8);
            if (photo == null)
            {
                var q = GarageDays.Text("Unknown", pic.transform, GarageDays.HandFont, 44,
                    new Color(GarageDays.Paper.r, GarageDays.Paper.g, GarageDays.Paper.b, 0.6f));
                q.text = "?";
                q.alignment = TextAlignmentOptions.Center;
                GarageDays.Stretch(q.rectTransform);
            }
            var pinHead = GarageDays.Img("Pin", frame.transform, "pin", Color.white, GarageDays.Red);
            pinHead.rectTransform.anchorMin = pinHead.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            pinHead.rectTransform.sizeDelta = new Vector2(40, 40);
            pinHead.rectTransform.anchoredPosition = new Vector2(4, -6);

            var text = GarageDays.Text("Name", control.transform, GarageDays.HandFont, 30, GarageDays.DarkText);
            text.text = label;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18;
            text.fontSizeMax = 30;
            CareerMenus.Place(text.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(-10, 50), new Vector2(10, 98));
            control.StampTarget = text;

            badge = CareerMenus.NewRect("Badge", control.transform);
            CareerMenus.Place(badge, Vector2.zero, new Vector2(1, 0), new Vector2(20, 6), new Vector2(-20, 46));

            // Selection on the map is a red marker circle around the photo, not a frame around the whole pin.
            var ring = GarageDays.LoadSprite("scribble_ring");
            if (ring != null)
            {
                var outline = control.Outline;
                outline.sprite = ring;
                outline.type = Image.Type.Simple;
                outline.color = GarageDays.Red;
                outline.rectTransform.anchorMin = outline.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                outline.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                outline.rectTransform.sizeDelta = new Vector2(200, 206);
                outline.rectTransform.anchoredPosition = new Vector2(0, -76);
            }
            return control;
        }

        private static void Wedge(Transform parent, Vector2 corner, float degrees)
        {
            var wedge = CareerMenus.NewImage("Corner", parent, GarageDays.Charcoal);
            var rect = wedge.rectTransform;
            rect.anchorMin = corner;
            rect.anchorMax = corner;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(34, 34);
            rect.anchoredPosition = Vector2.zero;
            rect.localRotation = Quaternion.Euler(0, 0, degrees);
        }
    }
}
