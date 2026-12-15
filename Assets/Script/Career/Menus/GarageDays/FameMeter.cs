using System;
using TMPro;
using UnityEngine;
using YARG.Career.Model;
using YARG.Career.Progression;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The fame meter shared by the tour map, the fame page and the gig report: "FAME", an ink track with a red
    /// fill and a mark at the goal venue's requirement, and the numbers under it.
    /// </summary>
    public sealed class FameMeter
    {
        public RectTransform Root { get; private set; }
        private RectTransform _fill;
        private RectTransform _mark;
        private TextMeshProUGUI _text;

        /// <summary>Builds a hidden meter <paramref name="width"/> wide (74 tall); place <see cref="Root"/> with GarageDays.At.</summary>
        public static FameMeter Build(Transform parent, Color textColor, float width)
        {
            var m = new FameMeter();
            m.Root = CareerMenus.NewRect("FameMeter", parent);
            m.Root.sizeDelta = new Vector2(width, 74);
            var label = GarageDays.Hand(m.Root, "FAME", 30, textColor);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(label.rectTransform, 0, 0, 110, 40);

            var track = CareerMenus.NewImage("Track", m.Root, GarageDays.Input);
            track.raycastTarget = false;
            GarageDays.At(track.rectTransform, 120, 13, width - 180, 14);
            var fill = CareerMenus.NewImage("Fill", track.rectTransform, GarageDays.Red);
            fill.raycastTarget = false;
            m._fill = fill.rectTransform;
            m._fill.anchorMin = Vector2.zero;
            m._fill.anchorMax = new Vector2(0, 1);
            m._fill.offsetMin = m._fill.offsetMax = Vector2.zero;
            var mark = CareerMenus.NewImage("Mark", track.rectTransform, GarageDays.Ink);
            mark.raycastTarget = false;
            m._mark = mark.rectTransform;
            m._mark.anchorMin = m._mark.anchorMax = new Vector2(0, 0.5f);
            m._mark.sizeDelta = new Vector2(5, 28);

            m._text = GarageDays.Text("Numbers", m.Root, GarageDays.TypeFont, 22, textColor);
            m._text.alignment = TextAlignmentOptions.MidlineLeft;
            m._text.textWrappingMode = TextWrappingModes.NoWrap;
            GarageDays.At(m._text.rectTransform, 120, 36, width - 120, 34);
            m.Root.gameObject.SetActive(false);
            return m;
        }

        public void SetActive(bool active)
        {
            if (Root != null)
            {
                Root.gameObject.SetActive(active);
            }
        }

        /// <summary>The band's fame against the venue it is working toward now.</summary>
        public void Show(CareerSave save)
        {
            Show(save, Fame.BandFame(save), Fame.NextGoalTier(save), false);
        }

        /// <summary>
        /// <paramref name="fame"/> against <paramref name="goal"/> (-1: no venue left). <paramref name="reached"/>
        /// marks a venue this gig just opened: a full bar and "enough for {venue}!".
        /// </summary>
        public void Show(CareerSave save, int fame, int goal, bool reached)
        {
            if (Root == null)
            {
                return;
            }
            Root.gameObject.SetActive(true);
            _text.text = Line(save, fame, goal, reached);
            if (goal < 0 || goal >= save.Tiers.Count)
            {
                _fill.anchorMax = new Vector2(1, 1);
                _mark.gameObject.SetActive(false);
                return;
            }

            // The track runs past the requirement so its mark reads as a line to cross, not the end of the bar.
            int required = Fame.Required(save, goal);
            float max = Mathf.Max(required * 1.25f, fame, 1f);
            _fill.anchorMax = new Vector2(reached ? 1f : Mathf.Clamp01(fame / max), 1);
            _mark.gameObject.SetActive(!reached);
            _mark.anchorMin = _mark.anchorMax = new Vector2(Mathf.Clamp01(required / max), 0.5f);
            _mark.anchoredPosition = Vector2.zero;
        }

        /// <summary>"{fame} / {required}  ·  need N more for {venue}" (the need in red), or the reached wording.</summary>
        public static string Line(CareerSave save, int fame, int goal, bool reached)
        {
            if (goal < 0 || goal >= save.Tiers.Count)
            {
                return $"{fame} fame";
            }
            int required = Fame.Required(save, goal);
            string venue = save.Tiers[goal].Name;
            if (reached)
            {
                return $"{fame} / {required}  ·  enough for {venue}!";
            }
            return fame >= required
                ? $"{fame} / {required}  ·  enough for {venue}"
                : $"{fame} / {required}  ·  <color=#{ColorUtility.ToHtmlStringRGB(GarageDays.Red)}>need {Math.Max(0, required - fame)} more for {venue}</color>";
        }
    }
}
