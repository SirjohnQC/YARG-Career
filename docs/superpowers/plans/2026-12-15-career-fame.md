# Career Fame + Song Reroll Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fame from best fractional stars gates each next venue on Medium+ careers, your manager voices the
wall and the call-back, and every setlist spot can be rerolled once.

**Architecture:** Fame is never stored: a pure `Fame` class calculates it from each song's saved best exact
stars (approach A). `CareerProgress` gains a fame event next to its progress event; `CareerFlow` turns both
into a return plan; the Unity menus draw the meter, the stamp and the reroll. Reroll reuses
`SetlistBuilder`'s same-bucket picker.

**Tech Stack:** C# (netstandard2.1, LangVersion 9) in `YARG.Career`, NUnit tests in
`YARG.Career.UnitTests` (net8.0), Unity 6000.3.5f2 uGUI + TextMeshPro + DOTween in `Assets/Script/Career`.

**Spec:** `docs/superpowers/specs/2026-12-15-career-fame-design.md` (read it; it is the authority).

## Global Constraints

- Fame exists only when `save.Difficulty` is Medium, Hard or Expert. Easy: no fame numbers anywhere, no wall.
- `SongFame(stars) = round(100 · (min(stars, 5) / 5)³)`; gold stars count as 5; unpassed songs earn 0.
- `Required(n) = round(Curve(3.5) · songs in tiers 0..n-1, encores included)`; `Curve` unrounded (34.3), so
  5+encore per tier gives 206, 412. Tier 0 needs nothing.
- Nothing a save already opened ever re-locks (unlocked tiers, opened encores, completed tiers).
- Old saves load: a song with no exact best counts its whole-star best (3 → 3.00).
- Copy is Garage Days style; the manager is "your manager" when the cast has none.
- Commit after each task; push only `git push backup career` (origin push is disabled; never push origin).
- Unit tests: `dotnet test YARG.Career/YARG.Career.UnitTests` → `Failed: 0`. Unity compile pass:
  `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -logFile <scratch>/compile.log`
  → 0 `error CS` lines (new `.cs` in `YARG.Career` get their `.meta` from this pass; commit them).

## Review Focus

1. Reroll of a passed song in a tier whose encore is open or whose next venue is open: nothing re-locks
   (Task 4 test `Reroll_PassedSong_KeepsEncoreAndNextTierOpen`).
2. Reroll of a passed encore while the next venue is fame-walled: the walled venue can still break through on
   fame (Task 4 test `Reroll_PassedEncore_WaitingVenueCanStillOpen`).
3. A replay of an already-passed encore that lifts fame past the bar unlocks the waiting venue (today that
   path returns early) (Task 2 test `EncoreReplay_CanBreakThrough`).
4. An old save (no exact stars, tiers already unlocked beyond what fame allows) loads and nothing re-locks
   (Task 2 test `OldSave_UnlockedTiersStayUnlocked`).
5. Easy career passing an encore with 0 fame opens the next venue (Task 2 test `Easy_NeverWalls`).

---

### Task 1: Fame math

