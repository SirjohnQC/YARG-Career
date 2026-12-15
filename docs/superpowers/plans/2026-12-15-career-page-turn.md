# Career Page Turn Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Moving between the career screens turns a scrapbook page, with a page-turn sound. Forward folds the old page away to the left spine. Back brings the previous page in from the left.

**Architecture:**
- **One overlay component:** `CareerPageTurn` sits on its own screen-space overlay canvas above the career menus. It takes a screenshot of the leaving screen at end of frame and lays it over everything. Then it runs the menu switch underneath and animates the picture away.
- **Pure curve:** the easing and shadow values come from a small pure class in the YARG.Career library, so they can be unit-tested.
- **Hooks:** `CareerMenuBase` gets `TurnForward(Action swap)` and `TurnBack(Action swap)`. Every career-to-career `PushMenu`/`PopMenu` goes through them. YARG's `MenuManager` is not changed.

**Tech Stack:** Unity 6000.3.5f2, C#, uGUI, DOTween (already used by `GarageControl`), NUnit (`YARG.Career.UnitTests`, net8.0), Python 3 (import tool).

**Spec:** `docs/superpowers/specs/2026-12-15-career-page-turn-design.md`

## Global Constraints

- The page turns between these screens only: save cards (CareerSlotsMenu), New Career, road map (TierMapMenu) and setlist (TierMenu).
- There is no turn on story dialogs, on starting a gig, or on entering or leaving career mode from YARG's menus. Back from the save cards to YARG's main menu is a plain pop with no page sound. Coming back from a gig (`CareerMenus.OpenReturnIfPending`) has no turn.
- Duration is ~0.35 s, timed on unscaled time.
- Input never waits on the animation. Any menu press mid-turn finishes the turn instantly, and that press is still handled.
- Every turn plays the sound `UI/page_turn`, in both directions. That is the owner's pick, `D:\YARG-Career\sounds\candidates\page_4.mp3`. It is also the Back sound. When a confirm opens a page, the turn's sound replaces `select`, so the two sounds never stack.
- No changes to YARG's `MenuManager` or to YARG.Core.
- YARG menus outside career are unchanged.
- Never push to origin. The backup remote `backup` (private) only gets the `career` branch.

## Review Focus

1. **Spamming Green and Red across screens** (slots → map → setlist → back → back) at key-repeat speed: every press lands, the right menu ends on top, and there's never a frozen picture left on screen. Task 3 makes `Finish()` run on every `Navigator.NavigationEvent`. A new turn first finishes the one in flight, so a swap is never lost. Playtest item 3.
2. **Screenshot textures pile up over a long session:** each turn's `Texture2D` is destroyed when the turn finishes or the component is destroyed. Task 3 step 2, checked in the playtest with Profiler memory or by watching Task Manager over 50 turns.
3. **Starting a gig mid-turn or right after one** (Green on a song while the setlist page is still turning in): the turn finishes, the gig loads, and no overlay carries into gameplay or back to the menus. The overlay lives under the MenuManager, so it unloads with the menu scene. `Finish()` runs on the Green press. Playtest item 4.
4. **A stale `guitar_strings_going_down.wav` next to the new `.mp3`:** `CareerSounds.Find` tries `.wav` first, so the old take would still win. Task 1 makes the importer delete a same-name file that has another extension (and its `.meta`). It is checked by listing the folder.
5. **Window resized or the resolution changed between turns:** the picture always fills the screen. It is captured fresh each turn and shown stretched full-screen in a `RawImage` anchored 0..1. Playtest item 5.

---

### Task 1: Page-turn sound and a clean import

**Files:**
- Modify: `YARG.Career/tools/import_career_sounds.py`
- Modify: `Assets/Script/Career/CareerSounds.cs` (enum + `UiNames`)
- Copy: `D:\YARG-Career\sounds\candidates\page_4.mp3` → `D:\YARG-Career\sounds\UI\page_turn.mp3`
- Delete: `Assets/StreamingAssets/career/sounds/UI/guitar_strings_going_down.wav` and its `.meta` (done by the tool)

**Interfaces:**
- Produces: `CareerSound.PageTurn`, which maps to `UI/page_turn`, and is preloaded with the other UI sounds.

- [ ] **Step 1: Update the importer.** Before it copies `f`, the importer deletes every file in `dest` whose stem equals `f.stem` (case-insensitive) and whose suffix is a different sound extension. It also deletes that file's `.meta`. It prints `removed <folder>/<name>`. Update the docstring: "A file replaces any same-named file with another sound extension."
- [ ] **Step 2: Add the sound.** Add `PageTurn` to `CareerSound` and `{ CareerSound.PageTurn, "page_turn" }` to `UiNames`.
- [ ] **Step 3: Copy the owner's pick and import.**
  Run: `cp /d/YARG-Career/sounds/candidates/page_4.mp3 /d/YARG-Career/sounds/UI/page_turn.mp3 && python YARG.Career/tools/import_career_sounds.py D:/YARG-Career/sounds`
  Expected: the output includes `removed UI/guitar_strings_going_down.wav`, `copied UI/guitar_strings_going_down.mp3` and `copied UI/page_turn.mp3`. `ls Assets/StreamingAssets/career/sounds/UI` shows no `guitar_strings_going_down.wav`.
