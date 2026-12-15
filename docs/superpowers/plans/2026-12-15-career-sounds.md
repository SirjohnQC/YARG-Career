# Career Sounds Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Career mode plays the owner's own sounds for menu movement, confirming, failing and passing a gig. Everything outside career mode is unchanged.

**Architecture:**
- **Choosing sounds:** pure, unit-tested name logic (`CareerSoundNames`) in the YARG.Career library. It picks the win sound by venue and star count, and picks "ah man" or "ah man again".
- **Playing sounds:** a Unity-side static `CareerSounds` player loads files from `StreamingAssets/career/sounds/{UI,failing,winning}` through `GlobalAudioHandler.LoadCustomFile`. It caches one `StemMixer` per file and restarts it on each play.
- **Hooks:** small calls in the career menus, at YARG's fail-sound line, and in the score screen's career pass code.

**Tech Stack:** Unity 6000.3.5f2, C#, YARG's BASS audio through `GlobalAudioHandler`, NUnit (`YARG.Career.UnitTests`, net8.0), Python 3 for the import tool.

**Spec:** `docs/superpowers/specs/2026-12-15-career-sounds-design.md`

## Global Constraints

- Nothing changes outside career mode. YARG's fail sound, menus and volumes stay as they are.
- No change to YARG.Core (it is a submodule).
- A missing or unreadable sound file never breaks a menu or a gig. It is skipped silently, with one log line.
- Sounds must feel instant on navigation.
- Voice: male for now. The female files ship but are unused.
- "Again" is decided from the band's existing story history. No new save fields.
- Volume is YARG's `SettingsManager.Settings.SfxVolume.Value`.
- A rapid repeat restarts the sound and never stacks.
- Never push to origin.

## Review Focus

1. **Holding Down on a long setlist** (key repeat): the sound restarts each step and never stacks. It doesn't play when the selection didn't move (top or bottom of the list). Task 3 plays only when `SelectedBehaviour` changed. Playtest step.
2. **A sound file deleted from the build's StreamingAssets:** the menus still work and no exception reaches the navigator. Task 3 wraps load and play in try/catch. Playtest by renaming one file.
3. **Failing the same song twice:** the first fail plays `ah_man_male` and the second plays `ah_man_again_male`, even across a game restart (history is saved). Task 1 tests count the current attempt as already recorded, because `RecordFail` runs before the fail sound.
4. **Passing with a star count no file covers** (0 stars, or 1 before the owner adds 1-star files), or at venue 2+: silence and no error. Task 1 tests.
5. **Quickplay fail and pass after a career session:** YARG's stock FailSound, and no win sound. Task 3 branches on `CareerSession.Active`. Playtest step.

---

### Task 1: `CareerSoundNames` — which file plays

