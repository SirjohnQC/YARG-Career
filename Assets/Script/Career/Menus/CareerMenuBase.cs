using System;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;
using YARG.Menu;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// A career menu built in code: a header, a list of main-menu style rows on the profile-list panel,
    /// a details text on the right, and a status line with a progress bar. Driven by the Navigator like
    /// any YARG menu (Up/Down, Green to confirm, Red to go back).
    /// </summary>
    public abstract class CareerMenuBase : MenuObject
    {
        private NavigationGroup _group;
        private RectTransform _list;
        private TextMeshProUGUI _details;
        private TextMeshProUGUI _status;
        private RectTransform _progressRoot;
        private RectTransform _progressFill;

        private readonly Dictionary<NavigatableBehaviour, string> _rowDetails = new();

        private CancellationTokenSource _cts;

        // Written from the thread pool by scans, read on the main thread in Update.
        private volatile float _progress = -1f;

        /// <summary>True while an async step (scan, story) runs; rows and Back ignore input.</summary>
        protected bool Busy { get; set; }

        /// <summary>While busy, lets Back close the menu (cancelling the step). For library scans only.</summary>
        protected bool BackCancelsBusy { get; set; }

        /// <summary>Cancelled when the menu is closed or the scene unloads.</summary>
        protected CancellationToken Lifetime => _cts?.Token ?? CancellationToken.None;

        protected static MenuManager Manager => MenuManager.Instance;

        internal void BuildLayout(string title, NavigationGroup group)
        {
            _group = group;
            _group.SelectionChanged += OnSelectionChanged;

            // Header bar (cloned from the profile list), or a plain title.
            if (CareerMenus.HeaderTemplate != null)
            {
                var header = Instantiate(CareerMenus.HeaderTemplate, transform, false);
                header.name = "Header";
                SetHeaderText(header, title);

                // The cloned back button still calls ProfileList's CloseMenu (a plain PopMenu). Replace its
                // event so a click goes through Back(), which respects Busy (stories, saves in flight).
                foreach (var button in header.GetComponentsInChildren<Button>(true))
                {
                    button.onClick = new Button.ButtonClickedEvent();
                    button.onClick.AddListener(Back);
                }
            }
            else
            {
                var text = CareerMenus.NewText("Header", transform, 56);
                text.text = title;
                text.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                CareerMenus.Place(text.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -150), new Vector2(-60, -40));
            }

            // The list panel: same place as the profile list's panel (left, between header and help bar).
            RectTransform panel;
            if (CareerMenus.PanelTemplate != null)
            {
                panel = (RectTransform) Instantiate(CareerMenus.PanelTemplate, transform, false).transform;
                panel.name = "Panel";
            }
            else
            {
                panel = CareerMenus.NewImage("Panel", transform, new Color(0f, 0f, 0f, 0.6f)).rectTransform;
            }
            CareerMenus.Place(panel, Vector2.zero, Vector2.one, new Vector2(0, 75), new Vector2(-725, -160));

            _list = CareerMenus.NewRect("List", panel);
            CareerMenus.Place(_list, Vector2.zero, Vector2.one, new Vector2(60, 130), new Vector2(-40, -30));
            var layout = _list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Status line and progress bar at the bottom of the panel.
            _status = CareerMenus.NewText("Status", panel, 28);
            CareerMenus.Place(_status.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(60, 60), new Vector2(-40, 110));
            _status.alignment = TextAlignmentOptions.BottomLeft;

            _progressRoot = CareerMenus.NewImage("Progress", panel, new Color(1f, 1f, 1f, 0.15f)).rectTransform;
            CareerMenus.Place(_progressRoot, Vector2.zero, new Vector2(1, 0), new Vector2(60, 30), new Vector2(-40, 46));
            _progressFill = CareerMenus.NewImage("Fill", _progressRoot, new Color(1f, 1f, 1f, 0.85f)).rectTransform;
            CareerMenus.Place(_progressFill, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
            _progressRoot.gameObject.SetActive(false);

            // Details on the right, where the profile list shows its sidebar.
            _details = CareerMenus.NewText("Details", transform, 30);
            CareerMenus.Place(_details.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-685, 95), new Vector2(-40, -180));
            _details.alignment = TextAlignmentOptions.TopLeft;
            _details.overflowMode = TextOverflowModes.Truncate;
        }

        private static void SetHeaderText(GameObject header, string title)
        {
            TextMeshProUGUI target = null;
            foreach (var text in header.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text.name == "Single Header Text")
                {
                    target = text;
                    break;
                }
                if (target == null && text.name != "Sub Header")
                {
                    target = text;
                }
            }
            if (target != null)
            {
                target.text = title;
            }
        }

        protected virtual void OnEnable()
        {
            _cts = new CancellationTokenSource();
            Busy = false;
            BackCancelsBusy = false;
            Navigator.Instance.PushScheme(new NavigationScheme(BuildScheme(), true));
            OnShown();
        }

        protected virtual void OnDisable()
        {
            Navigator.Instance?.PopScheme();
            CancelLifetime();
            SetProgress(null);
        }

        protected virtual void OnDestroy()
        {
            CancelLifetime();
        }

        private void CancelLifetime()
        {
            if (_cts == null)
            {
                return;
            }
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        private void Update()
        {
            if (_progressRoot.gameObject.activeSelf)
            {
                float p = Mathf.Clamp01(_progress);
                _progressFill.anchorMax = new Vector2(p, 1f);
            }
        }

        /// <summary>Called each time the menu opens.</summary>
        protected abstract void OnShown();

        protected virtual List<NavigationScheme.Entry> BuildScheme()
        {
            return new List<NavigationScheme.Entry>
            {
                NavigationScheme.Entry.NavigateSelect,
                NavigationScheme.Entry.NavigateUp,
                NavigationScheme.Entry.NavigateDown,
                new NavigationScheme.Entry(MenuAction.Red, "Menu.Common.Back", Back),
            };
        }

        protected virtual void Back()
        {
            if (Busy && !BackCancelsBusy)
            {
                return;
            }
            Manager.PopMenu();
        }

        // ---- Rows ----

        protected void ClearRows()
        {
            _group.ClearNavigatables();
            _rowDetails.Clear();
            foreach (Transform child in _list)
            {
                // Detach first so the layout and later row lookups never see it again.
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            _list.DetachChildren();
            _details.text = "";
        }

        /// <summary>Adds a list row. The action is ignored while the menu is busy.</summary>
        protected void AddRow(string label, Action onConfirm, string details = null, bool dimmed = false)
        {
            var go = Instantiate(CareerMenus.RowTemplate, _list, false);
            go.name = label;
            var text = go.GetComponentInChildren<TextMeshProUGUI>(true);
            text.text = label;
            if (dimmed)
            {
                text.color = new Color(1f, 1f, 1f, 0.45f);
            }

            var button = go.GetComponent<NavigatableButton>();
            button.SetOnClickEvent(() =>
            {
                if (!Busy && onConfirm != null)
                {
                    onConfirm();
                }
            });
            _group.AddNavigatable(button);
            _rowDetails[button] = details ?? "";
        }

        /// <summary>Selects a row by index (clamped) and makes this menu's list the current navigation group.</summary>
        protected void SelectRow(int index)
        {
            if (_group.Count == 0)
            {
                return;
            }
            index = Mathf.Clamp(index, 0, _group.Count - 1);
            _group.SelectAt(index);
            _details.text = _group.SelectedBehaviour != null && _rowDetails.TryGetValue(_group.SelectedBehaviour, out var d) ? d : "";
        }

        protected int SelectedRow => _group.SelectedIndex ?? 0;

        private void OnSelectionChanged(NavigatableBehaviour selected, SelectionOrigin origin)
        {
            _details.text = selected != null && _rowDetails.TryGetValue(selected, out var d) ? d : "";
        }

        // ---- Status and progress ----

        protected void SetStatus(string text)
        {
            _status.text = text ?? "";
        }

        /// <summary>Shows the progress bar at the given fraction, or hides it with null.</summary>
        protected void SetProgress(float? value)
        {
            if (_progressRoot == null)
            {
                return;
            }
            _progress = value ?? -1f;
            _progressRoot.gameObject.SetActive(value.HasValue);
            _progressFill.anchorMax = new Vector2(Mathf.Clamp01(value ?? 0f), 1f);
        }

        /// <summary>A thread-safe progress sink for library scans.</summary>
        protected IProgress<float> ProgressSink()
        {
            return new VolatileProgress(this);
        }

        private sealed class VolatileProgress : IProgress<float>
        {
            private readonly CareerMenuBase _menu;

            public VolatileProgress(CareerMenuBase menu)
            {
                _menu = menu;
            }

            public void Report(float value)
            {
                _menu._progress = value;
            }
        }
    }
}
