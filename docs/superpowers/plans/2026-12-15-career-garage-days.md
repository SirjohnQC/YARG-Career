# Career "Garage Days" Theme (New Career screen) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restyle the New Career menu to the Garage Days zine/garage look with a reusable themed UI kit, changing no career logic.

**Architecture:** A code-built uGUI kit (`Assets/Script/Career/Menus/GarageDays/`) makes themed pieces (paper, tape, Polaroid, banners, selectors, stamp button) from textures and fonts in `Assets/Resources/Career/GarageDays/`, falling back to flat colours and YARG's font if an asset is missing. `CareerMenuBase` gains a small opt-in so a menu can build its own content instead of the default header/panel/list while keeping navigation, Busy/Back, status and progress. `NewCareerMenu` opts in. The one new piece of pure logic (stepping through offered options in both directions) lives in `YARG.Career` with NUnit tests.

**Tech Stack:** Unity 6000.3.5f2, C# 9, uGUI + TextMeshPro, DOTween (already in project), YARG.Career + NUnit 4 via `dotnet test`, ComfyUI (Qwen Image 2.1) for textures, Python/Pillow for post-processing.

**Spec:** `docs/superpowers/specs/2026-12-15-career-garage-days-design.md`

## Global Constraints

- Visual/UI only: no change to career rules, saves, progression, story, gameplay, or the options offered (`CareerFlow.OfferedDifficulties` Easy–Expert, `OfferedInstruments` guitar/bass).
- New code only under `Assets/Script/Career/` and `YARG.Career/`; no edits to non-career YARG files; no scene/prefab edits.
- Only `NewCareerMenu` changes look. Slots, Tier Map and Gig keep today's look and behaviour exactly.
- Canvas stays 1920×1080 reference, ScaleWithScreenSize, match width (`CareerMenus.CreateMenu`). Keep a ≥ 85 px clear band at the bottom for YARG's help bar.
- Palette (exact): charcoal `#23221E`, paper `#DCD3B8`, red `#A13B30`, brown `#87735B`, olive `#777E6A`, dark text `#292722`, input `#BFB49B`.
- Copy (exact): "YARG", "CAREER MODE", "01 / THE BEGINNING", "START A BAND.", "BAND NAME", "DIFFICULTY", "INSTRUMENT", "LET'S MAKE SOME NOISE", caption "Where it all started...".
- Fonts: Barlow Condensed ExtraBold Italic (OFL) for banners/labels/buttons, Permanent Marker (Apache-2.0) for handwriting; licence texts shipped next to the TTFs.
- Decorations never raycast (`raycastTarget = false`) and never overlap a focusable's rect.
- Animation via DOTween only, ≤ 0.3 s, no per-frame allocations; kill tweens on disable.
- Never throw out of menu building: missing asset → flat fallback + one `YargLogger.LogWarning`.
- C# 9, no records/`init`. Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Never push.
- Compile check for Unity-side tasks: `"/d/Unity/cli/bin/unity.exe" run "D:/YARG-Career/YARG" --editor-version 6000.3.5f2 --timeout 3600 --log-file <log> --no-tail`, then `grep "error CS" <log>` must be empty. Never two Unity instances on the project at once.

## Review Focus

1. **Left/Right while Busy (scan running or a dialog open):** must do nothing, like Green does today. Test in Task 4 Step 5 (code + manual).
2. **Left/Right on Band name or the Start button:** no-op, no exception, focus doesn't move. Manual check in Task 5.
3. **Mouse click on a themed field:** selects it and confirms exactly like Green (YARG menus accept mouse). Manual check in Task 5.
4. **Very long band name (CleanBandName max) at 1280×720:** stays inside the paper strip (ellipsis), doesn't push the layout. Manual check in Task 5.
5. **Re-opening New Career for another slot after Back:** fields reset to defaults (`SetSlot` clears the name), focus starts on Difficulty, no stale tweens. Manual check in Task 5.

---

### Task 1: Step through offered options in both directions

**Files:**
- Modify: `YARG.Career/YARG.Career/Progression/CareerFlow.cs`
- Modify: `Assets/Script/Career/Menus/NewCareerMenu.cs` (replace private `Next<T>` with the new helper)
- Test: `YARG.Career/YARG.Career.UnitTests/Progression/CareerFlowTests.cs`

**Interfaces:**
- Produces: `public static T CareerFlow.Step<T>(IReadOnlyList<T> options, T current, int delta)`; wraps both ways; if `current` isn't in `options`, returns `options[0]`.

- [ ] **Step 1: Write the failing tests** in `CareerFlowTests`:

