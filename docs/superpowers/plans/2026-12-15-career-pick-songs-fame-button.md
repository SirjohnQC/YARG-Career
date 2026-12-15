# Career: Pick Your Own Songs + Fame Button Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** New Career can build a career from songs the player ticks in a Garage Days picker page, and the tour map gets a clickable Fame tag.

**Architecture:**
- Pure logic lives in the `YARG.Career` netstandard2.1 package and gets NUnit tests:
  - the pool filter
  - the picker list model
  - the scroll window
  - the counter text
  - the picks file
  - `CareerSave.SongPool`
  - pool-aware `CareerService`
- Unity code in `Assets/Script/Career` adds one new menu, `SongPickerMenu`. It also adds a SONGS row to `NewCareerMenu` and the Fame tag to `TierMapMenu`.
- `SetlistBuilder` and `TierLayout` do not change. The service hands them a filtered list.

**Tech Stack:** C# (Unity 6000.3.5f2, netstandard2.1 package), NUnit via `dotnet test`, TextMeshPro and uGUI built in code, YARG `NavigationScheme`.

**Spec:** `docs/superpowers/specs/2026-12-15-career-pick-songs-fame-button-design.md` (read it first).

## Working context (for a fresh session)

**Repo and branch**
- Repo: `D:\YARG-Career\YARG`, branch `career`.
- Bash cwd resets after each call, so prefix every command with `cd /d/YARG-Career/YARG &&`.

**Tests**
- Command: `cd /d/YARG-Career/YARG && dotnet test YARG.Career/YARG.Career.UnitTests 2>&1 | tail -3`.
- Baseline is 312 passing. One test by name: add `--filter "FullyQualifiedName~<TestClass>"`.

**Unity compile check**
- Command: `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -logFile C:/Users/Sirjohn/AppData/Local/Temp/claude/s/829777847993/scratchpad/compileN.log`, with a timeout of about 600000 ms.
- Then run `grep -c "error CS" <log>`. Expect 0. About 248 warnings already exist.
- To build the player, add `-buildWindows64Player "D:/YARG-Career/Build/YARG.exe"` and grep for `Build Finished, Result: Success`.

**File and code conventions**
- New `.cs` files under `YARG.Career/YARG.Career` get `.meta` files from Unity on the next compile. Commit them.
- Many files are CRLF. Keep each file's existing line endings.
- Mark edits in YARG files (outside `Assets/Script/Career` and `YARG.Career`) with `// CAREER:`.

**Git**
- Never push to `origin`. Push only to `backup`, and only when the owner asks.
- Commit trailer: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

**Building blocks you will reuse:**
- `ScoredSong { string Hash, Title, Artist, Year; double LengthSeconds, Score }` (`YARG.Career/YARG.Career/Setlist/ScoredSong.cs`).
- `TierLayout.TierCount(int n)` returns 0 below 15 and at most 8. Also `TierLayout.SongsPerTier = 5` and `TierLayout.MaxLengthSeconds = 600`.
- `JsonFile.WriteAtomic<T>(path, value)` and `JsonFile.TryRead<T>(path, out value)` (`Persistence/JsonFile.cs`).
- `CareerService` (`YARG.Career/YARG.Career/CareerService.cs`):
  - `CreateAsync(slot, profileId, bandName, instrument, difficulty, seed, progress, ct)`
  - `RefreshTierAsync` and `RerollAsync`. All three call `_lib.GetEligibleAsync(instrument, difficulty, progress, ct)`.
  - Tests use `FakeLibrary` in `YARG.Career.UnitTests/CareerServiceTests.cs`.
- `CareerRuntime.CareerDir` is the career saves folder. `CareerRuntime.Service` is the service.
- Menus:
  - `CareerMenuBase` provides `Busy`, `BackCancelsBusy`, `Lifetime`, `AddNavigatable`, `SelectRow(int)`, `SetStatus`, `SetProgress`, `ProgressSink()`, `UseStatusViews`, `TurnForward(Action)`, `TurnBack(Action)`, the virtual `BuildScheme()` and `Back()`, and the abstract `OnShown()`.
  - New menus are registered in `CareerMenus.Build` with `CreateMenu<T>(menuManager, MenuManager.Menu.X, "Title")`. The enum lives in `Assets/Script/Menu/MenuManager.cs` and is appended after `CareerFame`.
