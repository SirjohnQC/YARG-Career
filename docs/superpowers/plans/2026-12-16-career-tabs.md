# Career Tabs Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A tab strip (Next Venue / Fame / Band / Settings) at the top of the main career pages, switched with Yellow/Blue and a drum hit, with the fame counter beside the chapter header, a new Band page (members + manager's past notes) and a new Settings page (per-career note style and lane camera, borrowed only during career gigs).

**Architecture:**
- **Pure core** (YARG.Career, unit-tested): `CareerTabs` (order, wrap, chapter text, counter text), `GigLook` (note style / camera catalog, preset Guids, save fields), `BandLog` (Messages list).
- **Unity side:** each tab stays its own menu (Approach A). `CareerMenuBase` gets an opt-in `Tab`; tabbed pages build a `CareerTabStrip` and bind Yellow/Blue. A tab switch is `MenuManager.ReplaceTop` (new, marked `// CAREER`) with no page turn, so the stack stays `Slots → [tab]` and Back goes to the slots.
- `CareerGigLauncher` borrows theme, color profile and camera the way it already borrows instrument/difficulty.

**Tech Stack:** Unity 6000.3.5f2, C# 9, UniTask, DOTween, TMPro, YARG.Core presets, NUnit (`YARG.Career.UnitTests`).

**Spec:** `docs/superpowers/specs/2026-12-16-career-tabs-design.md`

## Global Constraints

- No change to YARG.Core (submodule). YARG files outside `Assets/Script/Career` change only with a `// CAREER` marker (here: `MenuManager.cs`).
- Tab order: `NextVenue, Fame, Band, Settings`. Labels `NEXT VENUE`, `FAME`, `BAND`, `SETTINGS`.
- Chapters: `02 / THE ROAD`, `03 / FAME`, `04 / THE BAND`, `05 / SETTINGS` (number in `<color=#A13B30>`, as today). Numbers never shift when Fame is hidden.
- Fame tab hidden when `Fame.Applies(save)` is false. Yellow = previous, Blue = next, wrapping over visible tabs.
- Counter beside the chapter: `{fame:N0} FAME` when fame applies, else `{stars} STARS` (`CareerProgress.TotalStars`).
- Tab switch: no page turn; drum hit (`tab_left` on Yellow, `tab_right` on Blue); ignored while `Busy`, while a dialog shows, or while `CareerPageTurn.Instance.Turning`.
- Notes choices: `My profile` / `Rock Band` / `Guitar Hero`. Rock Band = theme `Rectangular` + colors `Default`; Guitar Hero = theme `Circular (Beta)` + colors `Circular`. Lane choices in this order: `My profile, Default, High FOV, The Band 1, The Band 2, The Band 3, The Band 4, Hero 2, Hero 3, Hero Traveling the World, Hero Live, Clone, Circular`. Notes → Lane: Rock Band → `The Band 3`, Guitar Hero → `Hero 3`, My profile → `My profile`.
- Built-in presets only. Empty Guid = use the profile's own. Unresolved Guid = profile's own + one `YargLogger` warning.
- The YARG profile's look is never changed outside career gigs.
- Never push to origin. No release or version bump without asking the owner.

## Review Focus