**Files:**
- Create: `YARG.Career/YARG.Career/Story/CareerSoundNames.cs` (namespace `YARG.Career.Story`; its `.meta` comes from Task 3's Unity build)
- Test: `YARG.Career/YARG.Career.UnitTests/Story/CareerSoundNamesTests.cs`

**Interfaces:**
- Produces:
  - `public static bool CareerSoundNames.TryParseWin(string nameWithoutExtension, out int venue, out int minStars, out int maxStars)`, where `venue` is 1-based.
  - `public static string CareerSoundNames.PickWin(IEnumerable<string> namesWithoutExtension, int tierIndex, int stars)`. `tierIndex` is 0-based. Returns the matching name or `null`.
  - `public static string CareerSoundNames.PickFail(IEnumerable<AttemptRecord> history, string songHash, string voice)`. Returns `"ah_man_" + voice` or `"ah_man_again_" + voice`.

- [ ] **Step 1: Write the failing tests**
  - `TryParseWin_Range`: `"venue1_2-3-stars"` gives (1, 2, 3), and `"venue1_4-5star"` gives (1, 4, 5).
  - `TryParseWin_Single`: `"venue2_1-star"` and `"venue2_1star"` give (2, 1, 1).
  - `TryParseWin_CaseInsensitive`: `"Venue1_2-3-Stars"` parses.
  - `TryParseWin_Rejects`: `"venue0_1-star"`, `"venue1_3-2-stars"`, `"venue1_stars"`, `"select"`, `null` and `"venue1_6-star"` all return false. Stars must be 0..5 with min ≤ max.
  - `PickWin_MatchesVenueAndStars`: the names `{venue1_2-3-stars, venue1_4-5star}` give: tierIndex 0 with 3 stars → `venue1_2-3-stars`; 5 stars → `venue1_4-5star`; 1 star → `null`; tierIndex 1 with 4 stars → `null`.
  - `PickWin_NarrowestRangeWins`: with `{venue1_1-5-stars, venue1_4-star}`, 4 stars gives `venue1_4-star`. On a tie, the ordinal-first name wins.
  - `PickWin_IgnoresUnparseable`: with `{select, venue1_2-3-stars}`, 2 stars gives `venue1_2-3-stars`.
  - `PickFail_FirstFail`: a history holding only the current failed attempt for hash "H" gives `"ah_man_male"`.
  - `PickFail_Again`: two failed attempts for "H" give `"ah_man_again_male"`.
  - `PickFail_OtherSongsAndPassesDontCount`: one fail for "H" plus fails for "X" and a pass for "H" give `"ah_man_male"`.
  - `PickFail_NullHistory`: a `null` history gives `"ah_man_male"`.

- [ ] **Step 2: Run them to see them fail**
  Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter CareerSoundNames`
  Expected: build failure, because `CareerSoundNames` is not defined.

- [ ] **Step 3: Implement `CareerSoundNames`**
  - Win regex: `^venue([1-9][0-9]*)_([0-5])(?:-([0-5]))?-?stars?$` (case-insensitive).
  - Fail rule: "again" when there are 2 or more attempts with `!Passed && SongHash == songHash`.

- [ ] **Step 4: Run all library tests**
  Run: `dotnet test YARG.Career/YARG.Career.UnitTests`
  Expected: `Failed: 0`. The total is 175 plus the new tests.

- [ ] **Step 5: Commit** `feat(career): sound name rules for win and fail sounds`

### Task 2: Import tool and sound files

**Files:**
- Create: `YARG.Career/tools/import_career_sounds.py`
- Create: `Assets/StreamingAssets/career/sounds/{UI,failing,winning}/*` (copied by the tool; Unity makes the `.meta` files in Task 3)

**Interfaces:**
- Produces: the folder layout `Assets/StreamingAssets/career/sounds/<UI|failing|winning>/<name>.<ext>`. Names are kept as the owner wrote them, and the extensions are `.wav .mp3 .ogg .opus .flac`.

- [ ] **Step 1: Write the tool**
  - Usage: `python import_career_sounds.py <source dir> [<unity project dir>]`, with a module docstring in the style of `import_venue_photos.py`.
  - It copies each file whose extension is supported from `<source>/UI`, `<source>/failing` and `<source>/winning` (folder names matched case-insensitively) to the matching destination folder. It overwrites the file and keeps any existing `.meta`.
  - It prints `copied <folder>/<file>` or `skipped <path>` (unsupported extension) for each file.
  - It never deletes anything.
- [ ] **Step 2: Run it**
  Run: `python YARG.Career/tools/import_career_sounds.py D:/YARG-Career/sounds`
  Expected: 12 `copied` lines (6 UI, 4 failing, 2 winning), and 0 skipped.
- [ ] **Step 3: Commit** the tool plus the 12 sound files: `feat(career): import tool and owner's career sounds`

### Task 3: `CareerSounds` player and hooks

**Files:**
- Create: `Assets/Script/Career/CareerSounds.cs` (namespace `YARG.Career`)
- Modify:
  - `Assets/Script/Career/Menus/CareerMenuBase.cs` (`BuildScheme`)
  - `Assets/Script/Career/Menus/CareerSlotsMenu.cs:78-80`, `NewCareerMenu.cs:140-142`, `TierMapMenu.cs:78-80` (Left/Right entries)
  - `Assets/Script/Career/Menus/GarageDays/GarageControl.cs` (`Confirm`)
  - `Assets/Script/Career/Menus/TierMenu.cs` (setlist song rows)
  - `Assets/Script/Gameplay/GameManager.cs:918`
  - `Assets/Script/Menu/ScoreScreen/ScoreScreenMenu.cs` (`RecordCareerPass`)

**Interfaces:**
- Consumes: `CareerSoundNames.PickWin` and `PickFail` (Task 1); the folder layout from Task 2.
- Produces:
  - `public enum CareerSound { Up, Down, Left, Right, Select, SelectGig }`
  - `public static class CareerSounds` with:
    - `void Preload()`
    - `void Play(CareerSound sound)`
    - `void PlayFail(string songHash)`
    - `void PlayWin(int tierIndex, int stars)`
  - `public CareerSound ConfirmSound = CareerSound.Select;` on `GarageControl`

- [ ] **Step 1: Implement `CareerSounds`**
  - Root folder: `Path.Combine(Application.streamingAssetsPath, "career", "sounds")`.
  - UI file names: Up=`guitar_strings_going_up`, Down=`guitar_strings_going_down`, Left=`guitar_noise_music_left`, Right=`guitar_noise_music_right`, Select=`select`, SelectGig=`selecting_gig`. Match any supported extension.
  - Cache one `StemMixer` per full path, made with `GlobalAudioHandler.LoadCustomFile(path, 1f, SettingsManager.Settings.SfxVolume.Value)`.
  - To play: `SetVolume` to the current SFX volume, `SetPosition(0)`, `Play()`.
  - A failed load is remembered as missing, so it isn't retried every keypress. It logs one `YargLogger.LogFormatWarning`.
  - Everything is inside try/catch.
  - `Preload()` loads the six UI sounds. Call it from `CareerMenus.Build`.
  - `PlayFail` uses `CareerSession.Save?.Story?.History` and voice `"male"`, looking in `failing/`.
  - `PlayWin` lists the file names in `winning/` (without extensions) and plays the `PickWin` result, if there is one.
- [ ] **Step 2: Add the menu hooks**
  - **Up/Down:** in `CareerMenuBase.BuildScheme`, replace `NavigateUp`/`NavigateDown` with entries of the same action and localization key that remember `NavigationGroup.CurrentNavigationGroup.SelectedBehaviour`, call `SelectPrevious`/`SelectNext(context.IsRepeat)`, and play Up/Down only if the selection changed.
  - **Left/Right:** in the three menus, play Left/Right in the existing entries.
  - **Confirm:** `GarageControl.Confirm` plays `ConfirmSound` and then invokes `OnConfirm`.
  - **Setlist:** in `TierMenu`, playable song rows set `ConfirmSound = CareerSound.SelectGig`.
- [ ] **Step 3: Add the gig hooks**
  - In `GameManager.cs:918`: if `CareerSession.Active`, call `CareerSounds.PlayFail(CareerSession.Song.SongHash)`. Otherwise keep `GlobalAudioHandler.PlayVoxSample(VoxSample.FailSound)`. Mark it with a `// CAREER:` comment, as the other edits there are.
  - In `ScoreScreenMenu.RecordCareerPass`: right after `RecordAttempt`, call `CareerSounds.PlayWin(CareerSession.TierIndex, (int) s.Stars)`.
- [ ] **Step 4: Build**
  - Back up `D:\YARG-Career\Build\Play Career.bat`.
  - Run the player build: `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -buildWindows64Player "D:/YARG-Career/Build/YARG.exe" -logFile <log>`.
  - Expected: 0 `error CS`, `Build Finished, Result: Success.`, `.meta` files created for `CareerSounds.cs`, `CareerSoundNames.cs` and the sounds, the sounds present in `Build/YARG_Data/StreamingAssets/career/sounds`, and `Play Career.bat` still present.
  - Then run `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 5: Commit** `feat(career): career menu, fail and win sounds`, including all the new `.meta` files.
- [ ] **Step 6: Owner playtest.** Check each of these:
  1. Up/Down/Left/Right and confirm sounds play on the slots, new career, map and setlist screens.
  2. Play on a song gives `selecting_gig`.
  3. Fail once gives "ah man", and failing the same song again gives "ah man again".
  4. Pass at venue 1 with 2–3 or 4–5 stars gives the matching win sound.
  5. Holding Down doesn't stack the sound.
  6. A Quickplay fail still gives YARG's stock sound.
