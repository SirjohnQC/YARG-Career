# Career Manager Notes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Career menus never wait on the story. Beats are written in the background, one at a time, and arrive as a corner note or, for venue switches, as the zine pop-up once their text is ready.

**Architecture:**
- **Pure core** (YARG.Career, unit-tested):
  - `CareerService` gets a three-way split: copy, write, apply plus save.
  - A `StoryQueue` runs beats in order, one at a time, with a pause flag and dedupe. It is driven by `Pump()` on the main thread.
  - `StoryNotes` holds the display rules.
  - `CareerFlow.BeatsAfterGig` and `CareerFlow.FollowUpBeat` decide which beats to queue.
- **Unity side:**
  - A static `CareerStory` owns the queue and pumps it every frame from a hidden `DontDestroyOnLoad` object.
  - A `CareerNotifier`, built with the career menus, shows the ready beats.
  - The menus only enqueue and move on.

**Tech Stack:** Unity 6000.3.5f2, C#, UniTask, YARG `DialogManager`, NUnit (`YARG.Career.UnitTests`, net8.0).

**Spec:** `docs/superpowers/specs/2026-12-16-career-manager-notes-design.md`

## Global Constraints

- No change to YARG.Core (submodule).
- Full pop-ups are used only for `CareerIntro`, `TierOutro` (including "Career complete"), `ManagerCallback` and `TierIntro`. Corner notes are used for `SongReaction`, `EncoreIntro` and `ManagerWall`.
- A pop-up appears only once its text is ready. The "The band is talking…" placeholder is never shown again.
- Notes show only in career menus, never during a song or on YARG's score screen.
- No new request starts during a gig. A request already running may finish.
- One request at a time, in queue order. The writer reads a deep copy of the save. Apply and save happen on the main thread, on the live save.
- The corner card shows for about 6 s and then fades. **Orange** (`MenuAction.Orange`) opens the full note.
- Corner notes never overlap; they show one at a time.
- Story text, prompts, length rules and manager moods are unchanged.
- Never push to origin. No release or version bump without asking the owner.

## Review Focus

1. **Two songs passed in a row while Ollama is slow:** two `SongReaction` beats for the same venue must both be told. Dedupe applies only to non-reaction kinds, or uses the attempt as part of the key. Task 2 test `Dedupe_SongReactionsForDifferentAttemptsBothRun`.
2. **Slot deleted (or replaced by a new career) while its beat is being written:** nothing is written back and no note shows. Task 1 test `ApplyStory_SlotReplaced_WritesNothing` and Task 2 test `DeletedSlot_BeatDropped`.
3. **A gig recorded while a beat is being written:** the attempt saved by `Record` survives the beat's apply. This is the reason the beat is applied to the live save and never overwritten by the copy. Task 2 test `ApplyKeepsChangesMadeDuringWrite`.
4. **A `TierIntro` ready while the player is on the map or another venue:** it waits and pops up only over that venue's setlist. Task 3 test `CanShowNow_TierIntroOnlyOnItsVenue`.
5. **Writer throws (not the fallback path, e.g. a bug):** the queue moves on to the next beat and never stalls. Task 2 test `WriterThrows_QueueMovesOn`.

---

### Task 1: Split `CareerService.TellAsync` into copy, write, apply

**Files:**
- Modify: `YARG.Career/YARG.Career/CareerService.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/CareerServiceTests.cs`

