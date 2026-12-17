using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Career.Progression;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu;
using YARG.Menu.Navigation;
using YARG.Menu.Persistent;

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

        /// <summary>True while this page awaits work of its own (the notifier holds its notes meanwhile).</summary>
        internal bool IsBusy => Busy;

        /// <summary>While busy, lets Back close the menu (cancelling the step). For library scans only.</summary>
        protected bool BackCancelsBusy { get; set; }

        /// <summary>Cancelled when the menu is closed or the scene unloads.</summary>
        protected CancellationToken Lifetime => _cts?.Token ?? CancellationToken.None;

        protected static MenuManager Manager => MenuManager.Instance;

        /// <summary>The career tab this page is (it then gets the tab strip, counter and Yellow/Blue), or null.</summary>
        protected virtual CareerTab? Tab => null;

        /// <summary>The tab strip, on tab pages only.</summary>
        protected CareerTabStrip Strip { get; private set; }

        /// <summary>This menu's navigation group (its focusable items, in order).</summary>
        protected NavigationGroup Group => _group;

        internal void BuildLayout(string title, NavigationGroup group)
        {
            _group = group;
            _group.SelectionChanged += OnSelectionChanged;
            BuildContent(title);
            if (Tab != null)
            {
                Strip = CareerTabStrip.Build(transform, to => SwitchTab(to));
            }
        }

        /// <summary>
        /// Builds the menu's visuals. The default is the plain header, list panel, status line and details
        /// text. A themed menu overrides this, builds its own items with <see cref="AddNavigatable"/>, and
        /// hands its status/progress/details widgets in with <see cref="UseStatusViews"/>.
        /// </summary>
        protected virtual void BuildContent(string title)
        {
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

        /// <summary>Whether YARG's menu music may play here (off where the menu plays its own audio).</summary>
        protected virtual bool AllowsMusicPlayer => true;

        protected virtual void OnEnable()
        {
            _cts = new CancellationTokenSource();
            Busy = false;
            BackCancelsBusy = false;
            Navigator.Instance.PushScheme(new NavigationScheme(BuildScheme(), AllowsMusicPlayer));
            RefreshStrip();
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

        protected virtual void Update()
        {
            if (_progressRoot != null && _progressFill != null && _progressRoot.gameObject.activeSelf)
            {
                float p = Mathf.Clamp01(_progress);
                _progressFill.anchorMax = new Vector2(p, 1f);
            }
        }

        /// <summary>Called each time the menu opens.</summary>
        protected abstract void OnShown();

        protected virtual List<NavigationScheme.Entry> BuildScheme()
        {
            var entries = new List<NavigationScheme.Entry>
            {
                NavigationScheme.Entry.NavigateSelect,
                new NavigationScheme.Entry(MenuAction.Up, "Menu.Common.Up",
                    context => Step(context.IsRepeat, false)),
                new NavigationScheme.Entry(MenuAction.Down, "Menu.Common.Down",
                    context => Step(context.IsRepeat, true)),
                new NavigationScheme.Entry(MenuAction.Red, "Menu.Common.Back", Back),
                new NavigationScheme.Entry(MenuAction.Orange, "Menu.Common.ReadNote",
                    () => CareerNotifier.Instance?.ReadLatest(), hide: true), // the card itself says "Orange: read"
            };
            if (Tab != null)
            {
                entries.Add(new NavigationScheme.Entry(MenuAction.Yellow, "Menu.Common.PreviousTab", () => StepTab(false)));
                entries.Add(new NavigationScheme.Entry(MenuAction.Blue, "Menu.Common.NextTab", () => StepTab(true)));
            }
            return entries;
        }

        // ---- Tabs ----

        private static bool TabFameApplies => CareerMenus.TabSave != null && Fame.Applies(CareerMenus.TabSave);

        /// <summary>Marks this page's tab on the strip and refreshes the counter (fame changes after gigs).</summary>
        private void RefreshStrip()
        {
            if (Tab == null || Strip == null)
            {
                return;
            }
            var save = CareerMenus.TabSave;
            bool fame = TabFameApplies;
            string counter = save == null ? "" : CareerTabs.Counter(fame, Fame.BandFame(save), CareerProgress.TotalStars(save));
            Strip.Show(Tab.Value, fame, counter);
        }

        private void StepTab(bool next)
        {
            if (Tab != null)
            {
                SwitchTab(CareerTabs.Neighbor(Tab.Value, next, TabFameApplies), next);
            }
        }

        /// <summary>
        /// Swaps this tab page for another one, with a drum hit and no page turn. Ignored while busy, while a dialog
        /// shows or while a page turns. <paramref name="rightward"/> picks the drum (default: by tab order).
        /// </summary>
        protected void SwitchTab(CareerTab to, bool? rightward = null)
        {
            if (Tab == null || to == Tab.Value || Busy)
            {
                return;
            }
            if (to == CareerTab.Fame && !TabFameApplies)
            {
                return;
            }
            if (DialogManager.Instance != null && DialogManager.Instance.IsDialogShowing)
            {
                return;
            }
            if (CareerPageTurn.Instance != null && CareerPageTurn.Instance.Turning)
            {
                return;
            }

            CareerSounds.Play((rightward ?? to > Tab.Value) ? CareerSound.TabRight : CareerSound.TabLeft);
            // The road map keeps its own save and selection; Band and Settings read TabSave when shown.
            if (to == CareerTab.Fame && CareerMenus.TabSave != null)
            {
                CareerMenus.Fame.SetContext(CareerMenus.TabSave);
            }
            Manager.ReplaceTop(CareerMenus.MenuFor(to));
        }

        /// <summary>
        /// YARG's Up/Down, plus a quiet tick when the selection actually moves: once per press, silent while a
        /// held key repeats, so long lists don't chatter.
        /// </summary>
        private static void Step(bool isRepeat, bool down)
        {
            var group = NavigationGroup.CurrentNavigationGroup;
            if (group == null)
            {
                return;
            }
            var before = group.SelectedBehaviour;
            if (down)
            {
                group.SelectNext(isRepeat);
            }
            else
            {
                group.SelectPrevious(isRepeat);
            }
            if (group.SelectedBehaviour != before && !isRepeat)
            {
                CareerSounds.Play(CareerSound.Tick);
            }
        }

        protected virtual void Back()
        {
            if (Busy && !BackCancelsBusy)
            {
                return;
            }
            if (BackTurnsPage)
            {
                TurnBack(Manager.PopMenu);
            }
            else
            {
                Manager.PopMenu();
            }
        }

        /// <summary>Whether Back turns the page (false where Back leaves career mode).</summary>
        protected virtual bool BackTurnsPage => true;

        /// <summary>Runs a menu switch to a deeper career screen behind a forward page turn.</summary>
        protected static void TurnForward(Action swap)
        {
            Turn(true, swap);
        }

        /// <summary>Runs a menu switch to an earlier career screen behind a backward page turn.</summary>
        protected static void TurnBack(Action swap)
        {
            Turn(false, swap);
        }

        private static void Turn(bool forward, Action swap)
        {
            // A dialog owns the input scheme on top of the menu's: switching menus under it would pop the wrong
            // scheme. Wait for it to close (a manager note may pop up on its own at any time).
            if (DialogManager.Instance != null && DialogManager.Instance.IsDialogShowing)
            {
                TurnAfterDialog(forward, swap).Forget();
                return;
            }

            var turn = CareerPageTurn.Instance;
            if (turn != null)
            {
                turn.Turn(forward, swap);
            }
            else
            {
                swap();
            }
        }

        private static async UniTaskVoid TurnAfterDialog(bool forward, Action swap)
        {
            try
            {
                await CareerDialogs.WaitForNoDialog(System.Threading.CancellationToken.None);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: waiting for a dialog before a page turn failed");
            }
            Turn(forward, swap);
        }

        // ---- Rows ----

        protected void ClearRows()
        {
            _group.ClearNavigatables();
            _rowDetails.Clear();
            if (_list != null)
            {
                foreach (Transform child in _list)
                {
                    // Detach first so the layout and later row lookups never see it again.
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
                _list.DetachChildren();
            }
            SetDetailsText("");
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
            AddNavigatable(button, details);
        }

        /// <summary>Adds a focusable item (in navigation order) with the details text shown while it's selected.</summary>
        protected void AddNavigatable(NavigatableBehaviour item, string details)
        {
            _group.AddNavigatable(item);
            _rowDetails[item] = details ?? "";
        }

        /// <summary>Changes an item's details text; shows it at once if the item is selected.</summary>
        protected void SetDetails(NavigatableBehaviour item, string details)
        {
            _rowDetails[item] = details ?? "";
            if (_group.SelectedBehaviour == item)
            {
                SetDetailsText(_rowDetails[item]);
            }
        }

        /// <summary>For themed menus: the widgets that show status, progress and details. Any may be null.</summary>
        protected void UseStatusViews(TextMeshProUGUI status, RectTransform progressRoot, RectTransform progressFill,
            TextMeshProUGUI details)
        {
            _status = status;
            _progressRoot = progressRoot;
            _progressFill = progressFill;
            _details = details;
            if (_progressRoot != null)
            {
                _progressRoot.gameObject.SetActive(false);
            }
        }

        private void SetDetailsText(string text)
        {
            if (_details != null)
            {
                _details.text = text;
            }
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
            SetDetailsText(_group.SelectedBehaviour != null && _rowDetails.TryGetValue(_group.SelectedBehaviour, out var d) ? d : "");
        }

        protected int SelectedRow => _group.SelectedIndex ?? 0;

        private void OnSelectionChanged(NavigatableBehaviour selected, SelectionOrigin origin)
        {
            SetDetailsText(selected != null && _rowDetails.TryGetValue(selected, out var d) ? d : "");
        }

        // ---- Status and progress ----

        protected void SetStatus(string text)
        {
            if (_status != null)
            {
                _status.text = text ?? "";
            }
        }

        /// <summary>Shows the progress bar at the given fraction, or hides it with null.</summary>
        protected void SetProgress(float? value)
        {
            _progress = value ?? -1f;
            if (_progressRoot == null || _progressFill == null)
            {
                return;
            }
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
