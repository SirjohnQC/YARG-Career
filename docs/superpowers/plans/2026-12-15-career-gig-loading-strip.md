# Career Gig Loading Strip Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** While a career gig loads, show a Garage Days paper strip under YARG's unchanged loading text. The strip holds the venue's taped Polaroid, the venue, the tier, the song and an ENCORE mark.

**Architecture:** The strip's text is a pure, unit-tested builder (`GigBill`) in the YARG.Career library. A small `CareerLoadingStrip` MonoBehaviour is attached from career code to YARG's persistent `LoadingScreen` GameObject. In `OnEnable` it builds the strip when `CareerSession.Active`, and in `OnDisable` it destroys it. No YARG file changes: `LoadingContext` already toggles that GameObject's active state.

**Tech Stack:** Unity 6000.3.5f2, C#, uGUI + TextMeshPro, xUnit/NUnit as used by `YARG.Career.UnitTests` (net8.0).

**Spec:** `docs/superpowers/specs/2026-12-15-career-gig-loading-strip-design.md`

## Global Constraints

- YARG's loading text, its position and its behaviour stay unchanged. Outside career mode nothing changes.
- No added waiting: the strip lives exactly as long as YARG's loading screen.
- No new save fields.
- Drawn with the existing `GarageDays` helpers (`PaperSheet`, `Polaroid`, `Tape`, `TitleFont`/`HandFont`/`TypeFont`, palette).
- Photo: `GarageDays.VenuePhoto(CareerSession.TierIndex, CareerSession.Save.Seed)`. Venue name: `Save.Tiers[TierIndex].Name`.
- Decorations take no raycasts (the GarageDays factories already ensure it).
- Never push to origin. Commits stay on branch `career`.

## Review Focus

1. **A normal song played after a career gig:** `CareerSession` has ended, so no strip appears. Task 2 step 4 (playtest).
2. **Retry from the fail menu reloads gameplay:** the strip shows again, once, with no duplicate strips stacked. Task 2 builds in `OnEnable` and destroys in `OnDisable`, and the attach is idempotent (`GetComponent` before `AddComponent`).
3. **A long song title or artist:** text auto-sizes and truncates inside the strip, never overflowing the paper. Covered by the `GigBill` tests for empty/null fields and by the playtest with the longest built-in setlist title.
4. **A venue with no photo yet:** the Polaroid shows the undeveloped frame (`Polaroid` handles a null sprite). Playtest any tier above 1.
5. **An out-of-range or bad session state** (TierIndex past `Tiers`, or a missing song): `GigBill` falls back to safe text, and the strip never throws into YARG's loading. `OnEnable` wraps the build in try/catch with one `YargLogger` warning. Covered by the `GigBill` tests.

---

### Task 1: `GigBill` — the strip's text

