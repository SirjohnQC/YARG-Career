# Career Fame Page and Gig Report Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A two-page fame page off the tour map, a Garage Days "gig report" over YARG's score screen in career passes, then a public download a friend can use without GitHub.

**Architecture:** The numbers (venue ledger, "where to get more", the report's gain/stamp/goal) are pure functions in `YARG.Career` with NUnit tests. The fame page is a new code-built career menu like `TierMenu`. The gig report is a code-built overlay that `ScoreScreenMenu` creates through a few `// CAREER:` lines. Release is a portable launcher, a zip script, and a GitHub release on the (then public) backup repo.

**Tech Stack:** C# (netstandard2.1 logic, Unity 6000.3.5f2 UI, TextMeshPro, GarageDays kit), NUnit (net8.0), Python 3 for the zip script, `gh` CLI.

**Spec:** `docs/superpowers/specs/2026-12-15-career-fame-page-gig-report-design.md` (fame rules: `docs/superpowers/specs/2026-12-15-career-fame-design.md`)

## Global Constraints

- Fame rules, numbers, wall, call-back and reroll do not change.
- YARG's own files are touched only with `// CAREER:`-marked lines; no YARG prefab or art edits; nothing changes outside career gigs.
- The score screen still records the result exactly once (`RecordCareerPass`); the report only displays and never blocks Continue.
- No gig report for failed songs. No AI text on the fame page.
- Fame UI (button, fame line, meter) only when `Fame.Applies(save)` (Medium and up).
- Push only to remote `backup` (github.com/SirjohnQC/YARG-Career); never to `origin`/YARC-Official. LGPL-3.0.
- Unity compile pass: `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -logFile <scratch>/compile.log` → no `error CS`.
- Tests: `dotnet test YARG.Career/YARG.Career.UnitTests` → `Failed: 0`.

## Review Focus

1. Brand-new career (nothing passed): the ledger lists open venues with 0s and "where to get more" lists unplayed songs at +100 — `FameReport_NewCareer_ListsUnplayedAtFullRoom` (Task 1).
2. Every open song at 100 fame: "where to get more" is empty and the page says so instead of showing a blank page — `WhereToGetMore_AllMaxed_IsEmpty` (Task 1).
3. Locked encores and locked venues never appear; a rerolled song shows 0 — `Venues_SkipLockedEncoreAndVenue`, `Venues_RerolledSongShowsZero` (Task 1).
4. A pass that reaches a venue: the report keeps that venue as the goal, marked reached, not the venue after it — `GigFame_Reached_KeepsReachedVenueAsGoal` (Task 2).
5. A band score screen with no card for the career profile: no report, no exception, YARG's screen untouched (reviewer reads `GigReport.Show` guard; not unit-testable).

---

### Task 1: Fame report logic

**Files:**
- Create: `YARG.Career/YARG.Career/Progression/FameReport.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/FameReportTests.cs` (reuse `FameTests.MakeSave(tiers, difficulty)`)

**Interfaces:**
- Produces:
  - `sealed class FameSongLine { int TierIndex; int Slot /* -1 = encore */; bool IsEncore; TierSong Song; int Fame; int Room /* 100 - Fame */; string Venue; }`
  - `sealed class FameVenueGroup { int TierIndex; string Venue /* tier.Name */; int Subtotal; List<FameSongLine> Songs; }`
  - `static List<FameVenueGroup> FameReport.Venues(CareerSave save)` — unlocked venues in order; songs in setlist order, then the encore only if `CareerProgress.IsEncoreUnlocked(tier)`; `Fame = Fame.SongFame(Fame.BestStars(song))`.
  - `static List<FameSongLine> FameReport.WhereToGetMore(CareerSave save, int max = 6)` — all lines from `Venues`, `Room > 0`, ordered by `Room` descending, ties by venue then slot (encore last), take `max`.
  - `static string FameReport.ManagerTip(CareerSave save)` — when `Fame.WaitingTier(save) >= 0` and the list is not empty: `$"Nail {top.Song.Title} and {waitingVenue} will call."`; otherwise `"Keep the crowds coming."`

- [ ] **Step 1: Write the failing tests**
  - `FameReport_NewCareer_ListsUnplayedAtFullRoom`: MakeSave(3) (tier 0 unlocked only) → `Venues` has 1 group with `save.Tiers[0].Songs.Count` lines (encore still locked), every `Fame == 0`, `Subtotal == 0`; `WhereToGetMore` count = min(6, songs), every `Room == 100`.
  - `Venues_SkipLockedEncoreAndVenue`: tier 0 songs passed except none of encore; tier 1 locked → one group, encore present only once all songs passed (assert absent before, present after).
  - `Venues_SubtotalSumsSongs`: pass two tier-0 songs at 4.0 → `Subtotal == 102`.
  - `Venues_RerolledSongShowsZero`: passed song then `Passed=false, Rerolled=true, BestStars=0, BestExactStars=0` → its line `Fame == 0`.
  - `WhereToGetMore_RanksByRoomThenOrder`: song 0 at 4.0 (room 49), song 1 at 2.0 (room 94), others unplayed (room 100) → order: unplayed in slot order, then slot 1, then slot 0; `max` respected.
  - `WhereToGetMore_AllMaxed_IsEmpty`: all open songs (and unlocked encore) at 5.0 → empty; `ManagerTip == "Keep the crowds coming."`
  - `ManagerTip_NamesTopSongAndWaitingVenue`: clear tier 0 low (wall, `FameTests.MakeSave(3)` Medium) → tip contains the top song's title and `save.Tiers[1].Name`.

- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter FameReportTests` → FAIL (FameReport missing).
- [ ] **Step 3: Implement `FameReport` as above.**
- [ ] **Step 4: Run** the filter → PASS; whole suite → `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): fame report — venue ledger and where to get more`

### Task 2: Gig fame summary logic

**Files:**
- Create: `YARG.Career/YARG.Career/Progression/GigFame.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/GigFameTests.cs`

**Interfaces:**
- Consumes: `AttemptOutcome`, `Fame.*`.
- Produces:
  - `enum GigStamp { None, FirstPlay, NewBest }`
  - `readonly struct GigFameSummary { bool ShowsFame; int Gain; GigStamp Stamp; float BestAfter; int FameAfter; int GoalTier /* -1 none */; int GoalRequired; bool GoalReached; }`
  - `static GigFameSummary GigFame.Summarize(CareerSave save, TierSong song, int fameBefore, float bestBefore, AttemptOutcome outcome)` — called after the pass is recorded.
    - `ShowsFame = Fame.Applies(save)`; `FameAfter = Fame.BandFame(save)`; `Gain = max(0, FameAfter - fameBefore)`.
    - `BestAfter = Fame.BestStars(song)`; `Stamp = bestBefore <= 0 ? FirstPlay : BestAfter > bestBefore ? NewBest : None` (stamps also on Easy).
    - Goal: `outcome.Fame == FameEvent.Reached` → `GoalTier = outcome.ReachedTier, GoalReached = true`; else `GoalTier = Fame.NextGoalTier(save)`, `GoalReached = GoalTier >= 0 && FameAfter >= Required`. `GoalRequired = GoalTier >= 0 ? Fame.Required(save, GoalTier) : 0`.

- [ ] **Step 1: Write the failing tests**
  - `GigFame_FirstPass_StampsFirstPlayWithGain`: record a first pass at 4.0 on Medium via `CareerProgress.Record`, with fameBefore 0 / bestBefore 0 → `Stamp == FirstPlay`, `Gain == 51`.
  - `GigFame_BetterReplay_StampsNewBest`: best 3.0 → replay 4.0 → `NewBest`, `Gain == 51 - 22`.
  - `GigFame_TinyImprovement_NewBestNoGain`: best 4.00 → 4.004 → `NewBest`, `Gain == 0`.
  - `GigFame_WorseReplay_NoStamp`: best 4.0 → replay 3.0 → `None`, `Gain == 0`.
  - `GigFame_Reached_KeepsReachedVenueAsGoal`: the `Replay_ThatCrossesTheBar_Reaches` setup → `GoalTier == 1`, `GoalReached`, `GoalRequired == Fame.Required(save, 1)`.
  - `GigFame_Wall_GoalIsWaitingVenue`: `ClearTier(save,0,2f)` outcome → `GoalTier == 1`, `!GoalReached`.
  - `GigFame_Easy_HidesFameKeepsStamp`: Easy save, first pass → `!ShowsFame`, `Stamp == FirstPlay`.
- [ ] **Step 2: Run** `--filter GigFameTests` → FAIL.
- [ ] **Step 3: Implement `GigFame.Summarize`.**
- [ ] **Step 4: Run** filter → PASS; suite → `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): gig fame summary for the report`

### Task 3: Setlist stamp out, song preselect in

**Files:**
- Modify: `YARG.Career/YARG.Career/Progression/CareerFlow.cs` (remove `ReturnPlan.FameStamp` and its assignment)
- Modify: `YARG.Career/YARG.Career.UnitTests/Progression/CareerFlowTests.cs` (drop `FameStamp` assertions; keep the rest)
- Modify: `Assets/Script/Career/Menus/TierMenu.cs` (remove `ShowFameStamp`, `_fameBefore/_bestBefore`, `StampSeconds`; `SetContext` loses `fameBefore, bestBefore`, gains `string selectSongHash = null` that selects that song's row on show — encore matched by hash too)
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs:144` (drop the two args)