**Files:**
- Create: `YARG.Career/YARG.Career/Progression/Fame.cs`
- Modify: `YARG.Career/YARG.Career/Model/TierSong.cs` (add `public float BestExactStars;`, `public bool Rerolled;`)
- Modify: `YARG.Career/YARG.Career/Model/CareerTier.cs` (add `public bool EncoreKeptOpen;`, `public bool CompletedKept;` — set only by reroll, Task 4)
- Modify: `YARG.Career/YARG.Career/Progression/CareerProgress.cs` (`IsEncoreUnlocked` → `t.EncoreKeptOpen || <today's rule>`; `IsTierComplete` → `t.CompletedKept || <today's rule>`)
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/FameTests.cs`

**Interfaces:**
- Produces (`static class Fame`, namespace `YARG.Career.Progression`):
  - `float Curve(float stars)` — unrounded `100·(clamp(stars,0,5)/5)³`
  - `int SongFame(float stars)` — `round(Curve)` (MidpointRounding.AwayFromZero)
  - `float BestStars(TierSong s)` — `!s.Passed ? 0 : s.BestExactStars > 0 ? s.BestExactStars : s.BestStars`
  - `int BandFame(CareerSave s)` — sum of `SongFame(BestStars(x))` over all songs + encores
  - `bool Applies(CareerSave s)` — `s.Difficulty != Difficulty.Easy`
  - `int Required(CareerSave s, int tierIndex)` — 0 for tier 0; else `round(Curve(3.5f) · songs+encores in tiers < tierIndex)`
  - `int WaitingTier(CareerSave s)` — first tier n ≥ 1 with `!Unlocked && IsTierComplete(tiers[n-1])`, else -1
  - `int NextGoalTier(CareerSave s)` — `WaitingTier` if ≥ 0, else the first tier with `!Unlocked`, else -1 (all open)
  - `string? Reputation(CareerSave s)` — null if `!Applies` or no passed song; ratio = `BandFame / (Curve(3.5f) · passedSongCount)`; `<0.6 "shaky"`, `<0.9 "scraping by"`, `<1.2 "solid"`, `<1.6 "buzzing"`, else `"hot"`
  - `bool RoomToGrow(TierSong s)` — `s.Passed && BestStars(s) < 4f`

- [ ] **Step 1: Write failing tests** in `FameTests.cs`:
  - `SongFame_MatchesSpecTable`: (1→1, 2→6, 3→22, 3.5→34, 3.87→46, 4→51, 4.5→73, 5→100, 6.2→100, 0→0)
  - `BestStars_FallsBackToWholeStars`: passed song with `BestStars=3, BestExactStars=0` → 3f; with `BestExactStars=3.87f` → 3.87f; unpassed → 0
  - `Required_IsThreeAndAHalfStarAverage`: save with 3 tiers of 5 songs + encore → `Required(s,0)==0`, `(s,1)==206`, `(s,2)==412`
  - `WaitingTier_FindsLockedTierAfterCompletedOne`: tier 0 complete, tier 1 locked → 1; tier 1 unlocked → -1
  - `NextGoalTier_FallsBackToFirstLocked`: tier 0 incomplete, tiers 1–2 locked → 1; all unlocked → -1
  - `Reputation_NullOnEasyOrNoPasses_AndBandsOtherwise`: Easy → null; Medium with 6 passed songs at 3.5 → "solid"; at 2.0 → "shaky"; at 5.0 → "hot"
  - `KeptFlags_KeepEncoreAndCompletionOpen`: tier with an unpassed song but `EncoreKeptOpen=true` → `IsEncoreUnlocked` true; `CompletedKept=true` → `IsTierComplete` true
- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter Fame` → compile FAIL (no `Fame`).
- [ ] **Step 3: Implement** the interfaces above and the model fields.
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests` → `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): fame math`.

### Task 2: Recording results with fame events

**Files:**
- Modify: `YARG.Career/YARG.Career/Model/AttemptRecord.cs` (add `public float ExactStars;`)
- Modify: `YARG.Career/YARG.Career/Progression/CareerProgress.cs`
- Modify: `YARG.Career/YARG.Career/CareerService.cs` (`Record` returns `AttemptOutcome`)
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/CareerProgressTests.cs`

**Interfaces:**
- Consumes: Task 1 `Fame.*`.
- Produces:
  - `public enum FameEvent { None, Wall, Reached }` (in `CareerProgress.cs`)
  - `public readonly struct AttemptOutcome { public ProgressEvent Progress { get; } public FameEvent Fame { get; } public int ReachedTier { get; } ctor(progress, fame, reachedTier=-1) }`
  - `public static AttemptOutcome CareerProgress.Record(CareerSave save, AttemptRecord a)`; existing `RecordAttempt(save, a)` stays as `=> Record(save, a).Progress` so current tests keep passing.
  - `CareerService.Record(CareerSave, AttemptRecord)` returns `AttemptOutcome`.

