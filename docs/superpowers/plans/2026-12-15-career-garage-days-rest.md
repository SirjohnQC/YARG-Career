# Career "Garage Days" — Slots, Tour Road Map, Setlist and Story Pop-up — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give the remaining career screens (Slots, Tour, Setlist) and the career dialogs the Garage Days look, with the Tour as a hand-drawn road map and a Polaroid per venue, changing no career logic.

**Architecture:** Every career menu overrides `CareerMenuBase.BuildContent` (the opt-in shipped with New Career) and builds from the `GarageDays` kit, which grows new pieces (stars, sticky note, stamp, index card, setlist row, venue photo, route line, dialog skin). The road map's curve and pin spacing are pure math in `YARG.Career` (`TourRoute`) with NUnit tests. The story pop-up keeps YARG's `MessageDialog` and re-skins each instance when it opens.

**Tech Stack:** Unity 6000.3.5f2, C# 9, uGUI + TextMeshPro, DOTween, YARG.Career + NUnit via `dotnet test`, Python/Pillow for procedural textures.

**Spec:** `docs/superpowers/specs/2026-12-15-career-garage-days-rest-design.md` (builds on `2026-12-15-career-garage-days-design.md`).

## Global Constraints

- Visual/UI only: no change to career rules, saves (no new fields), progression, story text/prompts, gameplay, unlock rules, or the actions each screen offers.
- New code only under `Assets/Script/Career/` and `YARG.Career/`; no edits to non-career YARG files; no scene/prefab edits. YARG's own dialogs outside career flows must look unchanged.
- Canvas stays 1920×1080 reference (`CareerMenus.CreateMenu`); keep a ≥ 85 px clear band at the bottom for YARG's help bar.
- Palette: the `GarageDays` colours only (charcoal `#23221E`, paper `#DCD3B8`, red `#A13B30`, brown `#87735B`, olive `#777E6A`, dark text `#292722`, input `#BFB49B`, plus kit `PhotoWhite`/`Ink`).
- Chapter tags (exact): Slots `00 / THE LINEUP`, Tour `02 / THE ROAD`, Setlist `03 / THE SETLIST`, with the number in red like New Career.
- Venue photos: `Assets/Resources/Career/GarageDays/Venues/venue_<n>.png`, n = 1-based tier index; missing → fallback Polaroid face, one warning per file.
- Fonts: OFL or Apache-2.0 only, licence text next to the TTF; README records every asset's source.
- Decorations `raycastTarget = false`; never overlap a focusable's rect.
- Animation via DOTween, ≤ 0.8 s (route draw) / ≤ 0.3 s (everything else), killed on disable; no per-frame allocations.
- Never throw out of menu building or dialog skinning (catch → log once → leave YARG's default look).
- C# 9, no records/`init`. Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Never push.
- Unity compile check: `"/d/Unity/cli/bin/unity.exe" run "D:/YARG-Career/YARG" --editor-version 6000.3.5f2 --timeout 3600 --log-file <log> --no-tail`, then `grep "error CS" <log>` empty. Never two Unity instances on the project.
- Pure tests: `dotnet test YARG.Career/YARG.Career.UnitTests` (140 today) must stay green.

## Review Focus

1. **Story choice semantics after re-skin:** Back/dismiss still returns `-1`, the first button is still selected first, "Play encore"/"Later" map to 0/1, cancellation (menu closed mid-beat) still closes the dialog. Code review + manual in Task 8.
2. **Tier count other than 8 (1, 2, 12 tiers in the JSON):** pins stay on the sheet, don't overlap the Polaroid, labels don't collide badly. `TourRoute` tests cover the math (Task 1); manual check by editing the JSON in the build in Task 8.
3. **Left/Right on the map and slots while Busy (Locked message open, delete confirm open):** does nothing. Guarded in Tasks 4/6; manual in Task 8.
4. **Long story beat (900+ chars) with a photo at 1280×720:** text stays inside the page (auto-size), buttons visible. Manual in Task 8.
5. **Setlist with more songs than fit (≥ 9 rows incl. encore):** selected row stays visible while navigating. ScrollRect follow in Task 5; manual in Task 8.

---

### Task 1: Tour route math

**Files:**
- Create: `YARG.Career/YARG.Career/Progression/TourRoute.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/TourRouteTests.cs`

**Interfaces:**
- Produces: `public static class TourRoute` with
  - `public static (float X, float Y) PointAt(float t)` — t in [0,1] by arc length along a fixed smooth curve (Catmull-Rom through ~7 fixed control points zig-zagging from bottom-left (≈0.06,0.08) to top-right (≈0.94,0.90)); coordinates in 0..1, **y up**; t clamped.
  - `public static (float X, float Y)[] Points(int count)` — count ≤ 0 → empty; 1 → `[PointAt(0)]`; else `PointAt(i/(count-1))`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void PointAt_EndsAreStartAndEnd()
{ var a = TourRoute.PointAt(0); var b = TourRoute.PointAt(1);
  Assert.That(a.X, Is.LessThan(0.2f)); Assert.That(a.Y, Is.LessThan(0.2f));
  Assert.That(b.X, Is.GreaterThan(0.8f)); Assert.That(b.Y, Is.GreaterThan(0.8f)); }

[Test] public void PointAt_StaysInsideUnitSquare()
{ for (int i = 0; i <= 200; i++) { var p = TourRoute.PointAt(i / 200f);
  Assert.That(p.X, Is.InRange(0f, 1f)); Assert.That(p.Y, Is.InRange(0f, 1f)); } }

[Test] public void Points_CountZeroOneTwo()
{ Assert.That(TourRoute.Points(0), Is.Empty);
  Assert.That(TourRoute.Points(1), Is.EqualTo(new[] { TourRoute.PointAt(0) }));
  Assert.That(TourRoute.Points(2), Is.EqualTo(new[] { TourRoute.PointAt(0), TourRoute.PointAt(1) })); }

[Test] public void Points_EightAreEvenlySpacedAlongTheRoad()
{ // arc length between consecutive pins, measured on a dense polyline, within 5% of each other
  ... sample PointAt at 2000 steps, accumulate length between pin parameters i/7 ...
  Assert.That(max / min, Is.LessThan(1.05f)); }

[Test] public void Points_TwelveDontCrowd()
{ var p = TourRoute.Points(12);
  for (int i = 1; i < p.Length; i++) Assert.That(Dist(p[i - 1], p[i]), Is.GreaterThan(0.06f)); }
```

- [ ] **Step 2:** `dotnet test YARG.Career/YARG.Career.UnitTests --filter TourRouteTests`. Expected: FAIL (compile: `TourRoute` missing).
- [ ] **Step 3:** Implement `TourRoute`: Catmull-Rom (centripetal or uniform) over the control points; build a static arc-length lookup table (~512 samples) once; `PointAt` inverts it by binary search + lerp.
- [ ] **Step 4:** Full suite `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: all PASS (145).
- [ ] **Step 5: Commit** `feat(career): tour road route math`.

---

### Task 2: Assets — textures, typewriter font, venue folder

**Files:**
- Create: `YARG.Career/tools/make_garage_textures.py` (move the scratchpad generator into the repo, extended)
- Create in `Assets/Resources/Career/GarageDays/`: `map_paper.png` (512, tileable paper with faint printed-map grid/roads), `marker_stroke.png` (horizontal red-marker stroke, white on alpha, 256×32, rough edges), `dash_stroke.png` (pencil dash, white on alpha, 128×16, wrap repeat), `star.png` (hand-inked star, white on alpha, 64), `pin.png` (push-pin, 64), `sticky_note.png` (yellowed note with curl shadow, 512), `stain.png` (coffee ring, white on alpha, 256)
- Create: `Assets/Resources/Career/GarageDays/Fonts/SpecialElite-Regular.ttf` + `LICENSE-SpecialElite.txt` (Apache-2.0, from github.com/google/fonts `apache/specialelite`)
- Create: `Assets/Resources/Career/GarageDays/Venues/venue_1.png` (copy of `polaroid_garage.png`)
- Modify: `Assets/Resources/Career/GarageDays/README.md`
- `.meta` for each: textureType 8, spriteMode 1, alphaIsTransparency 1, mipmaps off, spriteMeshType 0; wrap repeat for map_paper/dash_stroke, clamp for the rest.

- [ ] **Step 1:** Copy the generator into the repo; add functions for the seven new textures (palette-exact where coloured; overlays white-on-alpha so code tints them). Run it: `python YARG.Career/tools/make_garage_textures.py Assets/Resources/Career/GarageDays`. Expected: files written; existing textures regenerate byte-identical or visually unchanged (seeded rng — new textures use their own rng so the old ones don't shift).
- [ ] **Step 2:** Look at each new PNG (Read tool). Expected: map paper tiles without seams, strokes readable at 1×, star/pin crisp.
- [ ] **Step 3:** Download Special Elite TTF and licence; add venue_1; update README.
- [ ] **Step 4:** Unity import (compile check), then set the `.meta` fields; compile check again. Expected: 0 `error CS`; every new `.meta` shows `textureType: 8`, `spriteMode: 1`.
- [ ] **Step 5: Commit** `feat(career): road map, setlist and story art`.

---

### Task 3: Kit additions

**Files:**
- Modify: `Assets/Script/Career/Menus/GarageDays/GarageDays.cs`
- Modify: `Assets/Script/Career/Menus/GarageDays/GarageControl.cs`
- Create: `Assets/Script/Career/Menus/GarageDays/RouteLine.cs`
- Create: `Assets/Script/Career/Menus/GarageDays/DialogSkin.cs`

**Interfaces:**
- Consumes: Task 1 `TourRoute`; Task 2 sprite names `map_paper`, `marker_stroke`, `dash_stroke`, `star`, `pin`, `sticky_note`, `stain`, font `SpecialElite-Regular`, `Venues/venue_<n>`.
- Produces (all static on `GarageDays` unless noted):
  - `TMP_FontAsset TypeFont` (lazy, fallback `CareerMenus.Font`)
  - `Sprite VenuePhoto(int tierIndex)` — 0-based index → `Venues/venue_{index+1}`; null if missing (warn once)
  - `RectTransform Polaroid(Transform parent, Sprite photo, string caption)` — **null photo now allowed**: charcoal "film" face with the caption scrawled large in `HandFont`
  - `RectTransform Stars(Transform parent, int count, int max, float size)` — `max` star images, filled ones red, empty ones brown at 35 %
  - `RectTransform StickyNote(Transform parent, float tilt, out TextMeshProUGUI text)` — handwriting, dark text, auto-size 20–30
  - `TextMeshProUGUI Stamp(Transform parent, string text, float tilt)` — red rubber-stamp text in `TitleFont` inside a red outline, 0.85 alpha
  - `RectTransform MapSheet(Transform parent, float tilt)` — `map_paper` tiled, torn top, tape on two corners
  - `GarageControl.IndexCard(Transform parent, string name, out TextMeshProUGUI title, out TextMeshProUGUI body, out RectTransform thumb)`
  - `GarageControl.SetlistRow(Transform parent, string name, out TextMeshProUGUI label, out RectTransform starsSlot)`
  - `GarageControl.Pin(Transform parent, string name, Sprite photo, string label, out RectTransform badge)` — small Polaroid thumbnail (fallback face when null) + marker label; `badge` holds stars or the LOCKED stamp
  - `class RouteLine : MonoBehaviour` — `static RouteLine Create(RectTransform area, int segmentsPerPin, int pinCount)`; draws the curve as rotated `marker_stroke` (solid) and `dash_stroke` (ahead) segment images from `TourRoute.PointAt`; `float Reach { get; set; }` in [0,1] = how far the solid red goes (segments past it show dashed); `Tween DrawTo(float reach, float seconds)`; positions convert 0..1 y-up into the area's rect
  - `static class DialogSkin` — `void Apply(MessageDialog dialog, Sprite photo, bool story)`: hides the dialog's own panel graphics (every `Image` under the dialog that isn't inside a `ColoredButton`, alpha → 0), inserts a tilted paper page (`PaperSheet`) behind the content, title → `TitleFont` red banner style, message → `TypeFont` ink, left-aligned, `enableAutoSizing` 20–30, buttons → first red, others brown, label font `TitleFont`; when `photo` is non-null or `story`, adds `Polaroid` (photo or fallback) top-right and narrows the message rect so they don't overlap. Wrapped in try/catch → log once, leave the dialog as it was.
  - `void DialogSkin.Waiting(MessageDialog dialog)` — message in `HandFont` with a DOTween dot cycle; `void DialogSkin.StopWaiting(MessageDialog dialog)`

- [ ] **Step 1:** Implement the statics and `RouteLine` per the interfaces (pattern: same as existing kit pieces — `Img`/`Text`/`At`, `raycastTarget = false` on decoration).
- [ ] **Step 2:** Implement `DialogSkin`; read the MessageDialog prefab hierarchy first (`Assets/Prefabs/...` found via grep for the prefab referenced by `DialogManager._messagePrefab`) and record in the ledger which objects the skin hides/restyles.
- [ ] **Step 3:** Compile check. Expected: 0 `error CS`. Suite still 145.
- [ ] **Step 4: Commit** `feat(career): Garage Days kit — stars, notes, stamps, pins, route, dialog skin`.

---

### Task 4: Tour road map (TierMapMenu)

**Files:**
- Modify: `Assets/Script/Career/Menus/TierMapMenu.cs`

**Interfaces:**
- Consumes: Task 3 `MapSheet`, `Pin`, `RouteLine`, `Polaroid`, `StickyNote`, `Stars`, `Stamp`, `VenuePhoto`; base `AddNavigatable`, `SetDetails`, `UseStatusViews`, `Group`.

- [ ] **Step 1:** Override `BuildContent`: `GarageBackdrop.Create(transform, "<color=#A13B30>02</color> / THE ROAD")`; `MapSheet` at ≈(60,170,1180,760), tilt −0.8; inner route area; big `Polaroid` (rebuilt photo on selection) at ≈(1300,190,560,640), tilt 2.5, with tape; `StickyNote` at ≈(1320,820,420,150) tilt −3; handwritten status at ≈(70,940,900,40); `UseStatusViews(status, null, null, null)` (details go to the sticky note via `SetDetails`/`SelectionChanged`).
- [ ] **Step 2:** `OnShown`: rebuild pins every open (tier count may differ per save): clear old pins + route, `RouteLine.Create(area, 12, n)`, one `Pin` per tier at `TourRoute.Points(n)[i]`, label placed below or above the pin alternately to avoid collisions; badge = `Stars(TierStars)` if unlocked, `Stamp("LOCKED")` + 45 % alpha if locked; "you are here" red scribble + ✕ on `CurrentTierIndex` (DOPunchRotation 3°, 0.3 s). `OnConfirm` = existing `OpenTier(i)` / `Locked()`; `OnLeft`/`OnRight` = `Group.SelectAt(i∓1)` clamped, guarded by `Busy`. Add Left/Right scheme entries exactly as `NewCareerMenu.BuildScheme` does. Select `_selected` or current tier, as today.
- [ ] **Step 3:** Route draw: static `Dictionary<(int Slot, DateTime CreatedAt), int>` last-seen current tier; reach = `CurrentTierIndex/(n-1)` (1 when n ≤ 1); if last-seen exists and is lower, set reach to the old value and `DrawTo(new, 0.8f)`; store new value. Kill the tween on disable.
- [ ] **Step 4:** Selection change → big Polaroid photo/caption + sticky note text (same strings as today's details, without `<b>` header since the caption shows the name).
- [ ] **Step 5:** Compile check: 0 `error CS`.
- [ ] **Step 6: Commit** `feat(career): tour road map`.

---

### Task 5: Setlist (TierMenu)

**Files:**
- Modify: `Assets/Script/Career/Menus/TierMenu.cs`

- [ ] **Step 1:** Override `BuildContent`: backdrop `03 / THE SETLIST`; `PaperSheet` ≈(60,170,1150,760) tilt 1; `TitleBanner` (venue name, set in `Render`); a `ScrollRect` viewport ≈(70,140 inside the sheet, 1000×520) with a vertical content rect for rows; `InkProgress` + red status under it, passed to `UseStatusViews`; venue `Polaroid` ≈(1300,190,560,600) tilt −2; `StickyNote` for song details ≈(1320,800,440,170).
- [ ] **Step 2:** `Render(select)` keeps its logic and order; rows become `SetlistRow` (`"{n}. TITLE — Artist"`, `Stars(BestStars,5)` when passed); a dashed separator before the encore row; locked encore gets `Stamp("LOCKED")` and dims. Same `Play`/`EncoreLocked` actions via `OnConfirm`; `SetDetails` strings unchanged minus the bold title line. Polaroid = `VenuePhoto(_tier)`, caption tier name.
- [ ] **Step 3:** On selection change, scroll so the selected row is inside the viewport (compute from row rect; no per-frame work).
- [ ] **Step 4:** Compile check: 0 `error CS`.
- [ ] **Step 5: Commit** `feat(career): setlist screen`.

---

### Task 6: Slots (CareerSlotsMenu)

**Files:**
- Modify: `Assets/Script/Career/Menus/CareerSlotsMenu.cs`

- [ ] **Step 1:** Override `BuildContent`: backdrop `00 / THE LINEUP`; `TitleBanner` "PICK YOUR BAND." ≈(60,170); three `IndexCard`s ≈ 520×560 at x = 80, 700, 1320, y = 300, tilts −2/1/−1, tape on each; handwritten status line ≈(80,900); hint scrawl "Yellow: delete" near the bottom-left.
- [ ] **Step 2:** `Refresh` keeps its logic; per state fill the card: Empty → title "EMPTY", body "start a band here" (olive); Ok → band name (marker), `Instrument · Difficulty`, `Venue N of M: Name`, one `star` icon + `{TotalStars}` in marker, thumb = `VenuePhoto(CurrentTierIndex)` small Polaroid; Damaged → `stain` overlay + `Stamp("DAMAGED")`. `OnConfirm` = existing `NewCareer`/`Open`/`Damaged`; `OnLeft`/`OnRight` step cards (guarded). No `SetDetails` text: the card itself shows everything (details = null). Left/Right scheme entries alongside the Yellow delete entry.
- [ ] **Step 3:** Compile check: 0 `error CS`.
- [ ] **Step 4: Commit** `feat(career): slots as index cards`.

---

### Task 7: Story pop-up and career messages

**Files:**
- Modify: `Assets/Script/Career/Menus/StoryPanel.cs`

- [ ] **Step 1:** `TellAsync`: after `ShowMessage`, `DialogSkin.Apply(dialog, GarageDays.VenuePhoto(tierIndex), story: true)` and `DialogSkin.Waiting(dialog)`; when text arrives `DialogSkin.StopWaiting(dialog)`, set text; remove the `text.Length > 700` font rule (auto-size replaces it). Caption for the photo = `save.Tiers[tierIndex].Name` when in range.
- [ ] **Step 2:** `CareerDialogs.MessageAsync` and `ChoiceAsync` apply `DialogSkin.Apply(dialog, null, story: false)`. `AddChoices` re-applies button styling after creating buttons (call a `DialogSkin.StyleButtons(dialog)` helper). `TextAsync` (rename dialog): skin only if the generic `Apply` works on it without touching the input field; otherwise leave it and ledger the ruling.
- [ ] **Step 3:** Compile check: 0 `error CS`; suite green.
- [ ] **Step 4: Commit** `feat(career): zine-page story and career dialogs`.

---

### Task 8: Venue photos, build and owner check

**Files:**
- Create: `Assets/Resources/Career/GarageDays/Venues/venue_2.png` … `venue_8.png` (+ `.meta`), when the owner has dropped them in `D:\YARG-Career\image\` as `venue_<n>_<name>.png`

- [ ] **Step 1:** For each owner photo present: resize to 1024 square (Pillow, centre-crop), save as `venue_<n>.png`, meta as Task 2; record source in README. Missing ones are fine (fallback face). Commit `feat(career): venue photos` if any.
- [ ] **Step 2:** Windows player build (`"/d/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -buildWindows64Player "D:/YARG-Career/Build/YARG.exe" -logFile <log>`). Expected: "Build Finished, Result: Success."; `Play Career.bat` still present.
- [ ] **Step 3:** Owner playtest checklist: Slots (cards, Left/Right, Yellow delete + confirm skin, damaged card if reproducible); Tour (pins, locked stamps, you-are-here, Left/Right/Up/Down/mouse, locked message skin, Polaroid + note update); Setlist (rows, stars, encore lock, scrolling with many songs, refresh progress + Back); story beats (waiting scrawl, long beat at 1280×720, Play encore/Later, Back = dismiss); route draws after finishing a tier; 1920×1080 and 1280×720.
- [ ] **Step 4:** Fix what the owner reports (`fix(career): …`), rebuild, re-check. Update memory note and ledger.
