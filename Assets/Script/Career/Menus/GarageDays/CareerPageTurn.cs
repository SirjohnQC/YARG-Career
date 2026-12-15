using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using YARG.Career.Pages;
using YARG.Core.Logging;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The scrapbook page turn between career screens. Captures the leaving screen at end of frame, lays the
    /// picture over everything, runs the menu switch underneath, then turns the picture away: forward folds it
    /// to the left spine, back sweeps the arriving page in from the spine. Any menu press finishes a turn at once.
    /// </summary>
    public class CareerPageTurn : MonoBehaviour
    {
        private const float EdgeWidth = 60f;

        public static CareerPageTurn Instance { get; private set; }

        private GameObject _root;
        private RectMask2D _clip;
        private RawImage _page;
        private Image _shade;
        private Image _edge;
        private Texture2D _edgeTexture;

        private Coroutine _running;
        private Action _pendingSwap;
        private Texture2D _shot;
        private bool _subscribed;

        public static CareerPageTurn Create(Transform parent)
        {
            var go = new GameObject("CareerPageTurn", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            var turn = go.AddComponent<CareerPageTurn>();
            turn.BuildVisuals();
            Instance = turn;
            return turn;
        }

        private void BuildVisuals()
        {
            _root = Full(new GameObject("Root", typeof(RectTransform)).transform as RectTransform, transform).gameObject;

            var clip = Full(new GameObject("Clip", typeof(RectTransform)).transform as RectTransform, _root.transform);
            _clip = clip.gameObject.AddComponent<RectMask2D>();

            _page = new GameObject("Page", typeof(RectTransform)).AddComponent<RawImage>();
            Full(_page.rectTransform, clip);
            _page.rectTransform.pivot = new Vector2(0f, 0.5f);
            _page.raycastTarget = false;

            _shade = new GameObject("Shade", typeof(RectTransform)).AddComponent<Image>();
            Full(_shade.rectTransform, _page.rectTransform);
            _shade.color = new Color(0f, 0f, 0f, 0f);
            _shade.raycastTarget = false;

            // Black on the left fading to clear: the shadow the moving edge casts on the page to its right.
            _edgeTexture = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
            {
                float a = 1f - x / 63f;
                _edgeTexture.SetPixel(x, 0, new Color(0f, 0f, 0f, a * a));
            }
            _edgeTexture.Apply();
            _edge = new GameObject("Edge", typeof(RectTransform)).AddComponent<Image>();
            _edge.transform.SetParent(_root.transform, false);
            _edge.sprite = Sprite.Create(_edgeTexture, new Rect(0, 0, 64, 1), new Vector2(0f, 0.5f));
            _edge.raycastTarget = false;
            var e = _edge.rectTransform;
            e.anchorMin = new Vector2(0f, 0f);
            e.anchorMax = new Vector2(0f, 1f);
            e.pivot = new Vector2(0f, 0.5f);
            e.sizeDelta = new Vector2(EdgeWidth, 0f);

            _root.SetActive(false);
        }

        private static RectTransform Full(RectTransform rect, Transform parent)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void Start()
        {
            Subscribe();
        }

        private void Subscribe()
        {
            if (_subscribed || Navigator.Instance == null)
            {
                return;
            }
            Navigator.Instance.NavigationEvent += OnNavigation;
            _subscribed = true;
        }

        private void OnNavigation(NavigationContext context)
        {
            Finish();
        }

        /// <summary>Plays the page sound and turns the page around <paramref name="swap"/> (the menu switch).</summary>
        public void Turn(bool forward, Action swap)
        {
            Finish();
            Subscribe();
            CareerSounds.Play(CareerSound.PageTurn);
            if (!isActiveAndEnabled)
            {
                swap?.Invoke();
                return;
            }
            _pendingSwap = swap;
            _running = StartCoroutine(Run(forward));
        }

        /// <summary>Ends a turn in flight at once. A swap still waiting on its capture runs now, unanimated.</summary>
        public void Finish()
        {
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }
            RunPendingSwap();
            Hide();
        }

        private IEnumerator Run(bool forward)
        {
            yield return new WaitForEndOfFrame();

            try
            {
                _shot = ScreenCapture.CaptureScreenshotAsTexture();
            }
            catch (Exception ex)
            {
                YargLogger.LogFormatWarning("Career: page turn skipped: {0}", ex.Message);
                _shot = null;
            }

            if (_shot != null)
            {
                _page.texture = _shot;
                Apply(forward, 0f);
                _root.SetActive(true);
            }
            RunPendingSwap();
            if (_shot == null)
            {
                _running = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < PageTurnCurve.Seconds)
            {
                Apply(forward, elapsed / PageTurnCurve.Seconds);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            _running = null;
            Hide();
        }

        private void RunPendingSwap()
        {
            var swap = _pendingSwap;
            _pendingSwap = null;
            if (swap == null)
            {
                return;
            }
            try
            {
                swap();
            }
            catch (Exception ex)
            {
                Hide();
                YargLogger.LogException(ex, "Career: menu switch failed during a page turn");
            }
        }

        private void Apply(bool forward, float t)
        {
            float f = PageTurnCurve.Fold(t);
            float width = ((RectTransform) _clip.transform).rect.width;
            float edgeX;
            if (forward)
            {
                _page.rectTransform.localScale = new Vector3(1f - f, 1f, 1f);
                _shade.color = new Color(0f, 0f, 0f, PageTurnCurve.PageShade(t));
                _clip.padding = Vector4.zero;
                edgeX = (1f - f) * width;
            }
            else
            {
                _page.rectTransform.localScale = Vector3.one;
                _shade.color = new Color(0f, 0f, 0f, 0f);
                _clip.padding = new Vector4(f * width, 0f, 0f, 0f);
                edgeX = f * width;
            }
            _edge.rectTransform.anchoredPosition = new Vector2(edgeX, 0f);
            _edge.color = new Color(1f, 1f, 1f, PageTurnCurve.SpineShade(t) / PageTurnCurve.MaxShade);
        }

        private void Hide()
        {
            if (_root != null)
            {
                _root.SetActive(false);
            }
            if (_page != null)
            {
                _page.texture = null;
                _page.rectTransform.localScale = Vector3.one;
            }
            if (_clip != null)
            {
                _clip.padding = Vector4.zero;
            }
            if (_shot != null)
            {
                Destroy(_shot);
                _shot = null;
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && Navigator.Instance != null)
            {
                Navigator.Instance.NavigationEvent -= OnNavigation;
            }
            _pendingSwap = null;
            Hide();
            if (_edge != null && _edge.sprite != null)
            {
                Destroy(_edge.sprite);
            }
            if (_edgeTexture != null)
            {
                Destroy(_edgeTexture);
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