- Garage Days widgets (`Assets/Script/Career/Menus/GarageDays/`):
  - `GarageControl.SetlistRow(parent, name, out label, out starsSlot)`, `ArrowSelector(parent, name, out text)` and `GarageControl.Step`.
  - On a `GarageControl`: `OnConfirm`, `OnLeft`, `OnRight`, `Stamp()`.
  - `GarageDays` helpers: `At`, `PaperSheet`, `SectionLabel`, `Hand`, `TitleBanner`, `Stamp(parent, label, tilt)`, `InkProgress`, and the colors `Red`, `DarkText`, `Brown`, `Paper`.
  - `GarageBackdrop.Create(transform, chapterText)`.
- Preview and sounds: `SetlistPreview` has `Play(TierSong)` (uses only `SongHash`) and `Stop(bool fade)`. Menus that play previews set `AllowsMusicPlayer => false`, as `TierMenu` does. `CareerSounds.Play(CareerSound.Tick | Select)`.
- Text input: `CareerDialogs.TextAsync(title, ct)` returns `string` or null on cancel.

## Global Constraints

**Thresholds and limits**
- At least 15 picked songs (`TierLayout.MinTiers * SongsPerTier`). 40 songs fill all 8 venues. Songs over 600 s are never eligible.
- `CareerSave.SongPool == null` means the whole library. Old saves must load as `null`.
- A picked career never uses a song outside its pool. That covers create, reroll and refresh-missing.

**Exact text**
- The SONGS row choices are `WHOLE LIBRARY` and `PICK MY OWN`. When picking, the row shows `PICK MY OWN · {n} picked`.
- The counter reads:
  - `{n} picked · need 15` when n < 15
  - `{n} picked · {venues} venues` otherwise
  - with ` · extras used for rerolls` appended when n > 40.
  - *Ruling:* the spec says "at 40 or more", but 40 has no extras, so this uses > 40.
- The start message below 15 is title `Not enough songs`, body `Pick at least 15 songs. You have {n}.`

**Picker behavior**
- The list is sorted by artist, then title (case-insensitive), then hash. Search is a case-insensitive substring match on title or artist, trimmed. An empty search clears it.
- Controls: Up/Down one row, Left/Right one page, Green toggles, Yellow searches, Blue toggles picked-only, Red goes back and keeps the picks. Mouse click toggles a row, the wheel scrolls.
- The list window shows 12 rows.
- Difficulty dots run 1–5 by quintile of rank in the eligible list sorted by score: `1 + rank*5/count`.

**Picks file**
- `career_picks.json` in `CareerRuntime.CareerDir`. It stores every picked hash, including songs not eligible right now.

**Fame tag**
- Clicking the FAME tag or the fame meter opens the Fame page. Both show only when `Fame.Applies(save)`, and both ignore clicks while busy. Blue keeps working.

## Review Focus

1. **Picks that are missing from the library or not eligible for the chosen instrument/difficulty.** They are hidden and not counted, but kept in the picks file. *Test: Task 2 `PickedCount_IgnoresUneligibleButKeepsThem`.*
2. **A search with no matches, then Up/Down/Green.** Nothing crashes, nothing toggles, and the window is empty. *Test: Task 2 `Window_EmptyList`.*
3. **Unticking a song while picked-only is on.** The row leaves the view and the cursor clamps to a valid row. *Test: Task 2 `PickedOnly_UntickRemovesAndCursorClamps`.*
4. **A pool where too few songs are eligible.** Creation returns `NotEnoughSongs` and writes no save. *Test: Task 3 `Create_PoolTooSmall_NotEnoughSongsAndNoSave`.*
5. **A save from v0.1.1 (no `SongPool` field).** It loads with `null`, and reroll uses the whole library. *Test: Task 1 `OldSave_LoadsWithNullPool` and Task 3 `Reroll_NullPool_UsesWholeLibrary`.*

---

### Task 1: Song pool on the save, the pool filter, and the picks file

