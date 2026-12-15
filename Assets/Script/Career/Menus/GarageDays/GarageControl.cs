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
    /// A Garage Days focusable item for YARG's navigation: a hand-drawn outline and a slight scale-up
    /// when selected, an ink "stamp" when its value changes. Green or a mouse click calls
    /// <see cref="OnConfirm"/>; the menu's Left/Right call <see cref="OnLeft"/>/<see cref="OnRight"/>
    /// (null on items that aren't selectors).
    /// </summary>
    public class GarageControl : NavigatableBehaviour
    {
        private const float FocusScale = 1.04f;
        private const float FocusSeconds = 0.12f;
        private const float StampSeconds = 0.15f;

        public Action OnConfirm;
        public Action OnLeft;
        public Action OnRight;

        /// <summary>The part that scales on focus.</summary>
        public RectTransform Visual;

        /// <summary>The hand-drawn focus outline (shown while selected).</summary>
        public Image Outline;

        /// <summary>The text that gets the stamp effect.</summary>
        public TextMeshProUGUI StampTarget;

        public bool IsSelector => OnLeft != null || OnRight != null;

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
