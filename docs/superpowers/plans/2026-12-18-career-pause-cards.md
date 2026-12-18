# Career Pause, Fail and Band-Name Screens Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In career gigs, replace YARG's pause and SONG FAILED menus with Garage Days paper cards, and skin the Band Name text dialog.

**Architecture:** Pure text/choice logic lives in the `YARG.Career` assembly with NUnit tests. A Unity `CareerPauseCard` MonoBehaviour is attached by the existing `CareerGigLauncher.ApplyPauseRestrictions` hook as a child of YARG's QuickPlayPause / FailPause menu object; it hides that menu's own children, owns the navigation scheme, and calls the same `GenericPause` actions YARG's buttons call. `GenericPause` / `FailPause` skip pushing their scheme when a card is present.

**Tech Stack:** Unity 6000.3.5f2, C#, TextMeshPro, YARG `Navigator`/`NavigationScheme`, Garage Days kit (`Assets/Script/Career/Menus/GarageDays/GarageDays.cs`), NUnit (`YARG.Career/YARG.Career.UnitTests`).

**Spec:** `docs/superpowers/specs/2026-12-18-career-pause-cards-design.md`

## Global Constraints

- Only career gigs change (`CareerSession.Active`); Quickplay, practice, replay and setlist pauses keep YARG's look and behaviour.
- No new pause options: no practice, quick settings or no-fail in career gigs.
- Pause card: layout B, taped paper card on the left, tilted ~2°, venue visible behind under a Charcoal tint at ~60% alpha.
- Pause card copy: title `GIG PAUSED`; heading `<VENUE NAME UPPERCASE> · SONG n OF m` or `<VENUE> · ENCORE`; song title in marker; choices `Resume`, `Retry`, `Save replay`, `Back to venue`.
- Fail card: centered; heading + song title; tilted red `FAILED` stamp; choices `Retry`, `Back to venue`; no Red/back; input ignored for the first 0.5 s (unscaled).
- Selected choice: `GarageDays.Red` text with `scribble_ring` art around it and a small red pointer; others `GarageDays.DarkText`.
- Controls: Up/Down move (wrap around), Green confirms, Red = Resume on the pause card only. Sounds: `CareerSound.Up` / `Down` / `Select`.
- If the expected YARG menu is missing anything, YARG's stock menu shows and one warning is logged (same policy as `DialogSkin`).

## Review Focus

- Pausing, resuming and pausing again many times: exactly one card per menu object and balanced Navigator push/pop (no stacked schemes, no dead controller).
- Mashing strum/Green the moment a song fails: nothing is chosen in the first 0.5 s.
- Save replay opens YARG's message dialog over the card: after closing it, the card's controls work again.
- The gig song can't be found in the tier's list (stand-in swapped by a rematch, hash mismatch): heading falls back to the venue name only, no exception.
- A Quickplay song after a career gig in the same session: stock pause menu, YARG's controls (card never attached, `CareerSession.Active` false).

Tests: the fallback heading is Task 1 (`Heading_SongNotInTier_ShowsVenueOnly`); the other four are explicit items in Task 4's playtest checklist, since they live in Unity scene code with no test harness.

---

### Task 1: Pause card text and choices (pure logic)

**Files:**
- Create: `YARG.Career/YARG.Career/Gig/PauseCardModel.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/PauseCardModelTests.cs`

**Interfaces:**
- Produces:
  - `public enum PauseChoice { Resume, Retry, SaveReplay, BackToVenue }` (namespace `YARG.Career.Gig`)
  - `public static class PauseCardModel`
    - `string Heading(CareerSave save, int tierIndex, TierSong song, bool encore)`
    - `IReadOnlyList<PauseChoice> Choices(bool failed)`
    - `string Label(PauseChoice choice)` → `"Resume"`, `"Retry"`, `"Save replay"`, `"Back to venue"`
    - `int Move(int index, int delta, int count)` (wraps)

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void Heading_RegularSong_ShowsVenueAndPosition()
    // tier "The Garage", Songs [a,b,c,d,e], song = b, encore false
    => Assert.That(PauseCardModel.Heading(save, 0, b, false), Is.EqualTo("THE GARAGE · SONG 2 OF 5"));