1. **Gig look restored after every exit** (pass, fail → quit, Retry then quit, quit from pause): profile theme/colors/camera equal their pre-gig values. Task 4 keeps the restore inside the existing `RestoreProfile` (all exits already call it); playtest item 7.
2. **Easy career wrap:** Blue from Next Venue goes to Band, Yellow from Next Venue goes to Settings. Task 1 tests `Neighbor_EasySkipsFame`.
3. **Old save without look fields** loads as `My profile` / `My profile` and a gig changes nothing. Task 2 test `OldSave_LoadsAsMyProfile`.
4. **A manager note pops up on the Band or Settings tab** (notifier must count these as career menus, and hold notes while they're busy). Task 5 step updates `CareerNotifier.InCareerMenu` / `AnyMenuBusy`; playtest item 5.
5. **Post-gig return and Fame's "where to get more"** still land right: after a gig you're on the venue's setlist with Back → Next Venue; from the Fame tab, opening a song's venue and pressing Back returns to the Fame tab. Playtest items 3–4.

---

### Task 1: `CareerTabs` (core)

**Files:**
- Create: `YARG.Career/YARG.Career/Progression/CareerTabs.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/CareerTabsTests.cs`

**Interfaces:**
- Produces:
  - `public enum CareerTab { NextVenue, Fame, Band, Settings }`
  - `public static class CareerTabs`
    - `IReadOnlyList<CareerTab> Visible(bool fameApplies)`
    - `CareerTab Neighbor(CareerTab current, bool next, bool fameApplies)` (wraps; a hidden `current` behaves as `NextVenue`)
    - `string Label(CareerTab tab)` → `NEXT VENUE` / `FAME` / `BAND` / `SETTINGS`
    - `string Chapter(CareerTab tab)` → e.g. `<color=#A13B30>04</color> / THE BAND`
    - `string Counter(bool fameApplies, int fame, int stars)` → `1,240 FAME` / `37 STARS` (invariant culture `N0`)

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void Visible_AllFour() => Assert.That(CareerTabs.Visible(true), Is.EqualTo(new[] { CareerTab.NextVenue, CareerTab.Fame, CareerTab.Band, CareerTab.Settings }));
[Test] public void Visible_EasyHidesFame() => Assert.That(CareerTabs.Visible(false), Is.EqualTo(new[] { CareerTab.NextVenue, CareerTab.Band, CareerTab.Settings }));
[Test] public void Neighbor_Wraps()
{
    Assert.That(CareerTabs.Neighbor(CareerTab.Settings, true, true), Is.EqualTo(CareerTab.NextVenue));
    Assert.That(CareerTabs.Neighbor(CareerTab.NextVenue, false, true), Is.EqualTo(CareerTab.Settings));
    Assert.That(CareerTabs.Neighbor(CareerTab.NextVenue, true, true), Is.EqualTo(CareerTab.Fame));
}
[Test] public void Neighbor_EasySkipsFame()
{
    Assert.That(CareerTabs.Neighbor(CareerTab.NextVenue, true, false), Is.EqualTo(CareerTab.Band));
    Assert.That(CareerTabs.Neighbor(CareerTab.Band, false, false), Is.EqualTo(CareerTab.NextVenue));
}
[Test] public void Chapter_NumbersFixed()
{
    StringAssert.Contains("02</color> / THE ROAD", CareerTabs.Chapter(CareerTab.NextVenue));
    StringAssert.Contains("04</color> / THE BAND", CareerTabs.Chapter(CareerTab.Band));
    StringAssert.Contains("05</color> / SETTINGS", CareerTabs.Chapter(CareerTab.Settings));
}
[Test] public void Counter_FameOrStars()
{
    Assert.That(CareerTabs.Counter(true, 1240, 9), Is.EqualTo("1,240 FAME"));
    Assert.That(CareerTabs.Counter(false, 1240, 37), Is.EqualTo("37 STARS"));
}
```

- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter CareerTabs`. Expected: compile failure.
- [ ] **Step 3: Implement** `CareerTabs.cs` per the Interfaces block.
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): tab order, wrap, chapters and counter`.

### Task 2: `GigLook` and the save fields (core)

**Files:**
- Modify: `YARG.Career/YARG.Career/Model/CareerSave.cs` (add three fields)
- Modify: `YARG.Career/YARG.Career/CareerService.cs` (add `Save`)
- Create: `YARG.Career/YARG.Career/Progression/GigLook.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/GigLookTests.cs`

**Interfaces:**
- Produces:
  - `CareerSave`: `public Guid LookTheme; public Guid LookColors; public Guid LookCamera;` (default `Guid.Empty`)
  - `public void CareerService.Save(CareerSave s)` → `_store.Save(s)`
  - `public enum GigNoteStyle { MyProfile, RockBand, GuitarHero }` (not `NoteStyle`: that name is taken by `StoryNotes`)
  - `public static class GigLook`
    - `IReadOnlyList<string> StyleLabels` → `My profile`, `Rock Band`, `Guitar Hero`
    - `IReadOnlyList<string> CameraLabels` → the 13 Lane labels in Global Constraints order (index 0 = `My profile`)
    - `Guid PresetId(string builtInName)` — same as YARG's `BasePreset` default Guid: `new Guid(MD5(UTF8(name)))`
    - `GigNoteStyle StyleOf(CareerSave s)` (matches `LookTheme`; anything else → `MyProfile`)
    - `void SetStyle(CareerSave s, GigNoteStyle style)` — sets theme + colors (Empty for MyProfile) and the matching camera
    - `int CameraIndex(CareerSave s)` (0 when Empty or not in the list)
    - `void SetCamera(CareerSave s, int index)` (0 → Empty)

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void PresetId_MatchesYargBuiltIns()
{
    Assert.That(GigLook.PresetId("Default"), Is.EqualTo(CameraPreset.Default.Id));
    Assert.That(GigLook.PresetId("Circular"), Is.EqualTo(ColorProfile.CircularDefault.Id));
}
[Test] public void CameraLabels_AllExistInYarg()
{
    var names = CameraPreset.Defaults.Select(p => p.Name).ToHashSet();
    Assert.That(GigLook.CameraLabels.Skip(1), Is.All.Matches<string>(names.Contains));
    Assert.That(GigLook.CameraLabels.Count, Is.EqualTo(13));
}
[Test] public void SetStyle_RockBand()
{
    var s = new CareerSave(); GigLook.SetStyle(s, GigNoteStyle.RockBand);
    Assert.That(s.LookTheme, Is.EqualTo(GigLook.PresetId("Rectangular")));
    Assert.That(s.LookColors, Is.EqualTo(ColorProfile.Default.Id));
    Assert.That(GigLook.CameraLabels[GigLook.CameraIndex(s)], Is.EqualTo("The Band 3"));
    Assert.That(GigLook.StyleOf(s), Is.EqualTo(GigNoteStyle.RockBand));
}
[Test] public void SetStyle_GuitarHero_SetsHero3() { /* theme PresetId("Circular (Beta)"), colors CircularDefault.Id, camera "Hero 3" */ }
[Test] public void SetStyle_MyProfile_ClearsAll() { /* after RockBand then MyProfile: all three Guid.Empty */ }
[Test] public void SetCamera_ZeroClears_OtherKeepsStyle() { /* RockBand, SetCamera(s, index of "Clone"): style still RockBand, camera Clone; SetCamera(s,0): LookCamera Empty */ }
[Test] public void OldSave_LoadsAsMyProfile() { /* deserialize a minimal save JSON with no Look* keys → StyleOf MyProfile, CameraIndex 0, all Guids Empty */ }
[Test] public void Look_RoundTripsThroughStore() { /* CareerStore in a temp dir: SetStyle GuitarHero, Save, Load → same three Guids */ }
```

- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter GigLook`. Expected: compile failure.
- [ ] **Step 3: Implement** the fields, `CareerService.Save`, and `GigLook.cs`.
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): per-career gig look in the save`.

### Task 3: `BandLog` (core)

**Files:**
- Create: `YARG.Career/YARG.Career/Story/BandLog.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Story/BandLogTests.cs`

**Interfaces:**
- Produces:
  - `public class BandLogEntry { public StoryBeat Beat; public string Venue; public string Kind; public string FirstLine; }`
  - `public static class BandLog`
    - `IReadOnlyList<BandLogEntry> Messages(CareerSave s)` — `s.Story.Beats` reversed (newest first), skipping blank `Text`; `Venue` = `s.Tiers[TierIndex].Name` or `""` when out of range; `FirstLine` = `StoryNotes.FirstLine(Text, 70)`.
    - `string KindLabel(StoryBeatKind k)` → CareerIntro `First day`, TierIntro `New venue`, SongReaction `After the song`, EncoreIntro `Encore`, TierOutro `After the show`, ManagerWall `Not booked yet`, ManagerCallback `Booked!`
    - `IReadOnlyList<(string Role, string Name)> Members(CareerSave s)` — from `Story.Band.Members`, empty when `Band` is null.

- [ ] **Step 1: Write the failing tests** `Messages_NewestFirst`, `Messages_SkipsBlank`, `Messages_BadTierIndex_EmptyVenue`, `Members_NoBandSheet_Empty`, `KindLabel_EveryKind` (loop `Enum.GetValues`, assert non-empty).
- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter BandLog`. Expected: compile failure.
- [ ] **Step 3: Implement** `BandLog.cs`.
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): band log of the manager's notes`.

### Task 4: Borrow the look during career gigs

**Files:**
- Modify: `Assets/Script/Career/CareerGigLauncher.cs` (borrow block near line 59, `RestoreProfile` near line 112)

**Interfaces:**
- Consumes: `CareerSave.LookTheme/LookColors/LookCamera` (Task 2); `CustomContentManager.ThemePresets/ColorProfiles/CameraSettings.TryGetPresetById(Guid, out T)`; `YargProfile.ThemePreset/ColorProfile/CameraPreset`.

