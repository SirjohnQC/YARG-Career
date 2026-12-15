using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using YARG.Career.Progression;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The road drawn on the tour map along <see cref="TourRoute"/>: a solid red marker line up to
    /// <see cref="Reach"/> (0..1 along the road) and a dashed pencil line beyond it. Built from short
    /// image segments spaced by pixels, so the look holds at any map size. Never takes raycasts.
    /// </summary>
    public class RouteLine : MonoBehaviour
    {
        private const float SolidStep = 24f;
        private const float SolidHeight = 14f;
        private const float DashStep = 30f;
        private const float DashWidth = 18f;
        private const float DashHeight = 6f;

        private readonly List<(Image Image, float T)> _solid = new();
        private readonly List<(Image Image, float T)> _dashes = new();
        private float _reach = -1f;

        /// <summary>How far along the road (0..1) the solid line runs.</summary>
        public float Reach
        {
            get => _reach;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(value, _reach))
                {
                    return;
                }
                _reach = value;
                foreach (var (image, t) in _solid)
                {
                    image.enabled = t <= value;
                }
                foreach (var (image, t) in _dashes)
                {
                    image.enabled = t > value;
                }
            }
        }

        /// <summary>Lays the road over <paramref name="area"/> (stretched to fill it).</summary>
        public static RouteLine Create(RectTransform area)
        {
            var rect = CareerMenus.NewRect("Route", area);
            GarageDays.Stretch(rect);
            var line = rect.gameObject.AddComponent<RouteLine>();

            Canvas.ForceUpdateCanvases();
            var size = area.rect.size;
            if (size.x < 1f || size.y < 1f)
            {
                size = new Vector2(1000f, 700f);
            }

            // Arc length in pixels, measured coarsely, decides how many pieces each line gets.
            const int probe = 200;
            float length = 0f;
            var prev = ToPixels(TourRoute.PointAt(0f), size);
            for (int i = 1; i <= probe; i++)
            {
                var p = ToPixels(TourRoute.PointAt(i / (float) probe), size);
                length += Vector2.Distance(prev, p);
                prev = p;
            }

            var marker = GarageDays.LoadSprite("marker_stroke");
            var dash = GarageDays.LoadSprite("dash_stroke");
            var pencil = new Color(GarageDays.DarkText.r, GarageDays.DarkText.g, GarageDays.DarkText.b, 0.55f);

            int dashCount = Mathf.Max(2, Mathf.RoundToInt(length / DashStep));
            for (int i = 0; i < dashCount; i++)
            {
                float t = (i + 0.5f) / dashCount;
                line._dashes.Add((line.Segment("Dash", rect, size, t, 0.5f / dashCount, DashWidth, DashHeight, dash, pencil), t));
            }

            int solidCount = Mathf.Max(2, Mathf.RoundToInt(length / SolidStep));
            for (int i = 0; i < solidCount; i++)
            {
                float t = (i + 0.5f) / solidCount;
                float span = SolidStep + 4f; // overlap so the marker reads as one stroke
                line._solid.Add((line.Segment("Marker", rect, size, t, 0.5f / solidCount, span, SolidHeight, marker,
                    GarageDays.Red), t));
            }

            line.Reach = 0f;
            return line;
        }

        /// <summary>Inks the pencil dashes between <paramref name="from"/> and <paramref name="to"/> red: a road closed for now.</summary>
        public void MarkClosed(float from, float to)
        {
            var ink = new Color(GarageDays.Red.r, GarageDays.Red.g, GarageDays.Red.b, 0.9f);
            foreach (var (image, t) in _dashes)
            {
                if (t > from && t < to)
                {
                    image.color = ink;
                }
            }
        }

        /// <summary>Animates the solid line out to <paramref name="reach"/>.</summary>
        public Tween DrawTo(float reach, float seconds)
        {
            DOTween.Kill(this);
            return DOTween.To(() => Reach, v => Reach = v, Mathf.Clamp01(reach), seconds)
                .SetEase(Ease.InOutSine)
                .SetTarget(this)
                .SetLink(gameObject)
                .SetUpdate(true);
        }

        /// <summary>Puts <paramref name="child"/>'s centre at a road point (0..1, y up) inside <paramref name="area"/>.</summary>
        public static void Place(RectTransform child, RectTransform area, (float X, float Y) p)
        {
            child.anchorMin = child.anchorMax = Vector2.zero;
            child.anchoredPosition = ToPixels(p, area.rect.size);
        }

        private static Vector2 ToPixels((float X, float Y) p, Vector2 size) => new(p.X * size.x, p.Y * size.y);

        private Image Segment(string name, RectTransform parent, Vector2 size, float t, float halfStep, float width,
            float height, Sprite sprite, Color color)
        {
            var a = ToPixels(TourRoute.PointAt(t - halfStep), size);
            var b = ToPixels(TourRoute.PointAt(t + halfStep), size);
            var image = CareerMenus.NewImage(name, parent, color);
            image.raycastTarget = false;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
            }
            var r = image.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.sizeDelta = new Vector2(width, height);
            r.anchoredPosition = (a + b) * 0.5f;
            var d = b - a;
            r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            return image;
        }
    }
}