```csharp
[Test]
public void Step_ForwardWrapsToFirst()
{
    Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.Expert, 1), Is.EqualTo(Difficulty.Easy));
    Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.Easy, 1), Is.EqualTo(Difficulty.Medium));
}

[Test]
public void Step_BackwardWrapsToLast()
{
    Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.Easy, -1), Is.EqualTo(Difficulty.Expert));
    Assert.That(CareerFlow.Step(CareerFlow.OfferedInstruments, Instrument.FiveFretGuitar, -1), Is.EqualTo(Instrument.FiveFretBass));
}

[Test]
public void Step_UnknownCurrent_ReturnsFirst()
{
    Assert.That(CareerFlow.Step(CareerFlow.OfferedDifficulties, Difficulty.ExpertPlus, 1), Is.EqualTo(Difficulty.Easy));
}
```

- [ ] **Step 2:** Run `dotnet test YARG.Career/YARG.Career.UnitTests --filter CareerFlowTests`. Expected: FAIL (`Step` missing).
- [ ] **Step 3:** Implement `CareerFlow.Step<T>` (modulo with `((i + delta) % n + n) % n`).
- [ ] **Step 4:** Run the full suite `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: all PASS.
- [ ] **Step 5:** In `NewCareerMenu`, delete `Next<T>` and call `CareerFlow.Step(..., 1)` in `CycleInstrument`/`CycleDifficulty`. Compile check: 0 `error CS`.
- [ ] **Step 6: Commit** `feat(career): step offered options both ways`.

---

### Task 2: Garage Days assets

**Files:**
- Create in `Assets/Resources/Career/GarageDays/` (each with a Unity `.meta` produced by the import in Step 6):
  `polaroid_garage.png`, `paper.png`, `paper_torn_edge.png`, `tape.png`, `halftone.png`, `grain.png`,
  `scribble_outline.png`, `underline.png`,
  `Fonts/BarlowCondensed-ExtraBoldItalic.ttf`, `Fonts/PermanentMarker-Regular.ttf`,
  `Fonts/OFL-BarlowCondensed.txt`, `Fonts/LICENSE-PermanentMarker.txt`
- Create: `Assets/Resources/Career/GarageDays/README.md` (source + licence + prompt of every asset)
- Scripts used for post-processing stay in the scratchpad, not the repo.

**Interfaces:**
- Produces: resource paths (no extension) `Career/GarageDays/<name>` loadable with `Resources.Load<Texture2D>` / `Resources.Load<Font>`.

- [ ] **Step 1:** Copy `D:\YARG-Career\image\Nostalgic Garage Band Rehearsal Space.png` → `polaroid_garage.png`, resized to 1024×1024 (Lanczos). Leave the original untouched.
- [ ] **Step 2:** Download the two fonts and their licence files from the `google/fonts` GitHub repo (`ofl/barlowcondensed/`, `apache/permanentmarker/`). Check the licence files say OFL 1.1 / Apache 2.0.
- [ ] **Step 3:** Generate with ComfyUI (start the local server first; `server_info` showed it stopped; Qwen Image 2.1 is in `ComfyUI-Shared/models/diffusion_models`). Targets after post-processing:

| File | Size | Content | Alpha |
|---|---|---|---|
| `paper.png` | 512², tileable | cream recycled paper grain, faint fibres, no marks | no |
| `paper_torn_edge.png` | 1024×64 | torn paper edge strip, paper colour above the tear | yes |
| `tape.png` | 256×96 | beige masking tape piece, ragged ends, slight translucency | yes |
| `halftone.png` | 256², tileable | photocopy halftone dot pattern, black on transparent | yes |
| `grain.png` | 256², tileable | photocopier speckle/noise, black on transparent | yes |
| `scribble_outline.png` | 256×128 | hand-drawn marker rectangle outline, white on transparent (tinted in code) | yes |
| `underline.png` | 512×48 | marker underline stroke, white on transparent | yes |

  Post-process with Pillow: make tileables seamless (offset + blend), key out backgrounds to alpha, push colours toward the palette, desaturate overlays. If the outline or underline won't come out clean in two tries, draw them with Pillow strokes instead (builder's call, per spec).
- [ ] **Step 4:** Write `README.md`: per asset, its source (owner-supplied / ComfyUI prompt + seed / Pillow), and the font licences.
- [ ] **Step 5: Check:** look at each PNG (Read tool) at its final size: no text, no logos, palette-coherent, alpha correct.
- [ ] **Step 6:** Run the compile check (imports the assets). Then edit the `.meta` files: textures `textureType: 8` (Sprite), `spriteMode: 1`, `alphaIsTransparency: 1`, `mipmaps` off, `wrapMode: 0` (repeat) for `paper/halftone/grain`, `1` (clamp) for the rest; `spriteBorder` (L,B,R,T) `{x: 40, y: 40, z: 40, w: 40}` on `scribble_outline.png`; fonts keep `includeFontData: 1`. Re-run the compile check: 0 `error CS`, no import errors for these files in the log.
- [ ] **Step 7: Commit** `feat(career): Garage Days art and fonts`.

---

### Task 3: The Garage Days kit and the CareerMenuBase opt-in

**Files:**
- Create: `Assets/Script/Career/Menus/GarageDays/GarageDays.cs` (palette, asset cache, factories)
- Create: `Assets/Script/Career/Menus/GarageDays/GarageControl.cs` (themed focusable)
- Create: `Assets/Script/Career/Menus/GarageDays/GarageBackdrop.cs` (background, branding, chapter tag, grain drift)
- Modify: `Assets/Script/Career/Menus/CareerMenuBase.cs`

**Interfaces:**
- Consumes: Task 2 resource paths.
- Produces (`namespace YARG.Career.Menus.GarageDays`):
  - `static class GarageDays`
    - colours: `Charcoal, Paper, Red, Brown, Olive, DarkText, Input` (`Color`, from the Global Constraints hexes)
    - `static TMP_FontAsset TitleFont`, `static TMP_FontAsset HandFont` (created once with `TMP_FontAsset.CreateFontAsset(font)`, dynamic; fall back to `CareerMenus.Font`)
    - `static Sprite Sprite(string name)` (cached; null if missing → callers use flat colour), logs one warning per missing name
    - `static RectTransform Paper(Transform parent, float tiltDegrees)`: paper sheet image (tiled `paper.png`, tinted `Paper`), torn edge on top, halftone overlay at 6% alpha
    - `static RectTransform Tape(Transform parent, float tiltDegrees)`
    - `static RectTransform Polaroid(Transform parent, Sprite photo, string caption)`: white frame (#F2EEE3), photo inset, caption in `HandFont` dark text
    - `static TextMeshProUGUI TitleBanner(Transform parent, string text)`: black rough banner, cream `TitleFont` italic text
    - `static TextMeshProUGUI SectionLabel(Transform parent, string text)`: 22 pt uppercase, `characterSpacing = 12`, brown
    - `static TextMeshProUGUI Hand(Transform parent, string text, float size, Color color)`
  - `class GarageControl : NavigatableBehaviour`
    - `Action OnConfirm, OnLeft, OnRight` (Left/Right null = not a selector)
    - `RectTransform Visual` (the part that scales/stamps), `Image Outline` (scribble outline, shown when selected)
    - `void Stamp()`: scale 1.2→1 + alpha 0→1 on `Visual`'s label over 0.15 s
    - overrides `Awake` (does **not** call base, whose `_selectedVisual` is null for code-built objects), `OnSelectionChanged` (outline on/off + scale to 1.04 over 0.12 s), `Confirm` (invokes `OnConfirm`); `OnDisable` kills its tweens and resets scale.
    - factories: `static GarageControl TextStrip(Transform parent, string label, out TextMeshProUGUI value)`, `static GarageControl ChoiceRow(Transform parent, IReadOnlyList<string> options, out Func<int, bool> setSelected)` (one irregular label per option, charcoal; selected red; each label slightly rotated ±1.5°), `static GarageControl ArrowSelector(Transform parent, out TextMeshProUGUI value)` (dark strip, cream text, ◀ ▶), `static GarageControl StampButton(Transform parent, string text)` (angular red button, cream `TitleFont`).
  - `class GarageBackdrop : MonoBehaviour` — `static GarageBackdrop Create(Transform parent, string chapter)`: full-screen charcoal + grain + halftone, "YARG"/"CAREER MODE" top-left, chapter tag top-right; grain UV drift ≤ 0.01/s in `Update` (no allocations).
  - `CareerMenuBase` additions:
    - `protected virtual void BuildContent(string title)`: default = today's header/panel/list/status/progress/details code, moved verbatim out of `BuildLayout`. `BuildLayout` keeps the group wiring then calls `BuildContent`.
    - `protected NavigationGroup Group { get; }`
    - `protected void UseStatusViews(TextMeshProUGUI status, RectTransform progressRoot, RectTransform progressFill, TextMeshProUGUI details)`: themed menus hand in their own widgets; `SetStatus`, `SetProgress`, `Update` and details then use them.
    - `protected void AddNavigatable(NavigatableBehaviour item, string details)`: adds to the group and the details map. `AddRow` uses it.
    - `protected void SetDetails(NavigatableBehaviour item, string details)`: updates the map; refreshes the shown details if `item` is selected.
    - `ClearRows` skips list children when `_list` is null.

- [ ] **Step 1:** Refactor `CareerMenuBase` as above with no behaviour change for the other menus. Compile check: 0 `error CS`.
- [ ] **Step 2:** Write `GarageDays.cs`, `GarageControl.cs`, `GarageBackdrop.cs`. Every factory works with all sprites null (flat colours, YARG font).
- [ ] **Step 3:** Compile check: 0 `error CS`.
- [ ] **Step 4:** Self-review against the Global Constraints: raycast off on decorations, no `new` in `Update`, tweens killed in `OnDisable`, no throw on missing assets.
- [ ] **Step 5: Commit** `feat(career): Garage Days UI kit`.

*(The spec's "kit fallback" edit-mode test is replaced by code review plus the Task 5 manual check: YARG has no Unity test assembly, and adding one is out of scope.)*

---

### Task 4: Restyle NewCareerMenu

**Files:**
- Modify: `Assets/Script/Career/Menus/NewCareerMenu.cs`

**Interfaces:**
- Consumes: Task 1 `CareerFlow.Step`; Task 3 kit and `CareerMenuBase` additions.

Layout (1920×1080 reference, from the spec sketch): backdrop full screen; paper panel anchored left, x 60→1130, y 175→900, tilt −1.5°, a second sheet behind at +1°; title banner across the panel top; fields stacked in order **Band name → Difficulty → Instrument**, each with a `SectionLabel`; handwritten note line (details) and ink progress bar inside the panel bottom; `StampButton` "LET'S MAKE SOME NOISE" bottom-left at x 60→700, y 95→165; Polaroid right, x 1230→1840, y 220→930, tilt +3°, tape on its top edge, caption below the photo. All copy exactly as in Global Constraints.

- [ ] **Step 1:** Override `BuildContent` to build the layout once with the kit; register the four controls via `AddNavigatable` in visual order (Band 0, Difficulty 1, Instrument 2, Start 3); hand the note text and ink bar to `UseStatusViews`.
- [ ] **Step 2:** Replace `Refresh` with an update-in-place: set band text, difficulty selection, instrument text and each control's details via `SetDetails` (same detail strings as today, including the player line); no rebuilds. `OnShown` resets to slot defaults and selects index 1 (Difficulty). Update the row-index constants.
- [ ] **Step 3:** Wire actions: Band → `EditName()`; Difficulty/Instrument `OnConfirm` → `Step(+1)`, `OnLeft`/`OnRight` → `Step(-1/+1)`; each change calls `Stamp()` on the control and nudges the paper panel (rotate +0.5° and back, 0.25 s); Start → stamp punch then `Create()`.
- [ ] **Step 4:** Override `BuildScheme`: base entries plus `new Entry(MenuAction.Left, "Menu.Common.Previous", ...)` and `new Entry(MenuAction.Right, "Menu.Common.Next", ...)`, each calling the selected `GarageControl`'s `OnLeft`/`OnRight` if non-null.
- [ ] **Step 5:** Left/Right handlers return early when `Busy` (Review Focus 1). Green already goes through `NavigatableBehaviour.Confirm` → `OnConfirm`; guard `OnConfirm` handlers with `if (Busy) return;` exactly as `AddRow` does.
- [ ] **Step 6:** Compile check: 0 `error CS`. Run `dotnet test YARG.Career/YARG.Career.UnitTests`: all PASS.
- [ ] **Step 7: Commit** `feat(career): Garage Days New Career screen`.

---

### Task 5: Build and check with the owner

**Files:** none (fixes found here go back to the owning task's files)

- [ ] **Step 1:** Back up `D:\YARG-Career\Build\Play Career.bat`. Close any Unity instance. Build: `"D:/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -buildWindows64Player "D:/YARG-Career/Build/YARG.exe" -logFile <log>`. Expected: log ends with a successful build, `Play Career.bat` still present.
- [ ] **Step 2:** Owner launches `Play Career.bat`, opens Career → empty slot. Checklist (owner + screenshots at 1920×1080 and 1280×720):
  - layout matches the spec sketch; text readable; nothing overlaps the help bar
  - keyboard and guitar: Up/Down reach all four fields; Left/Right change Difficulty/Instrument; Left/Right on Band/Start do nothing
  - Green on Band opens the name dialog; long name stays in the strip
  - mouse click selects and confirms a field
  - Start scores the library with the ink bar; Back cancels the scan; career is created and the intro story shows
  - Back to slots, open New Career on another slot: defaults restored, focus on Difficulty
  - Slots, Tour and Gig screens look and behave as before
- [ ] **Step 3:** Fix what the owner reports, commit each fix as `fix(career): ...`, rebuild, re-check.
- [ ] **Step 4:** Update the memory note and ledger with the outcome.
