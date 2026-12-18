using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;

namespace YARG.Career.Menus
{
    /// <summary>
    /// CAREER: the star power moment in a career gig. A red rubber stamp, "ROCK ON!", thuds down beside the lane
    /// with a few ink dots, holds for a second and fades. It replaces YARG's camera dip (which reads like a miss).
    /// Drawn on its own overlay canvas in the gameplay scene, so it goes away with the scene.
    /// </summary>
    public static class CareerStarPowerStamp
    {
        private const int SortingOrder = 80; // over the stage and track, under the pause card (90)
        private const float ThudSeconds = 0.14f;
        private const float HoldSeconds = 0.9f;
        private const float FadeSeconds = 0.45f;

        // Beside the lane: right of the highway, a little above the middle of a 1920x1080 screen.
        private static readonly Vector2 Spot = new(470f, 170f);
        private static readonly Vector2 Size = new(440f, 150f);

        private static GameObject _canvasRoot;
        private static RectTransform _stamp;
        private static CanvasGroup _group;
        private static Sequence _play;

        public static void Play()
        {
            try
            {
                if (_canvasRoot == null)
                {
                    Build();
                }

                _play?.Kill();
                _canvasRoot.SetActive(true);

                // A new tilt and spot each time: a hand-stamped look, never the same twice.
                float tilt = Random.Range(-11f, -5f);
                _stamp.localRotation = Quaternion.Euler(0, 0, tilt);
                _stamp.anchoredPosition = Spot + new Vector2(Random.Range(-20f, 20f), Random.Range(-14f, 14f));
                _stamp.localScale = Vector3.one * 1.7f;
                _group.alpha = 0f;

                _play = DOTween.Sequence()
                    .Append(_stamp.DOScale(1f, ThudSeconds).SetEase(Ease.InQuad))
                    .Join(_group.DOFade(1f, ThudSeconds * 0.6f))
                    .Append(_stamp.DOPunchScale(Vector3.one * 0.06f, 0.18f, 6, 0.6f))
                    .AppendInterval(HoldSeconds)
                    .Append(_group.DOFade(0f, FadeSeconds))
                    .OnComplete(() =>
                    {
                        if (_canvasRoot != null)
                        {
                            _canvasRoot.SetActive(false);
                        }
                    })
                    .SetLink(_canvasRoot);
            }
            catch (System.Exception e)
            {
                YargLogger.LogFormatWarning("Career: star power stamp skipped: {0}", e.Message);
            }
        }

        private static void Build()
        {
            _canvasRoot = new GameObject("CareerStarPowerStamp", typeof(RectTransform));
            var canvas = _canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = _canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _stamp = (RectTransform) new GameObject("Ink", typeof(RectTransform)).transform;
            _stamp.SetParent(_canvasRoot.transform, false);
            _stamp.anchorMin = _stamp.anchorMax = new Vector2(0.5f, 0.5f);
            _stamp.pivot = new Vector2(0.5f, 0.5f);
            _stamp.sizeDelta = Size;
            _group = _stamp.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var text = GarageDays.Stamp(_stamp, "ROCK ON!", 0f);
            text.fontSizeMax = 110;
            GarageDays.Stretch((RectTransform) text.transform.parent);

            // Ink dots flicked off the stamp's edge.
            var ink = new Color(GarageDays.Red.r, GarageDays.Red.g, GarageDays.Red.b, 0.8f);
            Dot(ink, -236, 58, 26);
            Dot(ink, -250, 30, 14);
            Dot(ink, 232, -60, 30);
            Dot(ink, 254, -38, 16);
            Dot(ink, 196, 84, 12);
            Dot(ink, -180, -86, 18);
        }

        private static void Dot(Color ink, float x, float y, float size)
        {
            var dot = GarageDays.Text("Dot", _stamp, GarageDays.HandFont, size * 2.2f, ink);
            dot.text = "•";
            dot.alignment = TextAlignmentOptions.Center;
            dot.raycastTarget = false;
            var rect = dot.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size * 2f, size * 2f);
            rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