**Files:**
- Create: `YARG.Career/YARG.Career/Setlist/SongPool.cs`
- Create: `YARG.Career/YARG.Career/Persistence/PicksStore.cs`
- Modify: `YARG.Career/YARG.Career/Model/CareerSave.cs`. Add `public List<string> SongPool = null;` after `Seed`.
- Test: `YARG.Career/YARG.Career.UnitTests/Setlist/SongPoolTests.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Persistence/PicksStoreTests.cs`
- Test: add to `YARG.Career/YARG.Career.UnitTests/Model/CareerSaveTests.cs`

**Interfaces:**
- Produces:
  - `static IReadOnlyList<ScoredSong> SongPool.Filter(IReadOnlyList<ScoredSong> eligible, ICollection<string> pool)`
  - `static List<string> PicksStore.Load(string directory)`
  - `static void PicksStore.Save(string directory, IEnumerable<string> hashes)`
  - `const string PicksStore.FileName = "career_picks.json"`
  - `CareerSave.SongPool`

- [ ] **Step 1: Write the failing tests**
  - `SongPoolTests`:
    - `Filter_NullPool_ReturnsAll`: the same 3 songs come back in the same order.
    - `Filter_KeepsOnlyPoolHashes`: songs h0..h4 with pool {h1, h3, hX} returns [h1, h3].
    - `Filter_EmptyPool_ReturnsNone`.
  - `PicksStoreTests` (temp dir, as in `CareerServiceTests`):
    - `Load_MissingFile_Empty`.
    - `Load_CorruptFile_Empty`: write `"{not json"` and expect an empty list, no throw.
    - `SaveThenLoad_RoundTrips`: save {"b","a","a"} and load back {"b","a"}. Duplicates are dropped and the first-seen order is kept.
  - `CareerSaveTests`:
    - `OldSave_LoadsWithNullPool`: deserialize a JSON save without `SongPool` through `JsonFile.Settings` and expect `null`.
    - `SongPool_RoundTrips`: ["h1","h2"] survives serialize and deserialize.

- [ ] **Step 2: Run them and confirm they fail**
  - Run: `cd /d/YARG-Career/YARG && dotnet test YARG.Career/YARG.Career.UnitTests --filter "FullyQualifiedName~SongPool|FullyQualifiedName~PicksStore|FullyQualifiedName~CareerSaveTests" 2>&1 | tail -5`
  - Expected: a build error, because `SongPool` and `PicksStore` don't exist.

- [ ] **Step 3: Implement**
  - `SongPool.Filter`: a null pool returns `eligible` unchanged. Otherwise keep the songs whose `Hash` is in the pool.
  - `PicksStore`:
    - The file holds `class PicksFile { public List<string> Hashes = new(); }`.
    - `Load` uses `JsonFile.TryRead` and returns an empty list when it fails.
    - `Save` writes with `JsonFile.WriteAtomic`, distinct and in order.

- [ ] **Step 4: Run the full suite**
  - Expected: all pass (312 + 8).

- [ ] **Step 5: Commit**
  - Message: `feat(career): song pool on the save, pool filter, picks file`.
  - Include the `.meta` files once Unity makes them in Task 5's compile. If they're missing now, commit them then.

### Task 2: Picker model (list, search, picked-only, dots, counter) and scroll window

**Files:**
- Create: `YARG.Career/YARG.Career/Setlist/PickerList.cs`
- Create: `YARG.Career/YARG.Career/Setlist/ListWindow.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Setlist/PickerListTests.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Setlist/ListWindowTests.cs`

**Interfaces:**
- Produces `class PickerList`:
  - Constructor: `PickerList(IReadOnlyList<ScoredSong> eligible, IEnumerable<string> picked)`. `eligible` is the raw scan, and the constructor drops songs over `TierLayout.MaxLengthSeconds` and duplicate hashes.
  - `IReadOnlyList<ScoredSong> Visible`: sorted, then search-filtered, then picked-only-filtered. It is recomputed whenever the search or picked-only changes, or a song is toggled while picked-only is on.
  - `string Search { get; set; }`, `bool PickedOnly { get; set; }`
  - `bool IsPicked(string hash)`, `void Toggle(string hash)`
  - `int PickedEligibleCount`: picked hashes that are in the eligible list.
  - `IReadOnlyCollection<string> AllPicked`: every picked hash, including ones not eligible.
  - `int Dots(ScoredSong s)`: 1..5.
  - `string Counter()`
  - `static string Counter(int picked)`
  - `const int MinPicks = 15`