Rules inside `Record` (validation unchanged; history add unchanged; fail → `None/None`):
1. On a pass, update `Passed`, `BestStars`, `BestAccuracy` as today, and `BestExactStars = max(BestExactStars, a.ExactStars)`.
2. First pass of an encore with a next tier: if `Fame.Applies && Fame.BandFame < Fame.Required(save, next)` → do **not** unlock; return `(TierCompleted, Wall)`. Otherwise unlock as today → `(TierCompleted, None)`. Last tier → `CareerCompleted` as today.
3. Every other pass (including encore replays — move the early `wasPassed` return below this check): if `Fame.Applies` and `w = Fame.WaitingTier(save)` ≥ 0 and `BandFame ≥ Required(save, w)` → `tiers[w].Unlocked = true`, Fame = `Reached`, `ReachedTier = w`. Progress event is computed as today (EncoreUnlocked/None).

- [ ] **Step 1: Write failing tests** (helper builds a Medium save, 3 tiers × 5 songs + encore, tier 0 unlocked):
  - `PassKeepsBestExactStars`: pass at 3.2 then 2.9 → `BestExactStars == 3.2f`
  - `EncoreFirstPass_ShortOnFame_Walls`: all tier-0 songs + encore passed at 2.0 → outcome `(TierCompleted, Wall)`, `Tiers[1].Unlocked == false`
  - `EncoreFirstPass_EnoughFame_Opens`: all at 4.0 → `(TierCompleted, None)`, tier 1 unlocked
  - `Replay_ThatCrossesTheBar_Reaches`: walled save, replay a song at 5.0 enough times/songs to pass 206 → last outcome `Fame == Reached`, `ReachedTier == 1`, tier 1 unlocked
  - `EncoreReplay_CanBreakThrough`: walled save, replay the encore at 5.0 so fame crosses → `Reached`
  - `Easy_NeverWalls`: same as the wall test on `Difficulty.Easy` → `(TierCompleted, None)`, tier 1 unlocked
  - `OldSave_UnlockedTiersStayUnlocked`: save with tiers 0–1 unlocked, songs `BestStars=1`, `BestExactStars=0` → a new pass in tier 1 leaves `Tiers[1].Unlocked` true, and `BandFame` uses the whole-star fallback
  - `Fail_ReturnsNoEvents`
- [ ] **Step 2: Run** the filter `CareerProgress` → FAIL.
- [ ] **Step 3: Implement** the rules above.
- [ ] **Step 4: Run** all unit tests → `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): fame wall and break-through when recording results`.

### Task 3: Return plan for fame

**Files:**
- Modify: `YARG.Career/YARG.Career/Progression/CareerFlow.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/CareerFlowTests.cs`

**Interfaces:**
- Consumes: Task 2 `AttemptOutcome`, `FameEvent`.
- Produces: `ReturnPlan` gains `public bool ManagerWall; public bool ManagerCallback; public bool FameStamp; public int ReachedTier = -1;` (copied from the outcome)
  and new `ReturnStep.CallbackThenMap`. New overload
  `public static ReturnPlan PlanReturn(AttemptRecord? reaction, AttemptOutcome outcome, int gigTierIndex, bool fameApplies)`;
  the old `PlanReturn(reaction, ProgressEvent, gigTier)` stays and calls the new one with `(new AttemptOutcome(ev, FameEvent.None), fameApplies: false)`.

Rules: progress mapping as today. `Wall` → `ManagerWall = true` (step stays `TierOutroThenMap`). `Reached` →
`ManagerCallback = true`, and if the step would be `StayOnTier` it becomes `CallbackThenMap`.
`FameStamp = fameApplies && reaction?.Passed == true && !ManagerCallback`. No reaction → `StayOnTier`, all false.
(Order of telling, decided here: reaction → callback → step. The spec put the encore intro before the callback;
telling the callback first is simpler because the encore intro can launch the encore — accepted deviation.)