**Interfaces:**
- Produces: `TierMenu.SetContext(CareerSave save, int tierIndex, ReturnPlan plan, AttemptRecord reaction, string selectSongHash = null)`.
- `CareerSession.FameBefore/BestBefore` stay (Task 5 reads them).

- [ ] **Step 1:** Remove the `FameStamp` assertions in CareerFlowTests; add nothing. Run suite → compile FAIL until CareerFlow changes (or PASS if tests only read it — then delete the field and see the test project compile).
- [ ] **Step 2:** Remove `FameStamp` from `CareerFlow`; suite → `Failed: 0`.
- [ ] **Step 3:** TierMenu/CareerMenus edits above; Unity compile pass → 0 `error CS`.
- [ ] **Step 4: Commit** `refactor(career): fame stamp leaves the setlist; setlist can open on a song`

### Task 4: Fame page

**Files:**
- Create: `Assets/Script/Career/Menus/FameMenu.cs` (`class FameMenu : CareerMenuBase`)
- Modify: `Assets/Script/Menu/MenuManager.cs` (`// CAREER:` add `CareerFame` to `Menu` enum, appended after `CareerTier`)
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs` (`public static FameMenu Fame`, `CreateMenu<FameMenu>(menuManager, MenuManager.Menu.CareerFame, "Fame")`)
- Modify: `Assets/Script/Career/Menus/TierMapMenu.cs` (Blue entry `"Menu.Common.Fame"` when `Fame.Applies(_save)` → `CareerMenus.Fame.SetContext(_save)`; `TurnForward(() => Manager.PushMenu(MenuManager.Menu.CareerFame))`)
- Modify: `Assets/StreamingAssets/lang/en-US.json` (add `"Fame": "Fame"` next to `"Reroll"` under Menu.Common, line ~129; the entry key is `"Menu.Common.Fame"`)

**Interfaces:**
- Consumes: `FameReport.Venues/WhereToGetMore/ManagerTip`, `TierMenu.SetContext(..., selectSongHash)`, the map's meter text logic (extract the map's "{fame} / {req} · need N more for {venue}" builder into a shared static `FameMeterText(CareerSave save)` in TierMapMenu or GarageDays so both pages use it).
- Produces: `FameMenu.SetContext(CareerSave save)`.

Layout (1920×1080, Garage Days kit, mockup option A):
- Left paper sheet (≈70,170 → 930,1000): "FAME" black strip; total in `GarageDays.Hand` red ~110 pt; meter + line (shared builder); scrollable ledger: per group a heading row "{Venue} — {Subtotal}" (dim), then rows "{n}. {Title}" · whole stars (`GarageDays.Stars`, 0 shown as "—") · "{Fame}" red marker. Encore row label "Encore: {Title}".
- Right paper sheet (≈990,170 → 1850,860, rotated 1°, tape): title "WHERE TO GET MORE"; rows "{Title} · {Venue}" · stars or "not played" · "+{Room}" red; empty list → hand line "Every song is maxed out. Legend status."
- Sticky note under the right sheet: `ManagerTip` signed `— {StoryPromptBuilder.ManagerName(save)}` (capitalized).
- Navigation: right rows are the default group; Left/Right switch focus between ledger and right list; Up/Down move and scroll; Green on any song row → `CareerMenus.Tier.SetContext(_save, line.TierIndex, null, null, line.Song.SongHash)` then `TurnForward(() => Manager.PushMenu(MenuManager.Menu.CareerTier))`; Back → page turn back (base behaviour).

- [ ] **Step 1:** Implement the above; Unity compile pass → 0 `error CS`, no new career warnings.
- [ ] **Step 2: Commit** `feat(career): fame page off the tour map`

### Task 5: Gig report over the score screen

**Files:**
- Create: `Assets/Script/Career/Menus/GarageDays/GigReport.cs` (MonoBehaviour on its own overlay Canvas, sorting above the score screen, below dialogs)
- Modify: `Assets/Script/Menu/ScoreScreen/ScoreScreenMenu.cs` (`// CAREER:` lines only)