- Produces `class ListWindow`:
  - Constructor: `ListWindow(int pageSize)`.
  - Properties: `int Count`, `int Index` (-1 when Count is 0), `int Top`.
  - `void SetCount(int count)` clamps `Index` into the list and `Top` so the window stays full where it can.
  - `bool Move(int delta)` clamps, never wraps, and returns true if `Index` changed.
  - `bool Page(int direction)` moves `Index` by `pageSize`, clamped.
  - `void Scroll(int rows)` moves `Top`, and `Index` follows so it stays in the window.
  - Invariant: `Top <= Index < Top + pageSize` whenever `Count > 0`.

- [ ] **Step 1: Write the failing tests**
  - `PickerListTests`:
    - `Visible_SortedByArtistThenTitle`: inputs (Artist, Title) = ("b","x"), ("A","z"), ("a","y") give the order ("a","y"), ("A","z"), ("b","x").
    - `Visible_DropsLongSongs`: a 601 s song is not visible.
    - `Search_MatchesTitleOrArtistCaseInsensitive`: Search `"  ZEP "` matches Artist "Led Zeppelin". An empty search shows everything.
    - `Search_NoMatch_Empty`.
    - `PickedOnly_ShowsOnlyPicked`.
    - `PickedOnly_UntickRemovesAndCursorClamps`: 3 picked, PickedOnly on, window at index 2. Toggle the last song, `SetCount(Visible.Count)`, and expect `Index == 1`.
    - `PickedCount_IgnoresUneligibleButKeepsThem`: picked {h1, gone}, where only h1 is eligible. Expect `PickedEligibleCount == 1` and `AllPicked` to contain "gone".
    - `Toggle_AddsThenRemoves`.
    - `Dots_ByQuintile`: 10 songs with Score 0..9 give Score 0 → 1, Score 2 → 2, Score 9 → 5. One song gives 1.
    - `Counter_Texts`: `Counter(12) == "12 picked · need 15"`, `Counter(15) == "15 picked · 3 venues"`, `Counter(40) == "40 picked · 8 venues"`, `Counter(41) == "41 picked · 8 venues · extras used for rerolls"`.
  - `ListWindowTests` (pageSize 12):
    - `Window_EmptyList`: `SetCount(0)` gives `Index == -1`, and `Move(1)` returns false.
    - `Move_PastWindowScrollsTop`: Count 30, Move(+1) twelve times gives Index 12 and Top 1.
    - `Move_ClampsAtEnds`: Move(-1) at 0 returns false.
    - `Page_ClampsAtEnd`: Count 30, Page(+1) three times gives Index 29 and Top 18.
    - `SetCount_Smaller_ClampsIndexAndTop`: Index 25 then SetCount(5) gives Index 4 and Top 0.
    - `Scroll_IndexFollowsWindow`: Count 30, Scroll(+5) gives Top 5 and Index 5.

- [ ] **Step 2: Run and confirm they fail**
  - Run with filter `PickerList|ListWindow`.
  - Expected: a build error, because the types don't exist.

- [ ] **Step 3: Implement both classes to the interfaces above**
  - Sort with `StringComparer.OrdinalIgnoreCase` on Artist, then Title, then Ordinal on Hash.
  - Dots rank comes from the eligible list ordered by Score, then Hash.

- [ ] **Step 4: Run the full suite**
  - Expected: all pass.

- [ ] **Step 5: Commit**
  - Message: `feat(career): song picker model and scroll window`.

### Task 3: Pool-aware CareerService

**Files:**
- Modify: `YARG.Career/YARG.Career/CareerService.cs`
- Test: add to `YARG.Career/YARG.Career.UnitTests/CareerServiceTests.cs`

**Interfaces:**
- Consumes: `SongPool.Filter`, `CareerSave.SongPool` (Task 1).
- Produces:
  - `CreateAsync(..., int seed, IProgress<float> progress, CancellationToken ct, IReadOnlyCollection<string> songPool = null)`. The new last parameter is optional, so existing callers still compile. The save stores `songPool == null ? null : songPool.Distinct().ToList()`.
  - `Task<IReadOnlyList<ScoredSong>> ScoreLibraryAsync(Instrument instrument, Difficulty difficulty, IProgress<float> progress, CancellationToken ct)` passes straight through to the library, for the picker.
  - Private `EligibleAsync(Instrument, Difficulty, List<string> pool, progress, ct)` = `SongPool.Filter(await _lib.GetEligibleAsync(...), pool)`. Create, refresh and reroll all use it, with `s.SongPool`.