- [ ] **Step 1: Implement.** In the "save the originals once" block also save `_savedTheme`, `_savedColors`, `_savedCamera`. After setting instrument/difficulty, for each non-empty career Guid: if `TryGetPresetById` succeeds, set the profile field; otherwise log one warning (`Career: gig look preset {0} not found; using the profile's own`) and leave it. In `RestoreProfile`, put the three back before `_profile = null`.
- [ ] **Step 2: Compile.** Run `D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe -batchmode -quit -projectPath "D:/YARG-Career/YARG" -logFile <scratch>/compile.log`, then `grep -c "error CS" <scratch>/compile.log`. Expected: `0`.
- [ ] **Step 3: Commit** `feat(career): career gigs wear the career's look`.

### Task 5: Tab strip, header counter, drum sounds, tab switching

**Files:**
- Create: `Assets/Script/Career/Menus/GarageDays/CareerTabStrip.cs`
- Modify: `Assets/Script/Career/Menus/CareerMenuBase.cs` (opt-in `Tab`, Yellow/Blue, `SwitchTab`)
- Modify: `Assets/Script/Career/Menus/GarageDays/GarageBackdrop.cs` (expose chapter text so a page can show the counter beside it)
- Modify: `Assets/Script/Menu/MenuManager.cs` (enum `CareerBand`, `CareerSettings`; `ReplaceTop`, `// CAREER`)
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs` (create Band/Settings menus, `MenuFor(CareerTab)`, `TabSave`)
- Modify: `Assets/Script/Career/CareerSounds.cs` (`TabLeft`, `TabRight`)
- Modify: `Assets/Script/Career/Menus/GarageDays/CareerNotifier.cs` (`InCareerMenu`, `AnyMenuBusy` include Band and Settings)
- Create: `Assets/StreamingAssets/career/sounds/UI/tab_left.opus` (copy of `StreamingAssets/drumSfx/vel1pad2smp0.opus`) and `tab_right.opus` (copy of `vel1pad3smp0.opus`)

**Interfaces:**
- Consumes: `CareerTabs` (Task 1).
- Produces:
  - `MenuManager.ReplaceTop(Menu menu)`: deactivate the top menu, pop it, push `menu` and activate it, without showing the one below.
  - `CareerMenus.Band : BandMenu`, `CareerMenus.Settings : SettingsMenu` (classes created in Tasks 7–8; create them here as empty `CareerMenuBase` subclasses with `Tab` set and a header only, so this task compiles and is testable in-game).
  - `CareerMenus.TabSave` (static `CareerSave`, set by `TierMapMenu.SetSave`).
  - `CareerMenuBase`: `protected virtual CareerTab? Tab => null;` `protected void SwitchTab(CareerTab to)`; `protected CareerTabStrip Strip`.
  - `CareerTabStrip.Build(Transform parent, Action<CareerTab> onClick) -> CareerTabStrip`, `void Show(CareerTab active, bool fameApplies, string counter)`.
  - `CareerSound.TabLeft`, `CareerSound.TabRight`.

- [ ] **Step 1: Build the strip.** Garage Days hand labels in the band between `CAREER MODE` (x≈64, y≈100) and the chapter tag; active tab Paper with the red `underline`, others dimmed; hidden tabs not drawn. Counter text sits left of the chapter tag, same font, Red. Each label clickable (`IPointerClickHandler`) → `onClick`.
- [ ] **Step 2: Wire `CareerMenuBase`.** When `Tab != null`: `BuildScheme` adds `MenuAction.Yellow` "Menu.Common.Previous"-style entry and `MenuAction.Blue` entry calling `SwitchTab(CareerTabs.Neighbor(...))`; `OnEnable` refreshes `Strip.Show(...)` from `CareerMenus.TabSave`. `SwitchTab` returns early when `Busy`, a dialog shows, or `CareerPageTurn.Instance?.Turning == true`; otherwise plays `TabLeft`/`TabRight`, sets the target's context (`Fame.SetContext(TabSave)` etc.; TierMap untouched so it keeps `_selected`), and calls `Manager.ReplaceTop(CareerMenus.MenuFor(to))`.
- [ ] **Step 3: Sounds and notifier.** Add the two sound names to `UiNames`; copy the two `.opus` files; add Band/Settings to the notifier checks.
- [ ] **Step 4: Compile** (Task 4 command). Expected: `0`.
- [ ] **Step 5: Commit** `feat(career): tab strip with drum switch`.

### Task 6: Next Venue and Fame become tabs

**Files:**
- Modify: `Assets/Script/Career/Menus/TierMapMenu.cs`
- Modify: `Assets/Script/Career/Menus/FameMenu.cs`

**Interfaces:**
- Consumes: `Tab`, `SwitchTab`, `CareerMenus.TabSave`, `CareerTabs.Chapter/Counter` (Tasks 1, 5).

- [ ] **Step 1: Map.** `Tab => CareerTab.NextVenue`; remove the Blue→Fame scheme entry; `OpenFame` becomes `SwitchTab(CareerTab.Fame)` (FAME stamp and meter keep calling it); `SetSave` also sets `CareerMenus.TabSave`; the backdrop chapter comes from `CareerTabs.Chapter(NextVenue)`.
- [ ] **Step 2: Fame.** `Tab => CareerTab.Fame`; chapter from `CareerTabs.Chapter(Fame)`. Back already pops to the slots because the stack is `Slots → Fame`; check `FameMenu` doesn't override Back to push the map.
- [ ] **Step 3: Compile.** Expected: `0`.
- [ ] **Step 4: Commit** `feat(career): road map and fame are tabs`.

### Task 7: Band page

**Files:**
- Create/fill: `Assets/Script/Career/Menus/BandMenu.cs`

**Interfaces:**
- Consumes: `BandLog` (Task 3), `ListWindow` (as `SongPickerMenu` uses it), `GarageControl.SetlistRow`, `StoryPanel.ShowAsync`, `StoryNotes.Title`.

- [ ] **Step 1: Implement.** `Tab => CareerTab.Band`, chapter `CareerTabs.Chapter(Band)`. Left sheet: band name, origin, `BandLog.Members` as `Role — Name` lines; when there are no members, the band name plus `The manager's still getting to know you.` Right: a paged list of `BandLog.Messages` rows (`Venue · Kind` and the first line); empty → `No word from the manager yet.` Confirm on a row: `Busy = true`, `StoryPanel.ShowAsync(save, beat.Kind, beat.TierIndex, null, StoryNotes.Title(save, beat.Kind, beat.TierIndex), beat.Text, Lifetime)`, `Busy = false` in `finally`. A sticky note: `Coming soon: logo, guitar, lane`.
- [ ] **Step 2: Compile.** Expected: `0`.
- [ ] **Step 3: Commit** `feat(career): band page with the manager's notes`.