**Interfaces:**
- Consumes: `GigFame.Summarize`, `CareerSession.Save/TierIndex/Song/IsEncore/FameBefore/BestBefore/LastOutcome`, `GarageDays.VenuePhoto/Polaroid/Stamp/Stars/Hand/Text`, the shared meter text from Task 4.
- Produces:
  - `static GigReport GigReport.Show(Transform parent, SongEntry song, YargPlayer player, BaseStats stats)` — returns null (and logs) if `!CareerSession.Active`.
  - `void SetVisible(bool visible)`; `static void Hide(GigReport r)` destroys it.

ScoreScreenMenu hooks:
- `RecordCareerPass` returns the career player's `(player, stats)` when it recorded (or null); `OnEnable` calls `GigReport.Show(...)` with it and stores `_careerReport`.
- `ToggleAdvancedStats` also calls `_careerReport?.SetVisible(!_showAdvancedStats)`.
- `OnDisable` destroys `_careerReport`.

Sheet content (mockup option A): black strip with song title; "{artist} · {instrument} · {difficulty}"; score `N0` in marker; whole stars red + "{exact:0.00} stars"; stamp FIRST PLAY / NEW BEST; fame line "+{Gain} FAME" big marker if `ShowsFame && Gain > 0`, else if `ShowsFame` small "no new fame — best is {BestAfter:0.00}★"; stats rows: Notes "{hit} / {total}  {pct}%", Max streak, Star Power phrases "{hit} / {total}", Overstrums · ghost inputs only for `GuitarStats`; meter when `ShowsFame && GoalTier >= 0`: reached → full fill, "enough for {venue}!", else the shared "need N more for {venue}"; venue Polaroid right with CLEARED (or ENCORE CLEARED) stamp.