- [ ] **Step 1: Write the failing tests** (library of 40 songs h0..h39)
  - `Create_WithPool_UsesOnlyPoolSongs`: pool = h0..h19 (20 songs). Every tier song and encore hash is in the pool, and `save.SongPool` has 20 entries.
  - `Create_PoolTooSmall_NotEnoughSongsAndNoSave`: pool = h0..h13 gives `NotEnoughSongs`, and the slot state stays `Empty`.
  - `Reroll_WithPool_PicksOnlyFromPool`: pool = h0..h19. Reroll a slot and expect the new hash in the pool (or a false return, never outside the pool).
  - `Refresh_WithPool_ReplacesOnlyFromPool`: remove one used hash from `lib.Hashes`, call `RefreshTierAsync`, and any replacement must be in the pool.
  - `Reroll_NullPool_UsesWholeLibrary`: an old-style save (pool null) built from 40 songs. The reroll succeeds with a song outside the first 20.
  - Tip: set the seed so the outcome is deterministic, and assert set membership, not exact picks.

- [ ] **Step 2: Run and confirm they fail**
  - Run with filter `CareerServiceTests`.
  - Expected: compile error on the new `songPool` argument.

- [ ] **Step 3: Implement as in Interfaces**

- [ ] **Step 4: Run the full suite**
  - Expected: all pass.

- [ ] **Step 5: Commit**
  - Message: `feat(career): careers built from a picked song pool`.

### Task 4: SongPickerMenu (Unity)

**Files:**
- Create: `Assets/Script/Career/Menus/SongPickerMenu.cs`
- Modify: `Assets/Script/Menu/MenuManager.cs`. Append `CareerSongPicker, // CAREER: pick your own songs` after `CareerFame`.
- Modify: `Assets/Script/Career/Menus/CareerMenus.cs`. Add `public static SongPickerMenu SongPicker { get; private set; }` and `SongPicker = CreateMenu<SongPickerMenu>(menuManager, MenuManager.Menu.CareerSongPicker, "Songs");`.

**Interfaces:**
- Consumes: `PickerList`, `ListWindow`, `PickerList.Counter()` (Task 2), `PicksStore` (Task 1).
- Produces:
  - `void SongPickerMenu.SetContext(IReadOnlyList<ScoredSong> eligible, IEnumerable<string> picked, Action<PickerList> onClosed)`. Call it before pushing.
  - On Back, it saves `PicksStore.Save(CareerRuntime.CareerDir, list.AllPicked)` (logging and ignoring IO errors), calls `onClosed(list)`, then `TurnBack(Manager.PopMenu)`.

- [ ] **Step 1: Build the page in `BuildContent`, in the same style as `NewCareerMenu`**
  - Backdrop: `GarageBackdrop.Create(transform, "<color=#A13B30>01</color> / THE SETLIST")`.
  - One `PaperSheet` with a `TitleBanner` reading "PICK YOUR SONGS.".
  - A counter `Hand` text in Red, top right of the sheet.
  - A search line `Hand` in Brown: `search: "{text}"`, hidden when empty, plus ` · picked only` when that's on.
  - 12 rows from `GarageControl.SetlistRow`, each 52 px tall. Each row's label shows `[x] Title — Artist` or `[ ] Title — Artist`. Its stars slot holds `GarageDays.Stars(slot, dots, 5, 28)`; rebuild the stars when a row is rebound.
  - A hint line at the bottom: `Green: tick  ·  Yellow: search  ·  Blue: picked only  ·  Left/Right: page`.
  - `AllowsMusicPlayer => false`.