**Interfaces:**
- Produces:
  - `public StoryRequest PrepareStory(CareerSave live, StoryBeatKind kind, int tierIndex, AttemptRecord attempt)`.
    - `Save` is a deep copy of `live`, made by a JSON round trip with `JsonFile.Settings`.
    - `LastAttempt` is `attempt` (a reaction reads it, so a copy isn't needed).
  - `public Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct)`. This passes straight through to `_writer`.
  - `public bool ApplyStory(CareerSave live, StoryRequest r, StoryBeatResult result)`. It calls `StoryMemoryApplier.Apply(live, r, result)` and then `_store.Save(live)`, and returns true.
    - It returns false and changes nothing if the slot no longer holds this career: `_store.Load(live.Slot)` is null, or its `CreatedAt` differs from `live.CreatedAt`.
    - IO exceptions from `Save` propagate to the caller.
  - `TellAsync` stays. Rewrite it as Prepare, then Write, then Apply, so the existing test still holds.

- [ ] **Step 1: Write the failing tests**
  - `PrepareStory_CopiesTheSave`:
    - `r.Save` is not the same reference as `live`.
    - Adding a beat to `r.Save.Story.Beats` leaves `live.Story.Beats.Count` at 0.
    - `r.Save.BandName == live.BandName`.
  - `ApplyStory_AppliesToLiveAndSaves`: after it, `live.Story.Beats.Count == 1`, and `store.Load(1).Story.Beats[0].Text == "hello"`.
  - `ApplyStory_SlotDeleted_WritesNothing`: after `store.Delete(1)` it returns false, `live.Story.Beats` is empty, and `store.GetSlotState(1) == SlotState.Empty`.
  - `ApplyStory_SlotReplaced_WritesNothing`:
    - Save a second career into slot 1 with a different `CreatedAt`. It returns false.
    - The file's career is still the second one: compare `BandName`.
- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter CareerServiceTests`. Expected: the new tests fail to compile or FAIL.
- [ ] **Step 3: Implement the three methods and rewrite `TellAsync` on top of them.**
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): split story telling into copy, write and apply`

---

### Task 2: `StoryQueue`, ordered background beats

**Files:**
- Create: `YARG.Career/YARG.Career/Story/StoryQueue.cs` (its `.meta` comes from the Unity build in Task 6)
- Test: `YARG.Career/YARG.Career.UnitTests/Story/StoryQueueTests.cs`

**Interfaces:**
- Consumes: Task 1's `PrepareStory`, `WriteAsync` and `ApplyStory`.
- Produces:

```csharp
public sealed class ToldBeat
{
    public CareerSave Save;      // the live save it was applied to
    public StoryBeatKind Kind;
    public int TierIndex;
    public AttemptRecord Attempt; // SongReaction only
    public string Text;           // never null or blank: "The band has nothing to say right now." when empty
}

public sealed class StoryQueue
{
    public StoryQueue(CareerService service);
    public bool Paused { get; set; }
    /// False when a beat with the same key is queued or being written.
    public bool Enqueue(CareerSave save, StoryBeatKind kind, int tierIndex, AttemptRecord attempt = null);
    /// Main thread only. Applies a finished write, then starts the next beat if not Paused.
    public void Pump();
    /// Raised inside Pump after a beat is applied and saved.
    public event Action<ToldBeat> Applied;
    /// Removes and returns the oldest ready beat for this save that `canShow` accepts.
    public bool TryTake(CareerSave save, Func<ToldBeat, bool> canShow, out ToldBeat beat);
    /// Drops ready beats of other saves. They stay in their save's story history.
    public void DropReadyExcept(CareerSave save);
}
```

- **Saves are matched by identity, never by reference** (the score screen's save and the menu's save may be different objects): `Slot` plus `CreatedAt`. This applies to `TryTake`, `DropReadyExcept` and the key.
- **The key:**
  - The save's identity.
  - Plus `Kind` and `TierIndex`.
  - Plus, for `SongReaction` only, the `AttemptRecord` reference.
- **The write:** `PrepareStory` runs inside `Pump` (main thread). `WriteAsync` is started there and its `Task` is stored. The next `Pump` after `Task.IsCompleted` applies it.
- **A faulted or cancelled write:** the library has no logger, so expose `public event Action<Exception> Failed` (the Unity side logs it). The beat is dropped and the queue moves on.
- **An `IOException` or `UnauthorizedAccessException` from `ApplyStory`:** raise `Failed`, then still deliver the beat with its text, because it is already applied in memory.
- **`ApplyStory` returns false:** drop the beat silently.

- [ ] **Step 1: Write the failing tests.** Use a `ManualWriter : IStoryWriter` whose `WriteAsync` returns a `TaskCompletionSource<StoryBeatResult>` task and records each request. Use a real `CareerStore` in a temp dir, as `CareerServiceTests` does.
  - `RunsOneAtATimeInOrder`:
    - Enqueue `TierOutro`(0), then `ManagerWall`(1), then `Pump()`. The writer has 1 request, of kind `TierOutro`.
    - Complete it, then `Pump()`. The writer has 2 requests, and the second is `ManagerWall`.
  - `WritesFromCopy`: the request's `Save` is not `live`, and `live.Story.Beats` is empty until completion plus `Pump()`.
  - `ApplyKeepsChangesMadeDuringWrite`:
    - While the write is pending, add an `AttemptRecord` to `live.Story.History`. Complete, then `Pump()`.
    - `store.Load(1).Story.History.Count == 1` and `Beats.Count == 1`.
  - `Paused_NoNewStart_RunningFinishes`:
    - Start A, set `Paused = true`, enqueue B, complete A, `Pump()`. A is ready through `TryTake` and B is not requested.
    - Set `Paused = false`, `Pump()`. B is requested.
  - `Dedupe_SameKindAndVenueSkipped`:
    - The second `Enqueue(save, TierIntro, 1)` returns false, while queued and while running.
    - After it is applied, it returns true again.
  - `Dedupe_SongReactionsForDifferentAttemptsBothRun`: two attempts for tier 0 both return true and both get written.
  - `DeletedSlot_BeatDropped`: `store.Delete(1)` mid-write, complete, `Pump()`. `TryTake` returns false, and the slot stays `Empty`.
  - `WriterThrows_QueueMovesOn`: A's task faults. After `Pump()`, B is requested, and `Failed` was raised once.
  - `EmptyText_GetsPlaceholder`: the result text `"  "` yields `ToldBeat.Text == "The band has nothing to say right now."`.
  - `TryTake_OnlyForGivenSaveAndFilter`:
    - Ready beats exist for saves S1 and S2. `TryTake(S2, _ => true)` returns S2's beat.
    - `TryTake(S1, _ => false)` returns false and keeps S1's beat.
  - `DropReadyExcept_RemovesOthers`.
  - `Applied_RaisedAfterSave`: inside the handler, `store.Load(1).Story.Beats.Count == 1`.
- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter StoryQueue`. Expected: compile failure.
- [ ] **Step 3: Implement `StoryQueue`.**
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): story queue writes beats in order in the background`

---

### Task 3: What to queue and when to show it (pure rules)

**Files:**
- Modify: `YARG.Career/YARG.Career/Progression/CareerFlow.cs`
- Create: `YARG.Career/YARG.Career/Story/StoryNotes.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/CareerFlowTests.cs` (append; create it if it is missing) and `YARG.Career/YARG.Career.UnitTests/Story/StoryNotesTests.cs`

**Interfaces:**
- Produces:
  - `public static List<(StoryBeatKind Kind, int TierIndex)> CareerFlow.BeatsAfterGig(ReturnPlan plan, int tierCount)`. The order is:
    1. `SongReaction`(plan.TierIndex), if `ShowReaction`.
    2. `ManagerCallback`(ReachedTier), if `ManagerCallback && ReachedTier >= 0`.
    3. `TierOutro`(TierIndex), for `TierOutroThenMap` and `FinalOutroThenSlots`.
    4. `ManagerWall`(TierIndex+1), if `ManagerWall && TierIndex + 1 < tierCount`.
    - `EncoreIntro` is never included.
  - `public static int CareerFlow.FollowUpIntro(CareerSave save, StoryBeatKind applied, int tierIndex)`. It returns the venue whose `TierIntro` should be queued now, or -1:
    - After `TierOutro`(t): t+1, if t+1 exists, `save.Tiers[t+1].Unlocked` and `NeedsTierIntro(save, t+1)`.
    - After `ManagerCallback`(t): t, if `NeedsTierIntro(save, t)`.
    - Otherwise -1.
  - `public enum NoteStyle { Popup, Corner }`.
  - `public static NoteStyle StoryNotes.StyleOf(StoryBeatKind kind)`. `SongReaction`, `EncoreIntro` and `ManagerWall` are Corner; all others are Popup.
  - `public static bool StoryNotes.CanShowNow(StoryBeatKind kind, int tierIndex, int openVenue)`. `openVenue` is the tier shown by the open Tier menu, or -1. A `TierIntro` shows only when `tierIndex == openVenue`; all other kinds always show. The "in career menus, no dialog, no page turn" gate is the notifier's job, not this one's.
  - `public static string StoryNotes.FirstLine(string text, int maxChars = 90)`. It takes the first line, cut at the last space before `maxChars`, with `…` appended when cut.
  - `public static string StoryNotes.Title(CareerSave save, StoryBeatKind kind, int tierIndex)`:
    - `CareerIntro` → `save.BandName`.
    - `TierOutro` on the last venue with every venue complete → `"Career complete"`.
    - `TierOutro` and `TierIntro` otherwise → the venue's `Name`.
    - `ManagerCallback`, `ManagerWall`, `SongReaction` and `EncoreIntro` → `Capitalize(ManagerName(save))`.
- [ ] **Step 1: Write the failing tests:**
  - `BeatsAfterGig_TierCompletedWithWall`: the plan (ShowReaction, TierIndex 0, TierOutroThenMap, ManagerWall) with 4 tiers gives `[SongReaction 0, TierOutro 0, ManagerWall 1]`.
  - `BeatsAfterGig_Callback`: gives `[SongReaction 0, ManagerCallback 1]`.
  - `BeatsAfterGig_EncoreUnlocked`: gives `[SongReaction 0]`.
  - `BeatsAfterGig_LastVenueWallDropped`: TierIndex 3 of 4 with ManagerWall gives no `ManagerWall`.
  - `FollowUpIntro_AfterOutro_UnlockedNext`: returns 1. A locked next venue returns -1. An already-told intro returns -1.
  - `FollowUpIntro_AfterCallback`: returns t.
  - `StyleOf`: covers all seven kinds.
  - `CanShowNow_TierIntroOnlyOnItsVenue`: (TierIntro, 2, -1) is false, (TierIntro, 2, 1) is false, (TierIntro, 2, 2) is true, and (TierOutro, 0, -1) is true.
  - `FirstLine`:
    - `"Short."` is unchanged.
    - `"a\nb"` gives `"a"`.
    - A 120-character sentence is cut at a space with `…`, and its length is ≤ 91.
    - null gives `""`.
  - `Title`: one case per rule above.
- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter "CareerFlow|StoryNotes"`. Expected: compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): rules for which story beats to queue and how to show them`

---

### Task 4: `CareerStory` runtime and the gig pause

**Files:**
- Create: `Assets/Script/Career/CareerStory.cs`
- Modify: `Assets/Script/Career/CareerGigLauncher.cs` (`Play`, `OnSceneLoaded`, `RecordAttempt`, `Finish`)
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs` (`OpenReturnIfPending`)

**Interfaces:**
- Consumes: Tasks 2 and 3.
- Produces (`namespace YARG.Career`):
  - `public static StoryQueue CareerStory.Queue { get; }`. It is created on first use after `CareerRuntime.EnsureInitialized()`. It subscribes to `Applied`, which enqueues `FollowUpIntro` when that is ≥ 0, and to `Failed`, which logs through `YargLogger.LogException`.
  - `public static CareerSave CareerStory.OpenCareer { get; set; }`: the career the player last opened. Setting a different save calls `Queue.DropReadyExcept(value)`.
  - `public static void CareerStory.Tell(CareerSave save, StoryBeatKind kind, int tierIndex, AttemptRecord attempt = null)`. It enqueues and never throws (it logs).
  - `public static bool CareerStory.GigRunning { set; }`. This maps to `Queue.Paused`.
  - The pump: a hidden `GameObject` marked `DontDestroyOnLoad`, with a private `MonoBehaviour` whose `Update` calls `Queue.Pump()`. It is created with the queue.
- The gig pause:
  - `Play` sets `GigRunning = true`.
  - `OnSceneLoaded` sets it to true for the gameplay scene while `CareerSession.Active` (this covers Retry).
  - `RecordAttempt` sets it to false (the song has ended).
  - `Finish` sets it to false.
- Early queueing: in `RecordAttempt`, for a **passed** attempt only:
  - After `Record`, build the plan with `CareerFlow.PlanReturn(attempt, LastOutcome, TierIndex, Fame.Applies(save))`.
  - Call `CareerStory.Tell` for each entry of `BeatsAfterGig(plan, save.Tiers.Count)`, passing `attempt` for the `SongReaction`.
- Fails: in `OpenReturnIfPending`, when `reaction != null && !reaction.Passed`, call `CareerStory.Tell(save, SongReaction, reaction.TierIndex, reaction)`. A superseded fail was already cleared to null by `OnSceneLoaded`, so it is not narrated (today's rule).

- [ ] **Step 1: Implement `CareerStory` and the hooks above.**
- [ ] **Step 2: Compile.** Run `D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe -batchmode -quit -projectPath "D:/YARG-Career/YARG" -logFile <scratch>/compile.log`, then `grep -c "error CS" <scratch>/compile.log`. Expected: `0`.
- [ ] **Step 3: Commit** `feat(career): career story runtime queues beats and pauses during gigs`

---

### Task 5: `CareerNotifier`, corner card and pop-up

**Files:**
- Create: `Assets/Script/Career/Menus/GarageDays/CareerNotifier.cs`
- Modify: `Assets/Script/Career/Menus/StoryPanel.cs`: replace `TellAsync` with `ShowAsync`, and delete `WaitingText`.
- Modify: `Assets/Script/Career/Menus/GarageDays/DialogSkin.cs`: delete `StartWaiting` and `StopWaiting` if nothing else uses them (grep first).
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs` (`Build`): create the notifier after `CareerPageTurn.Create`, in its own try/catch, the same way.
- Modify: `Assets/Script/Career/Menus/TierMenu.cs`: add `public int TierIndex => _tier;`.

**Interfaces:**
- Consumes: `CareerStory.Queue` and `CareerStory.OpenCareer` (Task 4), and `StoryNotes` (Task 3).
- Produces:
  - `public static UniTask<int> StoryPanel.ShowAsync(CareerSave save, StoryBeatKind kind, int tierIndex, AttemptRecord attempt, string title, string text, CancellationToken ct, params string[] buttons)`. It is today's `TellAsync` minus the writer call and the waiting state:
    - `WaitForNoDialog`, then `ShowMessage(title, text)`, then the same `DialogSkin.Apply` face and caption, then `AddChoices`, then `WaitForChoice`.
  - `public static CareerNotifier CareerNotifier.Instance`.
  - `public static CareerNotifier CareerNotifier.Create(Transform menuManager)`. It makes a screen-space overlay canvas at `sortingOrder = 499` (just under `CareerPageTurn`'s 500), with a `CanvasScaler` set up like `CareerMenus.CreateMenu`.
  - `public void ReadLatest()`: opens the visible corner note in `StoryPanel.ShowAsync` and hides the card. It does nothing when no card is visible.
- **`Update` gate.** Do nothing unless all of these hold:
  - Some career menu in `CareerMenus` is `activeInHierarchy`.
  - `!DialogManager.Instance.IsDialogShowing`.
  - No pop-up is open.
  - The page turn is not mid-turn. Add `public bool Turning` to `CareerPageTurn` if it has no such flag.
- **Taking a beat.** Use `Queue.TryTake(CareerStory.OpenCareer, b => StoryNotes.CanShowNow(b.Kind, b.TierIndex, openVenue), out beat)`. `openVenue` is `CareerMenus.Tier.TierIndex` when the Tier menu is `activeInHierarchy`, else -1.
  - For a corner beat, take it only while no card is showing.
- **Popup:**
  - `StoryPanel.ShowAsync(beat.Save, beat.Kind, beat.TierIndex, beat.Attempt, StoryNotes.Title(...), beat.Text, ct)`.
  - Use a token cancelled in `OnDestroy`. Swallow `OperationCanceledException`.
- **Corner card:**
  - Size 560×150, anchored at the bottom right, 32 px from the edges and above the help bar (use 96 px from the bottom).
  - A `GarageDays.PaperSheet` with a slight tilt. The `GarageDays.ManagerPhoto(ManagerMoods.For(kind, attempt))` face is 120×120 on the left; leave it out if the photo is null.
  - The manager's name uses `GarageDays.TitleFont` in `DarkText`. `StoryNotes.FirstLine(text)` uses `GarageDays.HandFont` 26 in `Ink`. A small "Orange: read" line uses `TypeFont` 18 in `Brown`.
  - Motion: slide in from the right over 0.25 s, hold 6 s, fade over 0.5 s. Use unscaled DOTween, as `GarageControl` does.
  - Play `CareerSounds.Play(CareerSound.Tick)` on arrival.
- **When a pop-up arrives while a card is visible,** the card stays up. The pop-up dialog draws above it.

- [ ] **Step 1: Implement `StoryPanel.ShowAsync` and `CareerNotifier`, and wire `Create` into `CareerMenus.Build`.**
- [ ] **Step 2: Compile** with the Task 4 command. Expected: `0` errors. The callers of the removed `TellAsync` fail until Task 6, so do Task 5 and Task 6 together before compiling, and commit them separately.
- [ ] **Step 3: Commit** `feat(career): manager notes arrive as a corner card or pop-up when ready`

---

### Task 6: The menus stop waiting, and Orange reads

**Files:**
- Modify: `Assets/Script/Career/Menus/NewCareerMenu.cs:470-490`.
  - Replace the awaited `CareerIntro` with `CareerStory.Tell(save, CareerIntro, 0)`.
  - Then `TurnForward` at once. There is no `Busy` around it.
- Modify: `Assets/Script/Career/Menus/TierMenu.cs` `OpenFlow`:
  - **`plan == null`:** call `CareerStory.Tell(_save, TierIntro, _tier)` if `NeedsTierIntro` (dedupe covers an intro already on its way).
  - **Plan steps:** no beats are told here; Task 4 queued them.
    - **`EncoreIntro`:** call `CareerDialogs.ChoiceAsync("Encore", "The crowd wants one more.", ct, "Play encore", "Later")`. On 0 with an encore, `Play` the encore and queue nothing. On Later or -1, call `CareerStory.Tell(_save, EncoreIntro, plan.TierIndex)`.
    - **`TierOutroThenMap` and `CallbackThenMap`:** `FocusCurrentTier`, then `TurnBack(Manager.PopMenu)`.
    - **`FinalOutroThenSlots`:** the double pop, at once.
- Modify: `Assets/Script/Career/Menus/TierMapMenu.cs` `SetSave` (both overloads, if there are two): set `CareerStory.OpenCareer = save`.
- Modify: `Assets/Script/Career/Menus/CareerMenuBase.cs` `BuildScheme`: add `new NavigationScheme.Entry(MenuAction.Orange, "Menu.Common.ReadNote", () => CareerNotifier.Instance?.ReadLatest())`.
- Modify: `Assets/Script/Career/Menus/SongPickerMenu.cs` `BuildScheme`. It builds its own list, so add the same entry.
- Modify: `Assets/StreamingAssets/lang/en-US.json`: add `"ReadNote": "Read note"` next to `"Reroll"`.

- [ ] **Step 1: Make the edits.** Then run `grep -rn "StoryPanel.TellAsync\|WaitingText" Assets/Script`. Expected: no matches.
- [ ] **Step 2: Compile.** Expected: `0` errors.
- [ ] **Step 3: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 4: Commit** `feat(career): menus never wait for the story; Orange reads the manager's note`

---

### Task 7: Build and playtest

- [ ] **Step 1: Build the player.** Add `-buildWindows64Player "D:/YARG-Career/Build/YARG.exe"` to the compile command, then grep the log for `Build Finished, Result: Success`. Also check that `Assets/Script/Career/CareerStory.cs.meta` and the other new `.meta` files exist, and commit them.
- [ ] **Step 2: Playtest checklist for the owner.** Run it with Ollama on, then again with Ollama off.
  1. **New career:** the map opens at once, and the intro pops up over the map when ready.
  2. **Pass a song:** the setlist is usable at once, and a corner card with the manager's face arrives. Orange opens it in full.
  3. **Fail a song and quit:** a reaction card arrives. Fail, Retry, then pass: there is no card for the superseded fail.
  4. **Encore unlocked:** the "Play encore / Later" prompt is instant. Later brings the encore line as a card. Play encore brings no encore line.
  5. **Last song of a venue:** you are back on the map at once, and the outro pops up there. Opening the next venue shows its intro over the setlist (or it pops up when ready).
  6. **Last venue:** you are back on the slots page at once, and "Career complete" pops up there.
  7. **During a song:** no card or pop-up ever appears in gameplay or on the score screen.
  8. **Pass two songs quickly with Ollama slow:** both reaction cards arrive, one after the other, never overlapping.
- [ ] **Step 3:** Update the memory file with the commit ids and "playtest owed".