- [ ] **Step 1:** Implement; Unity compile pass → 0 `error CS`.
- [ ] **Step 2: Commit** `feat(career): Garage Days gig report on the score screen`

### Task 5b: Build version on the career page (owner request 2026-12-15)

**Files:**
- Create: `YARG.Career/YARG.Career/CareerVersion.cs` (`public static class CareerVersion { public const string Version = "0.1.0"; public static string Label => $"YARG Career v{Version}"; }`)
- Test: `YARG.Career/YARG.Career.UnitTests/CareerVersionTests.cs` — `Label_ReadsYargCareerAndVersion`: `Assert.That(CareerVersion.Label, Is.EqualTo("YARG Career v0.1.0"))`.
- Modify: `Assets/Script/Career/Menus/CareerSlotsMenu.cs` — the label in small Special Elite, dim ink, bottom-right of the page above the help bar.

- [ ] RED (test before the class) → GREEN; Unity compile → 0 `error CS`; commit `feat(career): build version on the career page`.
- The release tag in Task 7 is `career-v{CareerVersion.Version}`.

### Task 6: Build, push, playtest

- [ ] Back up `D:\YARG-Career\Build\Play Career.bat`; build player (`-buildWindows64Player "D:/YARG-Career/Build/YARG.exe"`) → `Build Finished, Result: Success.`, 0 `error CS`; bat still present.
- [ ] Suite → `Failed: 0`. `git push backup career`.
- [ ] Owner checklist: Blue Fame on the map (Medium+, none on Easy); ledger numbers match setlist; "where to get more" opens the setlist on that song; Back returns to the fame page; gig report on pass with +FAME / NEW BEST / FIRST PLAY; Show Advanced toggles to YARG's card; failed song still uses the fail flow; setlist no longer stamps.