- [ ] **Step 2: Bind the window to the rows**
  - Create `_window = new ListWindow(12)`. The rebind method:
    - sets each row's label, or blank when `Top + i >= Count`
    - calls `SelectRow(Index - Top)` when `Index >= 0`
    - updates the counter and search line
    - previews the highlighted song with `_preview.Play(new TierSong { SongHash = song.Hash })`, or stops it when the list is empty.
  - Row `i`'s `OnConfirm` toggles `Visible[Top + i]` when that index exists. It then plays `CareerSound.Select`, calls `Stamp()` on the row, and runs `SetCount(Visible.Count)` and rebind, because picked-only may have removed the row.
  - Subscribe to `Group.SelectionChanged` so a mouse hover that changes the selected row sets `Index = Top + row`.
  - Add an `IScrollHandler` component on the rows' container. Its `OnScroll` calls `_window.Scroll(-Math.Sign(delta.y) * 3)` and rebinds.

- [ ] **Step 3: Override `BuildScheme()`**
  - Don't call base for Up/Down. Return these entries:
    - `NavigationScheme.Entry.NavigateSelect`
    - Up and Down: `_window.Move(∓1)`, then rebind. Play `CareerSound.Tick` when it moved and `!context.IsRepeat`.
    - Left and Right: `_window.Page(∓1)`, then rebind, with a tick when it moved.
    - Red: `Back`.
    - Yellow, `"Menu.Common.Search"`: `Busy` while `CareerDialogs.TextAsync("Search songs", Lifetime)` runs. A non-null result sets `Search`, then `SetCount` and rebind.
    - Blue, `"Menu.Common.Filter"`: toggles `PickedOnly`, then `SetCount` and rebind.
  - Every action is ignored while `Busy`.
  - If those localization keys don't exist, use any existing `Menu.Common.*` key that shows. Ledger the choice.

- [ ] **Step 4: Handle `OnShown` and `OnDisable`**
  - `OnShown`: `SetCount(Visible.Count)`, put `Index` at 0, and rebind.
  - `OnDisable`: `_preview.Stop(fade: false)`, then base.

- [ ] **Step 5: Compile in Unity**
  - Expected: `grep -c "error CS"` on the log gives 0.

- [ ] **Step 6: Commit**
  - Message: `feat(career): song picker page`.
  - Include the new `.meta` files, including Task 1–2's if they appeared.

### Task 5: SONGS row on New Career + creating from picks (Unity)

**Files:**
- Modify: `Assets/Script/Career/Menus/NewCareerMenu.cs`
- Modify: `YARG.Career/YARG.Career/Progression/CareerFlow.cs`. Add `public static string NotEnoughPicksMessage(int picked) => $"Pick at least {MinSongs} songs. You have {picked}.";`
- Test: add `NotEnoughPicksMessage_Text` to `YARG.Career/YARG.Career.UnitTests/Progression/CareerFlowTests.cs`. It expects `"Pick at least 15 songs. You have 12."` for 12.

**Interfaces:**
- Consumes:
  - `CareerService.ScoreLibraryAsync` and `CreateAsync(..., songPool)` (Task 3)
  - `SongPickerMenu.SetContext` (Task 4)
  - `PickerList` and `PicksStore` (Tasks 1–2)

- [ ] **Step 1: CareerFlow test**
  - Write `NotEnoughPicksMessage_Text` and watch it fail to compile.
  - Implement the message and watch it pass.

- [ ] **Step 2: Layout**
  - Narrow the INSTRUMENT selector to 460 wide (still at x 60).
  - Add a `SectionLabel` "SONGS" at (564, 474, 400, 34) and `_songsControl = GarageControl.ArrowSelector(form, "Songs", out _songsText)` at (560, 512, 480, 76).
  - Register it with `AddNavigatable` after the instrument control and before Start. Add `private const int SongsRow = 3;`.

