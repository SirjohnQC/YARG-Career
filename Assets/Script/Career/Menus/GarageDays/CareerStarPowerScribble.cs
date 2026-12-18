using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;

namespace YARG.Career.Menus
{
    /// <summary>
    /// CAREER: the star power moment in a career gig. A red marker draws itself up both edges of the lane,
    /// as if someone outlined the highway by hand, then fades. It replaces YARG's camera dip (which reads
    /// like a miss). Drawn on an overlay canvas in the gameplay scene, so it goes away with the scene.
    /// </summary>
    public static class CareerStarPowerScribble
    {
        private const int SortingOrder = 80; // over the track, under the pause card (90)
        private const float DrawSeconds = 0.24f;
        private const float SecondPassDelay = 0.07f;
        private const float HoldSeconds = 0.55f;
        private const float FadeSeconds = 0.5f;

        // Along the lane: a touch below the strikeline to most of the way up, just outside each edge.
        private const float Bottom = -0.04f;
        private const float Top = 0.88f;
        private const float Outside = 0.03f;

        private static Canvas _canvas;
        private static Sprite _marker;

        public static void Play(HighwayCameraRendering highway, int highwayIndex)
        {
            try
            {
                if (highway == null)
                {
                    return;
                }

                EnsureCanvas();
                float scale = Screen.height / 1080f;

                Edge(highway, highwayIndex, -Outside, scale, 0f);
                Edge(highway, highwayIndex, 1f + Outside, scale, 0.03f);
            }
            catch (System.Exception e)
            {
                YargLogger.LogFormatWarning("Career: star power scribble skipped: {0}", e.Message);
            }
        }

        private static void EnsureCanvas()
        {
            if (_canvas != null)
            {
                return;
            }

            // No scaler: one canvas unit is one screen pixel, so track points drop straight in.
            var root = new GameObject("CareerStarPowerScribble", typeof(RectTransform));
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;
            _marker = GarageDays.LoadSprite("marker_stroke");
        }

        /// <summary>Two marker passes up one edge: a bold one, then a thinner, slightly crooked one.</summary>
        private static void Edge(HighwayCameraRendering highway, int index, float x, float scale, float delay)
        {
            var bottom = highway.GetTrackPositionScreenSpace(index, x, Bottom);
            var top = highway.GetTrackPositionScreenSpace(index, x, Top);
            if (bottom == null || top == null)
            {
                return;
            }

            Stroke(bottom.Value, top.Value, 15f * scale, 0.92f, delay, 0f);
            Stroke(bottom.Value + new Vector2(Random.Range(-5f, 5f), -6f) * scale, top.Value,
                7f * scale, 0.55f, delay + SecondPassDelay, Random.Range(-0.8f, 0.8f));
        }

        private static void Stroke(Vector2 from, Vector2 to, float thickness, float alpha, float delay, float wobble)
        {
            var line = to - from;
            var image = new GameObject("Marker", typeof(RectTransform)).AddComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(_canvas.transform, false);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = from;
            rect.sizeDelta = new Vector2(line.magnitude, thickness);
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg + wobble);

            image.sprite = _marker;
            image.color = new Color(GarageDays.Red.r, GarageDays.Red.g, GarageDays.Red.b, alpha);
            image.raycastTarget = false;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int) Image.OriginHorizontal.Left;
            image.fillAmount = 0f;

            // Scaled time: the pause menu (timeScale 0) freezes the marker mid-stroke.
            DOTween.Sequence()
                .AppendInterval(delay)
                .Append(image.DOFillAmount(1f, DrawSeconds).SetEase(Ease.OutQuad))
                .AppendInterval(HoldSeconds)
                .Append(image.DOFade(0f, FadeSeconds))
                .OnComplete(() => Object.Destroy(image.gameObject))
                .SetLink(image.gameObject);
        }
    }
}
