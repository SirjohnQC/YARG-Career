using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YARG.Career.Progression;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The career pages' tab strip: hand-lettered tab labels between "CAREER MODE" and the chapter tag (the
    /// active one in paper with a red underline, the others dimmed, hidden ones not drawn), plus the fame or
    /// star counter just left of the chapter tag. Labels are clickable.
    /// </summary>
    public class CareerTabStrip : MonoBehaviour
    {
        private const float LabelSize = 28;
        private const float CounterGap = 24;
        private static readonly Color Dimmed = new(GarageDays.Paper.r, GarageDays.Paper.g, GarageDays.Paper.b, 0.45f);

        private readonly Dictionary<CareerTab, (TextMeshProUGUI Text, Image Underline)> _labels = new();
        private TextMeshProUGUI _chapter;
        private TextMeshProUGUI _counter;

        /// <summary>Builds the strip on a page whose <see cref="GarageBackdrop"/> is already under <paramref name="parent"/>.</summary>
        public static CareerTabStrip Build(Transform parent, Action<CareerTab> onClick)
        {
            var root = CareerMenus.NewRect("Tabs", parent);
            GarageDays.At(root, 380, 94, 860, 46);
            var strip = root.gameObject.AddComponent<CareerTabStrip>();

            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 44;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            foreach (CareerTab tab in Enum.GetValues(typeof(CareerTab)))
            {
                var text = GarageDays.Hand(root, CareerTabs.Label(tab), LabelSize, Dimmed);
                text.name = tab.ToString();
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.raycastTarget = true;

                var underline = GarageDays.Img("Underline", text.transform, "underline", GarageDays.Red, GarageDays.Red);
                CareerMenus.Place(underline.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(-4, -12), new Vector2(4, 2));
                underline.enabled = false;

                var click = text.gameObject.AddComponent<TabClick>();
                click.Tab = tab;
                click.OnClick = onClick;
                strip._labels[tab] = (text, underline);
            }

            // The counter sits left of the backdrop's chapter tag, in the same lettering, in red.
            var backdrop = parent.GetComponentInChildren<GarageBackdrop>(true);
            strip._chapter = backdrop != null ? backdrop.Chapter : null;
            strip._counter = GarageDays.Text("Counter", strip._chapter != null ? strip._chapter.transform : root,
                GarageDays.TitleFont, 40, GarageDays.Red);
            strip._counter.fontStyle = FontStyles.Italic;
            strip._counter.characterSpacing = 6;
            strip._counter.alignment = TextAlignmentOptions.TopRight;
            var counterRect = strip._counter.rectTransform;
            counterRect.anchorMin = new Vector2(1, 1);
            counterRect.anchorMax = new Vector2(1, 1);
            counterRect.pivot = new Vector2(1, 1);
            counterRect.sizeDelta = new Vector2(600, 56);
            counterRect.anchoredPosition = Vector2.zero;
            return strip;
        }

        /// <summary>Marks <paramref name="active"/>, hides Fame when it doesn't apply, sets the chapter and counter.</summary>
        public void Show(CareerTab active, bool fameApplies, string counter)
        {
            foreach (var (tab, label) in _labels)
            {
                bool visible = tab != CareerTab.Fame || fameApplies;
                label.Text.gameObject.SetActive(visible);
                label.Text.color = tab == active ? GarageDays.Paper : Dimmed;
                label.Underline.enabled = tab == active;
            }

            float chapterWidth = 0;
            if (_chapter != null)
            {
                _chapter.text = CareerTabs.Chapter(active);
                chapterWidth = _chapter.GetPreferredValues(_chapter.text).x;
            }
            _counter.text = string.IsNullOrEmpty(counter) ? "" : counter + "  ·";
            _counter.rectTransform.anchoredPosition = new Vector2(-(chapterWidth + CounterGap), 0);
        }

        private sealed class TabClick : MonoBehaviour, IPointerClickHandler
        {
            public CareerTab Tab;
            public Action<CareerTab> OnClick;

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left)
                {
                    OnClick?.Invoke(Tab);
                }
            }
        }
    }
}