[Test] public void Heading_MatchesByHashWhenNotSameInstance()
    // song is a new TierSong with b.SongHash → "THE GARAGE · SONG 2 OF 5"
[Test] public void Heading_Encore_ShowsEncore()
    // encore true → "THE GARAGE · ENCORE"
[Test] public void Heading_SongNotInTier_ShowsVenueOnly()
    // unknown hash → "THE GARAGE"
[Test] public void Heading_BadTierIndex_ReturnsEmpty()
    // tierIndex 9 or save null → ""
[Test] public void Choices_Pause_HasFourInOrder()
    // Choices(false) == [Resume, Retry, SaveReplay, BackToVenue]
[Test] public void Choices_Failed_RetryThenBack()
    // Choices(true) == [Retry, BackToVenue]
[Test] public void Move_Wraps()
    // Move(0,-1,4)==3; Move(3,1,4)==0; Move(1,1,4)==2; Move(0,1,0)==0
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter PauseCardModelTests`
Expected: build error, `PauseCardModel` not found.

- [ ] **Step 3: Implement `PauseCardModel` in `YARG.Career/YARG.Career/Gig/PauseCardModel.cs`**

Position = index in `tier.Songs` by reference, else first match on `SongHash` (ordinal), plus 1; `m` = `tier.Songs.Count`. Venue = `tier.Name.ToUpperInvariant()`. Separator is `" · "` (U+00B7). The career folders carry Unity `.meta` files; Unity creates them for `Gig/` and the new file on Task 2's compile pass, so commit them in Task 2.

- [ ] **Step 4: Run tests**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests`
Expected: all pass (521 + 8).

- [ ] **Step 5: Commit** — `feat(career): pause card heading and choices`

---

### Task 2: Band Name dialog in Garage Days

**Files:**
- Modify: `Assets/Script/Career/Menus/GarageDays/DialogSkin.cs` (add `StyleInput`)
- Modify: `Assets/Script/Career/Menus/StoryPanel.cs:135-145` (`TextAsync`)

**Interfaces:**
- Produces: `public static void DialogSkin.StyleInput(Dialog dialog)` — best-effort, logs via `Warn`.

- [ ] **Step 1:** In `TextAsync`, after `ShowRenameDialog`, call `DialogSkin.Apply(dialog, null, null, story: false)` then `DialogSkin.StyleInput(dialog)`.
- [ ] **Step 2:** `StyleInput`: for the dialog's `TMP_InputField`: background `Image` color `GarageDays.Input`; `textComponent` and placeholder font `GarageDays.TypeFont`, text color `GarageDays.DarkText`, placeholder `DarkText` at 50% alpha; `caretColor = GarageDays.Red`, `customCaretColor = true`; `selectionColor` Red at 35% alpha. Also recolor any outline/border `Image` child of the field to `GarageDays.Brown`.
- [ ] **Step 3: Compile check** — Run Unity batch compile:
  `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath D:/YARG-Career/YARG -logFile D:/YARG-Career/compile-pause.log`
  Expected: exit 0, no `error CS` in the log.
- [ ] **Step 4: Commit** — `feat(career): band name dialog in Garage Days`

---

### Task 3: Career pause and fail cards

**Files:**
- Create: `Assets/Script/Career/Menus/GarageDays/CareerPauseCard.cs`
- Modify: `Assets/Script/Career/CareerGigLauncher.cs:273` (`ApplyPauseRestrictions`, attach at the end)
- Modify: `Assets/Script/Gameplay/HUD/Pause/GenericPause.cs` (`OnEnable`/`OnDisable` guard, `// CAREER:` comments)
- Modify: `Assets/Script/Gameplay/HUD/Pause/FailPause.cs` (`OnEnable` guard)
- Modify: `Assets/Script/Gameplay/HUD/Pause/PauseMenuManager.cs` (expose the song header for hiding)

