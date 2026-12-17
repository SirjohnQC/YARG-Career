# Career Miss Sounds Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In career gigs, every missed note and wrong strum or hit plays a Guitar Hero-style sour clank (guitar/keys) or dead stick clack (drums).

**Architecture:** A pure picker in YARG.Career chooses the take and applies the 0.1 s throttle (unit-tested). `CareerSounds.PlayMiss` in Unity loads the `missing/` takes and plays the pick. The gameplay players call it first and fall back to YARG's stock sound only when it returns false.

**Tech Stack:** C# (.NET for YARG.Career + NUnit; Unity 6000.3.5f2 for Assets), Python import tool, ElevenLabs SFX.

**Spec:** `docs/superpowers/specs/2026-12-17-career-miss-sounds-design.md`

## Global Constraints

- Career only: gate on `CareerSession.Active`; Quickplay behaviour is byte-for-byte unchanged.
- Never play while `GameManager.IsSeekingReplay`.
- Throttle: at most one career miss sound every **0.1 s** (shared across both kinds).
- Take names: `miss_guitar_<n>` and `miss_drums_<n>` (n = 1, 2, …), any extension CareerSounds reads, in `career/sounds/missing/`.
- Wrong strum/hit sounds still respect `SettingsManager.Settings.OverstrumAndOverhitSoundEffects`.
- No takes for a kind means YARG's stock behaviour (never silence by accident).
- Volume = `SettingsManager.Settings.SfxVolume` (already done by `PlayFile`).
- Vocals: unchanged.

## Review Focus

1. A burst of misses (missed 16th run, chord of 3 notes missed at once) must give one clank, not 3 stacked. Pinned in Task 1 (`Pick_ThrottlesWithin100ms`); a chord is a single `OnNoteMissed` call.
2. Rewinding or seeking a replay in a career gig must stay silent. Task 2 keeps the existing `IsSeekingReplay` guards around the new calls.
3. Only one take installed: picks it every time, with no "avoid repeat" infinite loop. Pinned in Task 1 (`Pick_SingleTake_RepeatsIt`).
4. Files named `Miss_Guitar_2.MP3` or with stray files in the folder (`notes.txt`, `miss_guitar_x.wav`): case-insensitive match, non-numeric suffix ignored. Pinned in Task 1 (`IsMissTake_*`).
5. A miss right after a 10+ streak in career must not play both the clank and YARG's `NoteMiss`. Task 2 makes the stock call conditional on `PlayMiss` returning false.

---

### Task 1: Pure miss-sound picker

**Files:**
- Create: `YARG.Career/YARG.Career/Story/MissSoundPicker.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Story/MissSoundPickerTests.cs`

**Interfaces:**
- Produces:
  - `public enum MissKind { Guitar, Drums }` (namespace `YARG.Career.Story`)
  - `public static bool MissSoundPicker.IsMissTake(string nameWithoutExtension, MissKind kind)`: matches `^miss_(guitar|drums)_[0-9]+$`, case-insensitive.
  - `public MissSoundPicker(Random rng)`
  - `public const double MinGapSeconds = 0.1;`
  - `public string? Pick(MissKind kind, IReadOnlyList<string> names, double nowSeconds)`: filters `names` with `IsMissTake`. It returns null when none match, or when less than `MinGapSeconds` has passed since the last non-null pick (of either kind). Otherwise it returns a random take, never the previous take for that kind when 2 or more exist, and records the time and take.
  - `public bool HasTakes(MissKind kind, IReadOnlyList<string> names)`

- [ ] **Step 1: Write the failing tests** (`MissSoundPickerTests`)
  - `IsMissTake_MatchesKindAndNumber`: `IsMissTake("miss_guitar_1", Guitar)` true; `("Miss_Guitar_12", Guitar)` true; `("miss_drums_1", Guitar)` false; `("miss_guitar_x", Guitar)` false; `("miss_guitar_", Guitar)` false; `(null, Guitar)` false.
  - `Pick_NoTakes_ReturnsNull`: names `{ "notes", "miss_drums_1" }`, kind Guitar → null; `HasTakes(Guitar, …)` false.
  - `Pick_SingleTake_RepeatsIt`: names `{ "miss_guitar_1" }`, picks at t = 0, 1, 2 → all `"miss_guitar_1"`.
  - `Pick_NeverSameTakeTwiceInARow`: 4 guitar takes, `new Random(3)`, 50 picks at t = i × 1.0 → no two consecutive equal; every take appears at least once.
  - `Pick_ThrottlesWithin100ms`: pick at t = 1.00 non-null; t = 1.05 null (either kind); t = 1.10 non-null. A null pick does not reset the gap: t = 1.15 null, t = 1.20 non-null.
- [ ] **Step 2: Run** `dotnet test --filter MissSoundPickerTests` in `YARG.Career/YARG.Career.UnitTests`. Expected: FAIL (types missing).
- [ ] **Step 3: Implement `MissSoundPicker`** as above. Treat the first pick as always allowed (last time = −infinity). Take the 0.1 s boundary as `now - last >= MinGapSeconds - 1e-9`.
- [ ] **Step 4: Run** the full `dotnet test`. Expected: all pass (415 + 5).
- [ ] **Step 5: Commit** `feat(career): miss sound picker (takes + 0.1 s throttle)`.