- [ ] **Step 4: Commit** `feat(career): page-turn sound, new down take, importer drops stale extensions`.

### Task 2: `PageTurnCurve` — the turn's shape (pure, tested)

**Files:**
- Create: `YARG.Career/YARG.Career/Pages/PageTurnCurve.cs` (namespace `YARG.Career.Pages`, with Unity `.meta` created on the next compile)
- Test: `YARG.Career/YARG.Career.UnitTests/Pages/PageTurnCurveTests.cs`

**Interfaces:**
- Produces:
  - `public const float Seconds = 0.35f;`
  - `public static float Fold(float t)` is how far the turn has gone, 0..1. It is an ease-in-out (smoothstep) of `t`, where `t` = elapsed / `Seconds`, and it clamps.
  - `public static float PageShade(float t)` is the darkening on the moving page, from 0 to `MaxShade` = 0.55, and it equals `Fold(t) * MaxShade`.
  - `public static float SpineShade(float t)` is the shadow strip at the moving edge. It is `MaxShade * 4 * f * (1 - f)` where f = `Fold(t)`, so it's 0 at both ends and peaks mid-turn.

- [ ] **Step 1: Write the failing tests** `PageTurnCurveTests`:
  - `Fold(0) == 0`, `Fold(1) == 1`, `Fold(-1) == 0`, `Fold(2) == 1`, `Fold(0.5f)` within 1e-5 of 0.5.
  - `Fold` is non-decreasing over 101 samples of [0,1].
  - `PageShade(1)` within 1e-5 of 0.55, `PageShade(0) == 0`.
  - `SpineShade(0) == 0`, `SpineShade(1) == 0`, `SpineShade(0.5f)` within 1e-5 of 0.55.
- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter PageTurnCurve`. Expected: a compile FAIL (the type doesn't exist yet).
- [ ] **Step 3: Implement** `PageTurnCurve` (a static class) with the signatures above.
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): page turn curve`.

### Task 3: `CareerPageTurn` — the overlay