**Interfaces:**
- Consumes: Task 1 `PauseCardModel`, `PauseChoice`.
- Produces:
  - `public class CareerPauseCard : MonoBehaviour`
    - `public static void Attach(GameObject menu)` — no-op unless `CareerSession.Active` and the menu's `PauseMenuObject.Menu` is `QuickPlayPause` or `FailPause`; idempotent (reuses an existing card child).
    - `public static bool Handles(GameObject menu)` — true when a card is attached to that menu.
  - `PauseMenuManager.CareerSongHeader` (`GameObject`, `// CAREER:`) — the child of the manager holding `_songText`'s header bar.

- [ ] **Step 1: Guards.** `GenericPause.OnEnable`/`OnDisable`: `if (CareerPauseCard.Handles(gameObject)) return;` before push/pop. `FailPause.OnEnable`: same guard before `HandleNavigationScheme()`.
- [ ] **Step 2: Hook.** Last line of `ApplyPauseRestrictions`: `CareerPauseCard.Attach(menu);` (it already returns early outside career gigs).
- [ ] **Step 3: Build the card** in `Attach`: on first attach, deactivate and remember the menu's existing direct children, then add a full-screen `CareerPauseCard` child: Charcoal tint (alpha 0.6), `GarageDays.PaperSheet` with `GarageDays.Tape`; pause = left (≈ x 4–33 % of width, y 16–84 %, tilt +2°), fail = centered (≈ 38 % × 70 %, tilt +1°). Contents per Global Constraints, built with `GarageDays.Text`/`Hand`/`Img` (title in `TitleFont` Red; heading in `TypeFont`; song title and choices in `HandFont`). Fail stamp: `TitleFont` "FAILED", Red, outlined box, tilt −10°. Selection ring: `Img(..., "scribble_ring", ...)` behind the selected label. Song title from `CareerSession.Song.Title`, heading from `PauseCardModel.Heading(CareerSession.Save, CareerSession.TierIndex, CareerSession.Song, CareerSession.IsEncore)`. Refresh texts on every `Attach` (the menu object is reused across pauses and retries).
- [ ] **Step 4: Controls.** `OnEnable`: reset selection to 0, hide `CareerSongHeader`, record `Time.unscaledTime`, push a `NavigationScheme` with Up, Down, Green (`Menu.Common.Confirm`), and Red (`Menu.Common.Back` → Resume) only for the pause card. `OnDisable`: pop it, re-show the header. Fail card ignores input for 0.5 s after enable.
- [ ] **Step 5: Actions** via the menu's `GenericPause` component: Resume → `Back()`, Retry → `Restart()`, SaveReplay → `SaveReplay()`, BackToVenue → `BackToLibrary()`. Play `CareerSound.Select` on confirm, `Up`/`Down` on move.
- [ ] **Step 6: Fallback.** Wrap building in try/catch: on failure, reactivate the remembered children, destroy the partial card, log one warning, and `Handles` returns false so YARG's scheme is used.
- [ ] **Step 7: Compile check** (same command as Task 2). Expected: no `error CS`.
- [ ] **Step 8: Run unit tests** — `dotnet test YARG.Career/YARG.Career.UnitTests`, all pass.
- [ ] **Step 9: Commit** — `feat(career): Garage Days pause and fail cards`

---

### Task 4: Build and owner playtest

- [ ] **Step 1: Build the player**
  `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath D:/YARG-Career/YARG -buildWindows64Player D:/YARG-Career/Build/YARG.exe -logFile D:/YARG-Career/build-pause.log`
  Expected: `Build Finished, Result: Success.`
- [ ] **Step 2: Hand the owner this checklist** (launch with `Play Career.bat`):
  1. New Career → rename band: paper dialog, typing works, Cancel/Confirm reachable by controller.
  2. Career gig → pause: left card, heading `<VENUE> · SONG n OF m`, lane visible; Up/Down wrap with sounds; Red resumes.
  3. Pause/resume ten times quickly, then use the controller: still responds.
  4. Retry and Back to venue from pause both work.
  5. Save replay: YARG's message shows; after closing it the card still works.
  6. Fail a song while mashing: nothing picked in the first half-second; FAILED card centered; Retry and Back to venue work.
  7. Encore gig pause shows `ENCORE`.
  8. Quickplay song afterwards: stock YARG pause menu.
- [ ] **Step 3:** Update `D:\YARG-Career\NOTES.md` "playtests owed" with the checklist. No push or release without asking.