- [ ] **Step 3: Behavior**
  - State:
    - `bool _pickOwn`, false by default: every new career starts on WHOLE LIBRARY (random songs from the whole library, as today), and picking is opt-in
    - `List<string> _picks`, loaded once from `PicksStore.Load(CareerRuntime.CareerDir)` the first time picking is used
    - `PickerList _lastList` with the `(Instrument, Difficulty)` it was scored for.
  - Left/Right on the row flips `_pickOwn`, then Refresh, Stamp and NudgePaper.
  - Green on the row:
    - If `!_pickOwn`, set `_pickOwn = true` and refresh.
    - Otherwise, score the library: `Busy`, `BackCancelsBusy`, `SetStatus("Scoring your library…")` and `SetProgress(0)`, the same pattern as `Create()`, cancellation-safe. Then `CareerMenus.SongPicker.SetContext(eligible, _picks, list => { _lastList = list; _picks = list.AllPicked.ToList(); _returnToSongs = true; })` and `TurnForward(() => Manager.PushMenu(MenuManager.Menu.CareerSongPicker))`.
    - Set `_songsControl.OpensPage = true` only while `_pickOwn`.
  - Row text:
    - `WHOLE LIBRARY`, or
    - `PICK MY OWN · {n} picked`, where n is `_lastList.PickedEligibleCount` when `_lastList` matches the current instrument and difficulty, or `_picks.Count` otherwise.
    - Details: `"Build the tour from your whole library, or only from songs you pick. Left/Right to switch, press to pick."`
  - `OnShown`: after `Refresh()`, select `SongsRow` if `_returnToSongs` (then clear the flag), or `DifficultyRow` otherwise.
  - `Create()` with `_pickOwn`:
    - After the player checks, score the library (same busy and progress pattern).
    - Build `new PickerList(eligible, _picks)`.
    - If `PickedEligibleCount < PickerList.MinPicks`, show `Message("Not enough songs", CareerFlow.NotEnoughPicksMessage(n))` and stop.
    - Otherwise call `CreateAsync(..., songPool: _picks)`.
    - Whole-library creation is unchanged.

- [ ] **Step 4: Unity compile and the full test suite**
  - Expected: 0 `error CS`, all tests pass.

- [ ] **Step 5: Commit**
  - Message: `feat(career): SONGS row — start a career from songs you pick`.

### Task 6: Fame tag and clickable meter on the tour map (Unity)

**Files:**
- Modify: `Assets/Script/Career/Menus/TierMapMenu.cs`. `BuildMeter` is around line 324, `OpenFame` around line 312, and the Blue entry around line 97.

**Interfaces:**
- Consumes: the existing `FameMeter.Root`, `Guarded`, `OpenFame` and `Fame.Applies`.

- [ ] **Step 1: Build the tag**
  - In `BuildMeter`, add the FAME tag: `GarageDays.Stamp(transform, "FAME", -4f)`, placed with `GarageDays.At(tag.rectTransform, 905, 982, 150, 64)`.
  - Give it a `Button` (`targetGraphic` = the stamp's text or its background, with `raycastTarget = true`). `onClick` → `Guarded(OpenFame)`.
  - If `Stamp`'s look doesn't fit a button, use a small `PaperSheet` tag with `Hand` text in Red. The look is the builder's call (spec: "Left to the builder").

- [ ] **Step 2: Make the meter clickable**
  - Add an `Image` with alpha 0 and `raycastTarget = true` to `_meter.Root`, plus a `Button` whose `onClick` → `Guarded(OpenFame)`.

- [ ] **Step 3: Show and hide with the meter**
  - Wherever `ShowMeter(show)` runs, also call `_fameTag.gameObject.SetActive(show && Fame.Applies(_save))`.
  - The meter's button only exists while the meter shows, so it follows on its own.

- [ ] **Step 4: Unity compile, then build the player**
  - Expected: 0 `error CS`, then `Build Finished, Result: Success`.
  - Confirm `D:/YARG-Career/Build/Play Career.bat` still exists.

- [ ] **Step 5: Commit**
  - Message: `feat(career): clickable FAME tag and fame meter on the tour map`.

### Task 7: Wrap-up

- [ ] **Step 1: Run the full test suite**
  - Expected: all pass. Write the count in the ledger.
- [ ] **Step 2: README**
  - Under the career features list in `README.md`, add one line: "Pick your own songs: choose PICK MY OWN on New Career and tick at least 15 songs; the tour is built from them by difficulty."
  - Add one line about the FAME tag.
  - Commit: `docs(career): README for song picking and the Fame tag`.
- [ ] **Step 3: Memory**
  - Update the `yarg-career-mode-status.md` memory and its `MEMORY.md` line: the picker and Fame tag are built (commit hash), and the owner still needs to playtest them.
- [ ] **Step 4: Hand back to the owner**
  - Do not bump the version or publish a release without the owner asking.