- [ ] **Step 1: Write failing tests**: `Wall_TellsOutroThenManagerThenMap`, `Reached_OnStay_GoesToMapViaCallback`,
  `Reached_WithEncoreUnlocked_KeepsEncoreIntro` (step `EncoreIntro`, `ManagerCallback` true),
  `Stamp_OnlyForPassesWhenFameApplies`, `NoReaction_NeverActs`.
- [ ] **Step 2: Run** filter `CareerFlow` → FAIL. **Step 3: Implement.** **Step 4: Run** all → `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): return plan for fame events`.

### Task 4: Song reroll

**Files:**
- Modify: `YARG.Career/YARG.Career/Setlist/SetlistBuilder.cs`
- Modify: `YARG.Career/YARG.Career/CareerService.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Setlist/SetlistBuilderTests.cs`

**Interfaces:**
- Produces:
  - `public static bool SetlistBuilder.CanReroll(CareerSave save, int tierIndex, TierSong slot)` — false if `slot.Rerolled`.
  - `public static bool SetlistBuilder.Reroll(CareerSave save, int tierIndex, TierSong slot, ISet<string> libraryHashes, IReadOnlyList<ScoredSong> eligible, Random rng)` — false (nothing changed) if `slot.Rerolled` or no candidate.
  - `public async Task<bool> CareerService.RerollAsync(CareerSave s, int tierIndex, TierSong slot, IProgress<float> progress, CancellationToken ct)` — gets eligible like `RefreshTierAsync`, calls `Reroll` with `new Random()`, saves on success.

Behaviour: extract the candidate pick from `ReplaceMissing` into a private helper both use (same bucket via
`Bucket(sorted, tierIndex, tierCount)`, not already used anywhere in the save, in the library). Before changing
anything: if `CareerProgress.IsEncoreUnlocked(tier)` set `tier.EncoreKeptOpen = true`; if `IsTierComplete(tier)` set
`tier.CompletedKept = true`. Then overwrite the slot like `ReplaceMissing` does and also reset `Passed=false`,
`BestExactStars=0`, set `Rerolled=true`; re-sort `tier.Songs` by score (encore stays the encore).