### Task 7: Public download for a friend

**Files:**
- Create: `YARG.Career/tools/release/Play Career.bat`
- Create: `YARG.Career/tools/release/HOW TO PLAY.txt`
- Create: `YARG.Career/tools/make_release.py`

- [ ] **Step 1: Portable launcher** — `Play Career.bat`:
```bat
@echo off
rem YARG Career - keeps career saves next to the game; uses YARC Launcher's songs if installed.
cd /d "%~dp0"
set "YARC=%LOCALAPPDATA%\YARC"
if exist "%YARC%" (
  start "" "YARG.exe" -persistent-data-path "%~dp0career-data" -download-location "%YARC%"
) else (
  start "" "YARG.exe" -persistent-data-path "%~dp0career-data"
)
```
- [ ] **Step 2: HOW TO PLAY.txt** — plain steps: unzip anywhere; install YARC Launcher (https://yarg.in) and download the official setlist (free) or add your own songs in Settings → Songs; double-click "Play Career.bat"; Windows SmartScreen "More info → Run anyway"; saves live in `career-data`; license LGPL-3.0, source link https://github.com/SirjohnQC/YARG-Career.
- [ ] **Step 3: `make_release.py <build_dir> <out_zip>`** — zips the build into a top folder `YARG-Career/`, excluding `*_BurstDebugInformation_DoNotShip`, `YARG.provenance.json` and the build's own `Play Career.bat`, then adds the two release files. Verify: `python -I YARG.Career/tools/make_release.py D:/YARG-Career/Build <scratch>/YARG-Career-v0.1.0-win64.zip` and list the zip → contains `YARG-Career/YARG.exe`, `YARG-Career/Play Career.bat`, `YARG-Career/HOW TO PLAY.txt`, no `DoNotShip`, no `D:\` path inside the bat; size < 2 GB.
- [ ] **Step 4: Pre-public scan** — `git log -p backup/career | grep -E -i "ghp_|sk-[a-z0-9]{20}|api[_-]?key\s*=|password\s*="` and `git grep -i "sirjohn\|jocloutier"` → nothing outside expected false positives (read each hit; stop and report any real secret).
- [ ] **Step 4b: Repo front page** (owner request) — keep YARG's README as `docs/YARG-README.md` (git mv) and write a new root `README.md`: title + one-line pitch; a big "⬇ Download the latest release" link to `https://github.com/SirjohnQC/YARG-Career/releases/latest`; 2–3 screenshots in `docs/images/` (owner's setlist screenshot `C:\Users\Sirjohn\Pictures\Screenshots\Screenshot 2026-12-15 134635.png`, plus tour map / fame page / gig report captured from the player if available); "What's in it" (tiers + encores, AI story with your manager, fame + reroll, Garage Days scrapbook look, sounds); "How to play" (the HOW TO PLAY steps); "Built on YARG" credit with link to https://github.com/YARC-Official/YARG, "unofficial, not affiliated"; license LGPL-3.0. Also `gh repo edit SirjohnQC/YARG-Career --description "Guitar Hero-style career mode for YARG: venues, encores, fame, and a story that writes itself." --add-topic yarg,rhythm-game,guitar-hero,career-mode,unity`.
- [ ] **Step 5: Commit** the README, images and `chore(career): portable launcher and release zip script`; push `backup`.
- [ ] **Step 6: Go public and release** (owner approved 2026-12-15):
  `gh repo edit SirjohnQC/YARG-Career --visibility public --accept-visibility-change-consequences`;
  `gh release create career-v0.1.0 <zip> --repo SirjohnQC/YARG-Career --target career --title "YARG Career v0.1.0" --notes-file <notes>` (notes: what it is, the HOW TO PLAY steps, "unofficial fork of YARG, not affiliated with YARC").
  Expected: release URL printed; `gh release view career-v0.1.0 --repo SirjohnQC/YARG-Career` lists the zip.
- [ ] **Step 7:** Hand the owner the release page link for the friend.