### Task 2: Play it in career gigs

**Files:**
- Modify: `Assets/Script/Career/CareerSounds.cs` (add `PlayMiss`; preload `missing/` takes in `Preload`)
- Modify: `Assets/Script/Gameplay/Player/TrackPlayer.cs:1035-1075` (`OnNoteMissed`, `OnOverhit`; keys and drums reach the base `OnOverhit`, and today they play no wrong-hit sound)
- Modify: `Assets/Script/Gameplay/Player/FiveFretGuitarPlayer.cs:538-556` (`OnOverhit`)
- Modify: `YARG.Career/tools/import_career_sounds.py` (`FOLDERS` gains `"missing"`; update the docstring)

**Interfaces:**
- Consumes: `MissKind`, `MissSoundPicker` (Task 1).
- Produces: `public static bool CareerSounds.PlayMiss(MissKind kind)`. It returns true when career handled the miss (a sound played, or the throttle swallowed it), so the caller skips YARG's stock sound. It returns false when not `CareerSession.Active`, or when there are no takes for `kind`.

- [ ] **Step 1: `CareerSounds.PlayMiss`.** List the take names in `Root/missing` once and cache them (like `PlayWin` does). Keep one `MissSoundPicker` (`new Random()`). Use `Time.realtimeSinceStartupAsDouble` for the time. Play with `PlayFile("missing", pick)`. `Preload()` also calls `Get("missing", name)` for every cached take, so the first miss doesn't hitch. Wrap it in try/catch like `PlayWin`; on an exception, return false.
- [ ] **Step 2: Missed note.** In `TrackPlayer.OnNoteMissed`, inside `!GameManager.IsSeekingReplay`, compute `var kind = this is DrumsPlayer ? MissKind.Drums : MissKind.Guitar;` and call `bool handled = CareerSounds.PlayMiss(kind)` before the streak check. Change the stock line so `NoteMiss` plays only when `!handled && LastCombo >= 10`. Camera punch stays on `LastCombo >= 10`, unchanged. Skip `VocalsPlayer` (it doesn't use TrackPlayer misses).
- [ ] **Step 3: Wrong strum/hit.** Add `protected bool OverhitHandledByCareer` to `TrackPlayer`. In the base `OnOverhit`, set it to `!GameManager.IsSeekingReplay && SettingsManager.Settings.OverstrumAndOverhitSoundEffects.Value && CareerSounds.PlayMiss(kind)`, using the same `kind` expression as Step 2. This covers drums and both keys players with no further edits. In `FiveFretGuitarPlayer.OnOverhit` (which calls `base.OnOverhit()` first), play the random `Overstrum1..4` only when `!OverhitHandledByCareer`.
- [ ] **Step 4: Import tool.** Add `"missing"` to `FOLDERS`, and run `python -I YARG.Career/tools/import_career_sounds.py D:/YARG-Career/sounds` with an empty `D:/YARG-Career/sounds/missing` to check it handles an empty folder.
- [ ] **Step 5: Compile pass.** Run `D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe -batchmode -quit -projectPath "D:/YARG-Career/YARG" -logFile <scratch>/compile.log`. Expected: no `error CS`. Then commit `feat(career): GH-style miss sounds in career gigs`.

### Task 3: Sounds, build, playtest

**Files:**
- Create: `D:/YARG-Career/sounds/candidates/miss_guitar_c<n>.mp3`, `miss_drums_c<n>.mp3` (ElevenLabs, owner's credits)
- Create: `D:/YARG-Career/sounds/missing/miss_guitar_<n>`, `miss_drums_<n>` (the owner's picks)

- [ ] **Step 1: Generate candidates** with ElevenLabs sound effects, about 0.4–0.7 s each.
  - 4 × guitar: "sour out-of-tune electric guitar clank, muted wrong-note strum, short, dry".
  - 4 × drums: "dead muffled drumstick clack on rim, short miss hit, dry".
- [ ] **Step 2: The owner picks** (listening in Explorer). Copy the picks into `sounds/missing/` as `miss_guitar_1..` and `miss_drums_1..`, then run the import tool.
- [ ] **Step 3: Build the player:** `Unity.exe -batchmode -quit -projectPath "D:/YARG-Career/YARG" -buildWindows64Player "D:/YARG-Career/Build/YARG.exe" -logFile D:/YARG-Career/build-miss.log`. Expected: `Build Finished, Result: Success.`
- [ ] **Step 4: Owner playtest checklist.**
  1. A miss on a 0 streak clanks.
  2. A 10+ streak break gives one sound, not two.
  3. A wrong strum clanks.
  4. A missed fast run doesn't machine-gun.
  5. Drums clack.
  6. Quickplay is unchanged.
  7. A replay rewind is silent.
  8. Turning the overstrum setting off stops the wrong-strum clank only.
- [ ] **Step 5:** Commit any import/tool changes, update `D:\YARG-Career\NOTES.md` (move the idea to Done), and update memory.