### Task 8: Settings page

**Files:**
- Create/fill: `Assets/Script/Career/Menus/SettingsMenu.cs`

**Interfaces:**
- Consumes: `GigLook` (Task 2), `CareerService.Save`, `GarageControl.ChoiceRow` (Notes), `GarageControl.ArrowSelector` (Lane), `CareerRuntime.Service`.

- [ ] **Step 1: Implement.** `Tab => CareerTab.Settings`. Notes row: Left/Right/Confirm cycle `GigLook.StyleLabels`, calls `GigLook.SetStyle`, updates the Lane row. Lane row: Left/Right cycle `GigLook.CameraLabels`, calls `GigLook.SetCamera`. Each change: existing Left/Right sounds and stamp, then `CareerRuntime.Service.Save(save)` (errors logged, never thrown). Details line: Guitar Hero → `YARG's Circular theme is still in beta.`; otherwise `Only for this career's gigs. Quickplay keeps your profile's look.`
- [ ] **Step 2: Compile.** Expected: `0`.
- [ ] **Step 3: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 4: Commit** `feat(career): settings page for the gig look`.

### Task 9: Build and playtest checklist

- [ ] **Step 1: Build** the Windows player to `D:\YARG-Career\Build\YARG.exe` the way the last plan did; expected: build succeeded.
- [ ] **Step 2: Hand the owner this checklist:**
  1. Medium+ career: Yellow/Blue cycle all four tabs and wrap; drum hit each time; no page turn.
  2. Easy career: three tabs, Fame never appears.
  3. Fame tab → "where to get more" → setlist → Back returns to Fame; Back again → save slots.
  4. Play a gig, return: setlist then Back → Next Venue with the bus drive.
  5. A manager note arriving on Band or Settings shows normally; Orange reads it.
  6. Band: members and notes newest first; Confirm opens the full note.
  7. Settings → Rock Band: gig shows Rectangular notes and The Band 3 lane; after it, Quickplay still has the profile's own look (also after fail → quit).
  8. Select a venue on the map, tab away and back: same venue still selected.
- [ ] **Step 3: Update memory** (`yarg-career-mode-status.md`) with the commit and "playtest owed".