**Files:**
- Create: `YARG.Career/YARG.Career/Progression/GigBill.cs` (Unity makes its `.meta` in Task 2's compile pass; commit it then)
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/GigBillTests.cs`

**Interfaces:**
- Produces: `public sealed class GigBill { string Venue; string Tonight; string Tier; string Song; bool Encore; }` (read-only properties)
  and `public static GigBill GigBill.For(string venueName, int tierIndex, string title, string artist, bool encore)`.

- [ ] **Step 1: Write the failing tests** (match the test framework and style of `VenueVariantsTests.cs`)

  - `For_FullGig`: `For("Mike's Garage", 0, "Song A", "Band B", false)` gives Venue `"Mike's Garage"`, Tonight `"TONIGHT: Mike's Garage"`, Tier `"Tier 1"`, Song `"\"Song A\" — Band B"`, Encore `false`.
  - `For_EncoreFlag`: with `encore: true`, Encore is `true` and the other fields are unchanged.
  - `For_NoArtist`: artist `null` or `""` gives Song `"\"Song A\""` with no dash.
  - `For_NoTitle`: title `null` or whitespace gives Song `""` (no empty quotes, even with an artist).
  - `For_NoVenue`: venue `null` or whitespace gives Venue `"Tonight's gig"` and Tonight `"TONIGHT"`.
  - `For_TrimsFields`: surrounding whitespace is trimmed from all three strings.
  - `For_TierIndexClamped`: `tierIndex` `-1` gives Tier `"Tier 1"`, and `4` gives `"Tier 5"`.

- [ ] **Step 2: Run them to verify they fail**

  Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter GigBill`
  Expected: build failure, because `GigBill` is not defined.

- [ ] **Step 3: Implement `GigBill.For` in `GigBill.cs`** (namespace `YARG.Career.Progression`, no Unity references)

- [ ] **Step 4: Run all library tests**

  Run: `dotnet test YARG.Career/YARG.Career.UnitTests`
  Expected: `Failed: 0`. The total is 146 plus the new tests.

- [ ] **Step 5: Commit** `feat(career): GigBill text for the gig loading strip`

### Task 2: `CareerLoadingStrip` on YARG's loading screen

**Files:**
- Create: `Assets/Script/Career/Menus/GarageDays/CareerLoadingStrip.cs`
- Modify: `Assets/Script/Career/CareerGigLauncher.cs`, in `Play`, just before `GlobalVariables.Instance.LoadScene(SceneIndex.Gameplay)`

**Interfaces:**
- Consumes: `GigBill.For(...)` (Task 1); `CareerSession.Save/TierIndex/Song/IsEncore/Active`; `GarageDays.PaperSheet/Polaroid/Tape/Text/At/VenuePhoto`, fonts and palette.
- Produces: `public sealed class CareerLoadingStrip : MonoBehaviour` and `public static void CareerLoadingStrip.Attach()`. `Attach` adds the component to `LoadingScreen.Instance.gameObject` only if it isn't already there.

- [ ] **Step 1: Implement `CareerLoadingStrip`**
  - `OnEnable`: if `!CareerSession.Active`, return. Otherwise build the strip under `transform` inside try/catch, with one `YargLogger.LogFormatWarning` on failure and no partial strip left behind.
  - Layout: a full-width-ish paper strip (`PaperSheet`, tilt about -1°), about 1100×330, anchored bottom-centre, its centre roughly 22% up the screen so it sits below YARG's `LoadingPhrase`/`SubPhrase`.
    - Left: a `Polaroid` (about 230×275, tilt about 4°) with `Tape` on top, captioned with `bill.Venue`.
    - Right column:
      - `bill.Tonight` in `TitleFont`
      - `bill.Tier` in `HandFont`
      - `bill.Song` in `TypeFont`, auto-sizing from 22 to 36, one line, ellipsis
    - When `bill.Encore`: an ENCORE stamp in `GarageDays.Red` (`TitleFont`, tilt about -8°).
  - Venue name: `Save.Tiers[TierIndex].Name` when the index is in range, else `null`.
  - The strip is the GameObject's last sibling, so it draws over the background and doesn't move YARG's texts.
  - `OnDisable`: destroy the strip if it exists.
- [ ] **Step 2: Call `CareerLoadingStrip.Attach()` in `CareerGigLauncher.Play`** before `LoadScene`.
- [ ] **Step 3: Compile and build**
  - Run a Unity batch compile pass (D:\Unity\cli\bin\unity.exe, as in earlier tasks). Expected: no compile errors, and `GigBill.cs.meta` plus `CareerLoadingStrip.cs.meta` are created.
  - Rebuild `D:\YARG-Career\Build\YARG.exe`.
  - Run `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Failed: 0`.
- [ ] **Step 4: Owner playtest** via `Play Career.bat`. Check each of these:
  1. A tier 1 gig shows the strip with the garage photo, and YARG's "Loading…" text is unchanged above it.
  2. An encore shows the ENCORE stamp.
  3. A Retry after a fail shows exactly one strip.
  4. A normal Quickplay song after a career gig shows no strip.
  5. Gig launch takes no longer than before.
- [ ] **Step 5: Commit** `feat(career): Garage Days strip on the gig loading screen` (include both `.meta` files), and log the task in a new ledger at `.superpowers/sdd/2026-12-15-career-gig-loading-strip/progress.md`.
