using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Core.Logging;
using YARG.Localization;
using YARG.Menu;
using YARG.Menu.Main;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// Builds the career menus at runtime as children of the MenuManager, cloning YARG's own menu pieces
    /// (main-menu entries, the profile list's header and panel) so they look and navigate like native menus.
    /// </summary>
    public static class CareerMenus
    {
        public static CareerSlotsMenu Slots { get; private set; }
        public static NewCareerMenu NewCareer { get; private set; }
        public static TierMapMenu TierMap { get; private set; }
        public static TierMenu Tier { get; private set; }
        public static FameMenu Fame { get; private set; }
        public static SongPickerMenu SongPicker { get; private set; }
        public static BandMenu Band { get; private set; }
        public static SettingsMenu Settings { get; private set; }

        /// <summary>The career the tab pages show (set when the road map gets its save).</summary>
        public static CareerSave TabSave { get; internal set; }

        public static bool Built { get; private set; }

        // Templates, kept under an inactive holder so they never wake up.
        internal static GameObject RowTemplate { get; private set; }
        internal static GameObject HeaderTemplate { get; private set; }
        internal static GameObject PanelTemplate { get; private set; }
        internal static TMP_FontAsset Font { get; private set; }

        private static readonly FieldInfo MenuField =
            typeof(MenuObject).GetField("<Menu>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo DefaultGroupField =
            typeof(NavigationGroup).GetField("_defaultGroup", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ButtonClickField =
            typeof(NavigatableButton).GetField("_onClick", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Called by MenuManager before it collects its menus. Never throws: on failure the career
        /// is simply unavailable and the rest of the menu works as before.
        /// </summary>
        public static void Build(Transform menuManager)
        {
            CareerSounds.Preload();
            Built = false;
            Slots = null;
            NewCareer = null;
            TierMap = null;
            Tier = null;
            Fame = null;
            SongPicker = null;
            Band = null;
            Settings = null;
            TabSave = null;

            try
            {
                if (MenuField == null || DefaultGroupField == null || ButtonClickField == null)
                {
                    throw new InvalidOperationException("a YARG menu field was renamed");
                }

                var mainMenu = menuManager.GetComponentInChildren<MainMenu>(true);
                var quickplay = mainMenu == null
                    ? null
                    : mainMenu.GetComponentsInChildren<NavigatableButton>(true).FirstOrDefault(b => b.name == "Quickplay");
                if (quickplay == null)
                {
                    throw new InvalidOperationException("main menu Quickplay entry not found");
                }

                var holder = new GameObject("Career Templates", typeof(RectTransform));
                holder.SetActive(false);
                holder.transform.SetParent(menuManager, false);

                BuildTemplates(menuManager, quickplay, holder.transform);

                Slots = CreateMenu<CareerSlotsMenu>(menuManager, MenuManager.Menu.CareerSlots, "Career");
                NewCareer = CreateMenu<NewCareerMenu>(menuManager, MenuManager.Menu.NewCareer, "New Career");
                TierMap = CreateMenu<TierMapMenu>(menuManager, MenuManager.Menu.CareerTierMap, "Tour");
                Tier = CreateMenu<TierMenu>(menuManager, MenuManager.Menu.CareerTier, "Gig");
                Fame = CreateMenu<FameMenu>(menuManager, MenuManager.Menu.CareerFame, "Fame");
                SongPicker = CreateMenu<SongPickerMenu>(menuManager, MenuManager.Menu.CareerSongPicker, "Songs");
                Band = CreateMenu<BandMenu>(menuManager, MenuManager.Menu.CareerBand, "Band");
                Settings = CreateMenu<SettingsMenu>(menuManager, MenuManager.Menu.CareerSettings, "Settings");

                // Without the page turn the menus still switch, just instantly.
                try
                {
                    CareerPageTurn.Create(menuManager);
                }
                catch (Exception pageTurnError)
                {
                    YargLogger.LogException(pageTurnError, "Career: page turn unavailable");
                }

                try
                {
                    CareerNotifier.Create(menuManager);
                }
                catch (Exception notifierError)
                {
                    YargLogger.LogException(notifierError, "Career: manager notes unavailable");
                }

                AddMainMenuButton(mainMenu, quickplay);
                Built = true;
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: failed to build the career menus; career mode is unavailable");
                foreach (var menu in new Component[] { Slots, NewCareer, TierMap, Tier, Fame, SongPicker, Band, Settings })
                {
                    if (menu != null)
                    {
                        UnityEngine.Object.DestroyImmediate(menu.gameObject);
                    }
                }
                Slots = null;
                NewCareer = null;
                TierMap = null;
                Tier = null;
                Fame = null;
                SongPicker = null;
                Band = null;
                Settings = null;
            }
        }

        /// <summary>The menu that shows a career tab.</summary>
        public static MenuManager.Menu MenuFor(CareerTab tab)
        {
            switch (tab)
            {
                case CareerTab.Fame: return MenuManager.Menu.CareerFame;
                case CareerTab.Band: return MenuManager.Menu.CareerBand;
                case CareerTab.Settings: return MenuManager.Menu.CareerSettings;
                default: return MenuManager.Menu.CareerTierMap;
            }
        }

        /// <summary>
        /// Called by MenuManager after it pushed the main menu. When a career gig just ended, opens
        /// MainMenu → CareerSlots → TierMap → Tier (so Back works naturally) and hands the return
        /// state to the Tier menu. Returns true if it opened the career.
        /// </summary>
        public static bool OpenReturnIfPending(MenuManager manager)
        {
            if (!CareerSession.ReturnToCareer)
            {
                return false;
            }

            var save = CareerSession.ReturnSave;
            var plan = CareerFlow.PlanReturn(CareerSession.PendingReaction, CareerSession.LastOutcome,
                CareerSession.ReturnTierIndex, save != null && Progression.Fame.Applies(save));
            var reaction = CareerSession.PendingReaction;

            // Consumed once, whatever happens next, so a failure can't loop.
            CareerSession.ClearReturn();

            if (!Built || save == null)
            {
                return false;
            }

            try
            {
                plan.TierIndex = CareerFlow.ClampTier(save, plan.TierIndex);
                // A pass queued its beats when it was recorded; a fail is narrated now that it wasn't superseded.
                if (reaction != null && !reaction.Passed)
                {
                    CareerStory.Tell(save, Model.StoryBeatKind.SongReaction, reaction.TierIndex, reaction);
                }
                TierMap.SetSave(save, plan.TierIndex);
                Tier.SetContext(save, plan.TierIndex, plan, reaction);

                manager.PushMenu(MenuManager.Menu.CareerSlots, false);
                manager.PushMenu(MenuManager.Menu.CareerTierMap, false);
                manager.PushMenu(MenuManager.Menu.CareerTier);
                return true;
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: failed to reopen the career after a gig");
                return false;
            }
        }

        private static void BuildTemplates(Transform menuManager, NavigatableButton quickplay, Transform holder)
        {
            // A main-menu entry, stripped of its click handler and localization, sized for lists.
            var row = UnityEngine.Object.Instantiate(quickplay.gameObject, holder, false);
            row.name = "Career Row";
            StripLocalization(row);
            DisablePersistentClicks(row.GetComponent<NavigatableButton>());
            var rowText = row.GetComponentInChildren<TextMeshProUGUI>(true);
            if (rowText == null)
            {
                throw new InvalidOperationException("main menu entry has no text");
            }
            rowText.fontSize = 36;
            rowText.textWrappingMode = TextWrappingModes.NoWrap;
            rowText.overflowMode = TextOverflowModes.Ellipsis;
            var rowRect = (RectTransform) row.transform;
            rowRect.sizeDelta = new Vector2(rowRect.sizeDelta.x, 48);
            var fitter = row.GetComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                UnityEngine.Object.DestroyImmediate(fitter);
            }
            RowTemplate = row;
            Font = rowText.font;

            // The profile list's header bar and list panel, if they are still where we expect them.
            var profileList = menuManager.GetComponentsInChildren<MenuObject>(true)
                .FirstOrDefault(m => m.Menu == MenuManager.Menu.ProfileList);
            if (profileList != null)
            {
                var header = profileList.transform.Find("GenericHeader");
                if (header != null)
                {
                    HeaderTemplate = UnityEngine.Object.Instantiate(header.gameObject, holder, false);
                    StripLocalization(HeaderTemplate);
                }
                var panel = profileList.transform.Find("Background");
                if (panel != null && panel.GetComponent<Image>() != null)
                {
                    PanelTemplate = UnityEngine.Object.Instantiate(panel.gameObject, holder, false);
                    // Keep only the panel image itself.
                    foreach (Transform child in PanelTemplate.transform.Cast<Transform>().ToArray())
                    {
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                    }
                }
            }
            if (HeaderTemplate == null || PanelTemplate == null)
            {
                YargLogger.LogWarning("Career: profile list header/panel not found; using plain career menu visuals");
            }
        }

        private static T CreateMenu<T>(Transform parent, MenuManager.Menu menu, string title)
            where T : CareerMenuBase
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform));
            go.SetActive(false);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();

            var group = go.AddComponent<NavigationGroup>();
            DefaultGroupField.SetValue(group, true);

            var component = go.AddComponent<T>();
            MenuField.SetValue(component, menu);
            component.BuildLayout(title, group);
            return component;
        }

        private static void AddMainMenuButton(MainMenu mainMenu, NavigatableButton quickplay)
        {
            var go = UnityEngine.Object.Instantiate(quickplay.gameObject, quickplay.transform.parent, false);
            go.name = "Career";
            go.transform.SetSiblingIndex(quickplay.transform.GetSiblingIndex() + 1);
            StripLocalization(go);
            var button = go.GetComponent<NavigatableButton>();
            DisablePersistentClicks(button);
            button.SetOnClickEvent(mainMenu.Career);
            go.GetComponentInChildren<TextMeshProUGUI>(true).text = "Career";
        }

        private static void StripLocalization(GameObject go)
        {
            foreach (var loc in go.GetComponentsInChildren<LocalizeText>(true))
            {
                UnityEngine.Object.DestroyImmediate(loc);
            }
        }

        private static void DisablePersistentClicks(NavigatableButton button)
        {
            var evt = (UnityEventBase) ButtonClickField.GetValue(button);
            for (int i = 0; i < evt.GetPersistentEventCount(); i++)
            {
                evt.SetPersistentListenerState(i, UnityEventCallState.Off);
            }
        }

        // ---- Small UI factory used by the menus ----

        internal static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform) go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        internal static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        internal static TextMeshProUGUI NewText(string name, Transform parent, float size)
        {
            var rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null)
            {
                text.font = Font;
            }
            text.fontSize = size;
            text.color = Color.white;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        internal static Image NewImage(string name, Transform parent, Color color)
        {
            var rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