- [ ] **Step 1: Write failing tests**: `Reroll_PicksUnusedSongFromSameBucket`, `Reroll_ResetsResultsAndMarksRerolled`
  (fame of that song → 0 via `Fame.BandFame` drop), `Reroll_SecondTimeRefused`, `Reroll_NoCandidate_ChangesNothing`,
  `Reroll_PassedSong_KeepsEncoreAndNextTierOpen`, `Reroll_PassedEncore_WaitingVenueCanStillOpen`
  (walled save; reroll tier 0's passed encore; `Fame.WaitingTier == 1` still; a later 5★ replay reaches it).
- [ ] **Step 2: Run** filter `SetlistBuilder` → FAIL. **Step 3: Implement.** **Step 4: Run** all → `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): one reroll per setlist spot`.

### Task 5: Story moments and reputation

**Files:**
- Modify: `YARG.Career/YARG.Career/Model/StoryMemory.cs` (`StoryBeatKind` gains `ManagerWall`, `ManagerCallback` — append at the end so saved ints keep their meaning)
- Modify: `YARG.Career/YARG.Career/Story/StoryPromptBuilder.cs`, `StorySchema.cs`, `StoryResponseParser.cs` (if it switches on kind), `TemplateStoryWriter.cs`
- Tests: `StoryPromptBuilderTests.cs`, `TemplateStoryWriterTests.cs`, `StorySchemaTests.cs`

**Interfaces:**
- Consumes: `Fame.Reputation`, `Fame.BandFame`, `Fame.Required`, `Fame.WaitingTier`.
- Produces: the two kinds are told with `StoryRequest.TierIndex` = the **waiting/reached** venue's index.

Content:
- Every prompt: when `Fame.Reputation(save)` is non-null add the line `Reputation: <word>` after the story summary.
- `ManagerWall` instruction: `"Task: Your manager tells the band the next venue (" + venue name + ") won't book them yet; they need about N more fame. Go back and tighten up the sets. Up to 600 characters, in the manager's voice. \"band\" and \"summary\" must be null."` (N = `Required − BandFame`).
- `ManagerCallback` instruction: the venue called back; they're booked; up to 600 characters, manager's voice, same nulls.
- Manager name: the first cast member whose `Role` contains "manager" (case-insensitive), else "your manager"; put it in the instruction.
- Schema: same shape as `TierIntro` for both kinds.
- Template fallback text (exact):
  - Wall: `"{manager} hangs up and shakes their head. \"{venue} says you're not ready. Go back and tighten up those sets.\""`
  - Callback: `"{manager} bursts in waving the phone. \"{venue} called back. You're booked!\""`

- [ ] **Step 1: Write failing tests**: prompt contains `Reputation: solid` for a Medium save with passes and no reputation line on Easy;
  ManagerWall prompt names the venue and the fame gap; manager name falls back to "your manager" with an empty cast;
  template texts exactly as above; schema for both kinds equals the TierIntro schema.
- [ ] **Step 2: Run** filter `Story` → FAIL. **Step 3: Implement.** **Step 4: Run** all → `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): manager wall and call-back story moments, reputation in prompts`.

### Task 6: Carry exact stars and the fame "before" values out of gameplay

**Files:**
- Modify: `Assets/Script/Career/CareerGigLauncher.cs` (`BuildAttempt(bool passed, int stars, float exactStars, float accuracy, int maxCombo, float percentReached)`; `RecordFail` passes 0; `RecordAttempt` stores the outcome)
- Modify: `Assets/Script/Menu/ScoreScreen/ScoreScreenMenu.cs:193` (pass `s.Stars` as `exactStars`; keep the `// CAREER:` comment style)
- Modify: `Assets/Script/Career/CareerSession.cs` (`LastEvent` becomes `public static AttemptOutcome LastOutcome`; add `public static int FameBefore; public static float BestBefore;` cleared in `ClearReturn`)
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs:126` (call the new `PlanReturn(reaction, LastOutcome, tier, Fame.Applies(save))`; pass `FameBefore`/`BestBefore` on to the Tier menu via `SetContext`)
- Modify: `Assets/Script/Career/Menus/TierMenu.cs` `SetContext(CareerSave, int, ReturnPlan, AttemptRecord, int fameBefore = 0, float bestBefore = 0)`

In `CareerGigLauncher.RecordAttempt`, before `Service.Record`: `FameBefore = Fame.BandFame(save)`, `BestBefore = Fame.BestStars(CareerSession.Song)`.

- [ ] **Step 1: Make the edits.** **Step 2: Unity compile pass** → 0 `error CS`. **Step 3: Unit tests** → `Failed: 0`.
- [ ] **Step 4: Commit** `feat(career): exact stars and fame-before reach the career menus`.

### Task 7: Setlist: row fame, stamp, manager moments, reroll

**Files:**
- Modify: `Assets/Script/Career/Menus/TierMenu.cs`
- Modify: `Assets/Script/Career/Menus/GarageDays/GarageDays.cs` (only if a shared helper is needed, e.g. a `HandNote`)
- Modify: `Assets/StreamingAssets/lang/en-US.json` (add `"Reroll": "Reroll"` under `Menu.Common`)

Behaviour (Medium+ unless noted):
- Each passed row adds `"{best:0.00}★ · {fame} fame"` in TypeFont beside the stars; `Fame.RoomToGrow` rows with the
  lowest one or two fames add a hand-written red `"← room to grow"`. Details text gains `"Fame: N"`.
- `OpenFlow`: after the reaction, if `plan.ManagerCallback` tell `StoryBeatKind.ManagerCallback` for
  `plan.ReachedTier`.
  `CallbackThenMap`: callback, then `CareerMenus.TierMap.FocusCurrentTier(); TurnBack(Manager.PopMenu);`.
  `TierOutroThenMap` with `ManagerWall`: outro, then `ManagerWall` for tier `_tier + 1`, then to the map.
- If `plan.FameStamp`: a Garage Days stamp over the setlist: big PermanentMarker red `"+{after−before} FAME"`,
  `"{exact:0.00}★ (best was {bestBefore:0.00}★)"`, `"Fame {after} / {req} · {req−after} to go"` (only the total when
  nothing is waiting), plus `NEW BEST` stamp when `exact > bestBefore`. Lower result: `"+0 FAME"` and `"best {best:0.00}★"`.
  It stays until the next menu press or 4 s (unscaled), whichever is first. `req` = `Required(save, Fame.NextGoalTier(save))`; when that is -1 show the total only.
- Reroll (all difficulties): `MenuAction.Yellow` entry `"Menu.Common.Reroll"` on the selected song row (not the
  `???` locked-encore row). Refused if `Rerolled`: message "Already rerolled" / "Each song spot gets one reroll.".
  Otherwise `CareerDialogs.ChoiceAsync("Reroll this song?", text, ct, "Reroll", "Keep it")` where text is
  `"{title} will be swapped for another song of the same difficulty."` plus, Medium+ and fame > 0,
  `" Its {fame} fame goes with it."`. On Reroll: `Busy`, status "Finding a new song…", `Service.RerollAsync`,
  then `Render(SelectedRow)`; no candidate → message "No other song fits this spot.". IO failures handled like `RefreshSongs`.
  Rerolled rows show a small hand-written "rerolled" mark (Brown) in the row.

- [ ] **Step 1: Implement.** **Step 2: Unity compile pass** → 0 `error CS`. **Step 3: Commit** `feat(career): fame and reroll on the setlist`.

### Task 8: Tour map: meter, closed road, manager note

**Files:**
- Modify: `Assets/Script/Career/Menus/TierMapMenu.cs`

Behaviour (Medium+ only; Easy unchanged):
- Status line: `"{band}  ·  {fame} fame"` instead of stars.
- A FAME meter panel (PermanentMarker label, Input-colour track, Red fill, Ink mark at the requirement) near the
  bottom of the map: fill = fame / `Required(save, Fame.NextGoalTier(save))` (-1 → full bar, no mark,
  text `"{fame} fame"`). Text `"{fame} / {req} · need {req−fame} more for {venue}"`.
- When `Fame.WaitingTier(save) = w ≥ 0`: draw the road segment from venue w−1 to w as red dashed (reuse `dash_stroke`
  like the encore line) and a hand-drawn red ✕ on pin w; selecting pin w shows `"Locked: need {n} more fame"` in
  details, and `Locked()` says `"{manager} says {venue} isn't ready for you yet. Need {n} more fame."`.
- Taped note beside the meter: the text of the latest `Story.Beats` entry with `Kind == ManagerWall` and
  `TierIndex == w`, shown only while w is waiting, with "— Your manager" signature.

- [ ] **Step 1: Implement.** **Step 2: Unity compile pass** → 0 `error CS`. **Step 3: Commit** `feat(career): fame meter and closed road on the tour map`.

### Task 9: Build, push, owner playtest

- [ ] Back up `D:\YARG-Career\Build\Play Career.bat`; build:
  `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -buildWindows64Player "D:/YARG-Career/Build/YARG.exe" -logFile <scratch>/build.log`
  → 0 `error CS`, `Build Finished, Result: Success.`; the bat still exists.
- [ ] `dotnet test YARG.Career/YARG.Career.UnitTests` → `Failed: 0`. `git push backup career`.
- [ ] Owner playtest checklist: a Medium career scraping by hits the wall after encore 1 (outro → manager → map with
  red road and ✕); replays show the stamp; crossing the bar gives the call-back and opens the road; setlist fame
  columns; reroll of a passed song (fame lost, nothing re-locks); Easy career has none of the fame UI but can reroll.
