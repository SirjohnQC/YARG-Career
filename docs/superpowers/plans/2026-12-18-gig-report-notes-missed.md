# Gig Report: Notes Missed Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The career gig report shows a `Notes missed` row directly under `Notes`.

**Architecture:** The row list moves out of the Unity-side `GigReport.BuildStats` into a pure model `GigReportRows` in `YARG.Career/Gig` (same pattern as `PauseCardModel`), so it can be unit-tested. `BuildStats` draws whatever rows the model returns, at a 62 px spacing.

**Tech Stack:** Unity 6000.3.5f2, C# 9 (netstandard2.1), NUnit via `dotnet test`.

**Spec:** `docs/superpowers/specs/2026-12-18-gig-report-notes-missed-design.md`

## Global Constraints

- Row label is exactly `Notes missed`; value is the plain number (`BaseStats.NotesMissed`), shown even at `0`.
- Row order: Notes, Notes missed, Max streak, Star Power phrases, then (guitar only) Overstrums · ghost inputs.
- Existing row copy is unchanged: `"{hit} / {total}   <color=#{hex}>{pct}%</color>"`, pct = floor(100·hit/total), 100 when total is 0.
- Row spacing 62 (was 70), first row still at y=430, so five rows end at 724, above the fail meter at 750.
- Quickplay score screen is not touched.

## Review Focus

- A song with zero notes for the instrument (total 0): pct stays 100, missed shows `0`. Test in Task 1.
- Non-guitar instrument (drums, vocals): four rows, no overstrum row. Test in Task 1.
- A full combo: missed row still present with `0`, not hidden like YARG's own card. Test in Task 1.

---

### Task 1: GigReportRows model and gig report wiring

**Files:**
- Create: `YARG.Career/YARG.Career/Gig/GigReportRows.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/GigReportRowsTests.cs`
- Modify: `Assets/Script/Career/Menus/GarageDays/GigReport.cs:190-214` (`BuildStats`)

**Interfaces:**
- Produces: `namespace YARG.Career.Gig; public static class GigReportRows { public static List<(string Name, string Value)> Build(int notesHit, int totalNotes, int notesMissed, int maxCombo, int starPowerHit, int starPowerTotal, (int Overstrums, int GhostInputs)? guitar, string pctColorHex); }`
  (YARG.Career must not depend on Unity; the caller passes the hex from `ColorUtility.ToHtmlStringRGB(GarageDays.Red)`.)

- [ ] **Step 1: Write the failing tests** in `GigReportRowsTests.cs`:
  - `Build_Guitar_FiveRowsInOrder`: `Build(450, 500, 50, 212, 5, 6, (3, 1), "FF0000")` equals
    `[("Notes","450 / 500   <color=#FF0000>90%</color>"), ("Notes missed","50"), ("Max streak","212"), ("Star Power phrases","5 / 6"), ("Overstrums · ghost inputs","3 · 1")]`.
  - `Build_NonGuitar_NoOverstrumRow`: `guitar: null` → 4 rows, last is `("Star Power phrases", …)`.
  - `Build_FullCombo_ShowsZeroMissed`: `Build(500, 500, 0, 500, 6, 6, null, "FF0000")[1]` equals `("Notes missed","0")`.
  - `Build_NoNotes_PercentIs100`: `Build(0, 0, 0, 0, 0, 0, null, "FF0000")[0].Value` equals `"0 / 0   <color=#FF0000>100%</color>"`.

- [ ] **Step 2: Run** `dotnet test YARG.Career/YARG.Career.UnitTests --filter GigReportRowsTests`. Expected: build fails, `GigReportRows` not found.

- [ ] **Step 3: Implement `GigReportRows.Build`** per the Interfaces block and Global Constraints.

- [ ] **Step 4: Run** `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: all pass (previous count + 4).

- [ ] **Step 5: Wire `GigReport.BuildStats`** to call `GigReportRows.Build(stats.NotesHit, stats.TotalNotes, stats.NotesMissed, stats.MaxCombo, stats.StarPowerPhrasesHit, stats.TotalStarPowerPhrases, stats is GuitarStats g ? (g.Overstrums, g.GhostInputs) : null, red)` and draw the rows with `y += 62`. Keep the doc comment accurate (mention notes missed).

- [ ] **Step 6: Compile in Unity** (also generates the `.meta` for the new file):
  `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath D:/YARG-Career/YARG -logFile D:/YARG-Career/compile-missed.log`
  Expected: exit 0, no `error CS` in the log, `GigReportRows.cs.meta` exists.

- [ ] **Step 7: Commit** only these files (the working tree has unrelated DiveBar work in progress; do not stage it):
  ```bash
  git add YARG.Career/YARG.Career/Gig/GigReportRows.cs YARG.Career/YARG.Career/Gig/GigReportRows.cs.meta YARG.Career/YARG.Career.UnitTests/GigReportRowsTests.cs Assets/Script/Career/Menus/GarageDays/GigReport.cs docs/superpowers/specs/2026-12-18-gig-report-notes-missed-design.md docs/superpowers/plans/2026-12-18-gig-report-notes-missed.md
  git commit -m "feat(career): gig report shows notes missed"
  ```

- [ ] **Step 8: Build the player**:
  `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath D:/YARG-Career/YARG -buildWindows64Player D:/YARG-Career/Build/YARG.exe -logFile D:/YARG-Career/build-missed.log`
  Expected: exit 0, "Build succeeded" / no build errors in the log. Then add a playtest-owed line to `D:\YARG-Career\NOTES.md`.