**Files:**
- Create: `Assets/Script/Career/Menus/GarageDays/CareerPageTurn.cs`
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs`. `Build` creates it after the four menus, as a child of the MenuManager transform.

**Interfaces:**
- Consumes: `PageTurnCurve` (Task 2), `CareerSounds.Play(CareerSound.PageTurn)` (Task 1).
- Produces:
  - `public static CareerPageTurn Instance { get; }`, which is null if it wasn't built.
  - `public void Turn(bool forward, Action swap)` plays the page-turn sound and turns. If capture is impossible, it runs `swap` at once with no animation.
  - `public void Finish()` jumps a turn in flight to its end. If the capture is still pending, it runs the swap now with no picture. It's safe to call any time.

- [ ] **Step 1: Build the overlay.** `static CareerPageTurn Create(Transform parent)` makes a GameObject with a `Canvas` set to `ScreenSpaceOverlay`, `sortingOrder = 500`, and the same `CanvasScaler` settings as `CareerMenus.CreateMenu`. It has no `GraphicRaycaster`, and every Graphic has `raycastTarget = false`. Its children:
  - `Clip` is a full-screen `RectMask2D`.
  - Inside `Clip`, `Page` is a full-screen `RawImage` whose pivot is (0, 0.5), on the spine.
  - Inside `Page`, `Shade` is a full-screen black `Image`.
  - `Edge` is a 60-px-wide `Image` with a horizontal black-to-clear gradient (a runtime `Texture2D` 64×1). It sits on `Clip`'s level, above `Page`.
  - The root stays inactive when idle.
- [ ] **Step 2: Turn.** `Turn` first calls `Finish()`. Then it plays the sound and starts a coroutine:
  - `yield return new WaitForEndOfFrame()`.
  - `tex = ScreenCapture.CaptureScreenshotAsTexture()` (on failure: run `swap` and stop).
  - Show the overlay with `Page.texture = tex`.
  - Run `swap` inside a try/finally, so a throwing swap still hides the overlay.
  - Animate for `PageTurnCurve.Seconds` on `Time.unscaledDeltaTime`.
  - In the animation, `f = Fold(t)`:
    - **Forward:** `Page.localScale.x = 1 - f`, `Shade.alpha = PageShade(t)`, and `Edge` sits at the page's right edge with `alpha = SpineShade(t) / 0.55`.
    - **Back:** `Page` scale stays 1, `Clip.padding.x` (left) = `f * width`, so the previous page sweeps in from the spine, and `Edge` sits at the clip boundary with `alpha = SpineShade(t) / 0.55`.
  - At the end, or on `Finish()`, deactivate the root, clear `Page.texture`, `Destroy(tex)`, and reset the scale and padding. `OnDestroy` also destroys any live texture and the gradient texture.
- [ ] **Step 3: Finish on input.** Subscribe to `Navigator.Instance.NavigationEvent` in `OnEnable` (unsubscribe in `OnDisable`) and call `Finish()` there. This runs before the scheme handles the press, so the press acts on the already-arrived menu.
- [ ] **Step 4: Compile.** Run the Unity compile pass: `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -logFile <scratch log>`. Expected: 0 `error CS` lines in the log.
- [ ] **Step 5: Commit** `feat(career): page turn overlay`, including the new `.meta` files.

### Task 4: Hook the career screens

**Files:**
- Modify: `Assets/Script/Career/Menus/CareerMenuBase.cs`
- Modify: `Assets/Script/Career/Menus/GarageDays/GarageControl.cs`
- Modify: `Assets/Script/Career/Menus/CareerSlotsMenu.cs` (`NewCareer`, `Open`, card setup ~L139–147, Back)
- Modify: `Assets/Script/Career/Menus/NewCareerMenu.cs` (`SlotOccupied` pop ~L310, pop+push to map ~L331–333)
- Modify: `Assets/Script/Career/Menus/TierMapMenu.cs` (`OpenTier` ~L267, pin setup ~L139/152)
- Modify: `Assets/Script/Career/Menus/TierMenu.cs` (outro pops ~L345, ~L350–351)

**Interfaces:**
- Consumes: `CareerPageTurn.Instance.Turn(bool, Action)` (Task 3).
- Produces, in `CareerMenuBase`:
  - `protected static void TurnForward(Action swap)` and `protected static void TurnBack(Action swap)`. With no `Instance`, both just run `swap`.
  - `protected virtual bool BackTurnsPage => true;`
  - `GarageControl.OpensPage` (bool, default false). When it's true, `Confirm` skips `ConfirmSound`.

- [ ] **Step 1: Base.** `Back()` keeps its Busy check, then calls `TurnBack(Manager.PopMenu)` if `BackTurnsPage` is true. If it's false, it calls `Manager.PopMenu()` alone. `CareerSlotsMenu` overrides `BackTurnsPage => false`, because that Back leaves career mode.
- [ ] **Step 2: Forward pushes.**
  - In `CareerSlotsMenu.NewCareer` and `Open`, wrap the `PushMenu` in `TurnForward`.
  - In `TierMapMenu.OpenTier`, do the same.
  - In `NewCareerMenu`, wrap the map hand-off as `TurnForward(() => { Manager.PopMenu(); CareerMenus.TierMap.SetSave(save); Manager.PushMenu(MenuManager.Menu.CareerTierMap); })`. This happens after the intro story, so the Start control keeps its `select` sound.
- [ ] **Step 3: Back pops.**
  - `NewCareerMenu` SlotOccupied uses `TurnBack(Manager.PopMenu)`.
  - `TierMenu` TierOutroThenMap uses `TurnBack(Manager.PopMenu)`.
  - FinalOutroThenSlots uses `TurnBack(() => { Manager.PopMenu(); Manager.PopMenu(); })`.
  - Keep the existing `FocusCurrentTier()` call before the turn.
- [ ] **Step 4: No double sound.**
  - Slot cards set `OpensPage = true` for the new-career and open-career confirms, and `false` for damaged ones (set it each time the cards refresh).
  - Map pins set `OpensPage = true` for open tiers, and `false` for locked ones.
- [ ] **Step 5: Build.**
  - Back up `D:\YARG-Career\Build\Play Career.bat`.
  - Run: `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -buildWindows64Player "D:/YARG-Career/Build/YARG.exe" -logFile <scratch log>`.
  - Expected:
    - 0 `error CS`, and `Build Finished, Result: Success.`
    - `Build/YARG_Data/StreamingAssets/career/sounds/UI` has `page_turn.mp3` and `guitar_strings_going_down.mp3`, and no `.wav` of that name. If the old `.wav` is still in the build folder, delete it.
    - `Play Career.bat` is still present.
  - Then run `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 6: Commit** `feat(career): page turn between career screens`, then `git push backup career`.
- [ ] **Step 7: Owner playtest.** Check each of these:
  1. Slots → map → setlist turns forward, and Back turns back, each with the page sound and no `select` on top.
  2. Back from the slots to the main menu: no turn, no page sound. Starting a gig: no turn. Story dialogs don't turn.
  3. Mash Green and Red fast: nothing lags, and no picture gets stuck.
  4. Green on a song right after arriving: the gig starts cleanly.
  5. Change the window size, then turn: the picture fills the screen.
  6. The new Down sound (back_4 take) plays on Down.
