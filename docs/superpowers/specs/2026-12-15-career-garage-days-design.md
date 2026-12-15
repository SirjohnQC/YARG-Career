# Career menus: "Garage Days" visual theme (New Career screen first)

Date: 2026-12-15 · Branch: `career` (local only) · Status: approved for planning

## Intent

The career mode works but looks like a settings page. The owner wants the New Career screen to feel like
the first page of a band's story: a 2000s punk-zine / garage-band flyer look, in the spirit of the
GH2/GH3 menus but with its own identity. It's a visual and layout overhaul only. The pieces are built
reusable so the Slots, Tour (tier map) and Gig screens can get the same theme later.

The owner's full brief (layout, palette, components, textures, animation, constraints) is the source of
truth for look and feel. This document records how it maps onto the code and the calls made.

## Goals

- Restyle `NewCareerMenu` to the Garage Days layout (below).
- A reusable `GarageDays` kit of themed UI pieces that any `CareerMenuBase` menu can use.
- Generated art (Polaroid photo, paper/tape/halftone textures) and two free fonts, shipped in the repo.
- Light animation: focus scale, paper wobble on change, ink-stamp on select, optional ambient grain.

## Non-goals

- Restyling Slots, Tier Map and Gig screens (later; the kit must make that easy).
- Any change to career logic, saves, progression, gameplay, story or the options offered.

## Anti-goals (a failure even if it "works")

- Breaking controller, keyboard or guitar navigation, or the Busy/Back rules (scan cancel, dialogs).
- Decoration that covers or crowds interactive elements, or text that's hard to read at 1280×720.
- A heavy screen: no per-frame allocations, no big shaders; textures modest in size.
- Changing how YARG's own (non-career) menus look.

## Constraints

- Career menus are built in code at runtime (`CareerMenus.Build` → `CareerMenuBase.BuildLayout`); no scene
  or prefab edits. The theme stays in code plus asset files.
- Canvas is 1920×1080 reference, `ScaleWithScreenSize`, match width (existing `CreateMenu`); keep it.
- YARG's global help bar (button hints, Back) sits along the bottom (~75 px); the career screen keeps it.
  That bar is the brief's "bottom-right existing back and navigation controls".
- Navigation goes through YARG's `Navigator` / `NavigationGroup` / `NavigationScheme`.
  `NavigatableBehaviour.Awake` uses its serialized `_selectedVisual`; a code-built subclass must set it.
- Licensing: the project is LGPL-3.0. Fonts must be OFL or Apache-2.0; generated art is ours.
- DOTween is already in the project (used for animation).

## Approaches considered

1. **Code-built reusable kit (chosen).** A `GarageDays` static factory + a themed navigatable component,
   assets loaded from `Resources`. Matches how the career menus are already made, keeps YARG's navigation.
2. Hand-built prefab in the Unity editor. Breaks from the code-built pattern of the other three career
   menus and is harder to keep consistent across them.
3. UI Toolkit. Would mean abandoning YARG's uGUI navigation stack, which is the main constraint.

Art source: generated locally with ComfyUI (Qwen Image 2.1, RTX 5070 Ti) — owner's choice over
code-only shapes or owner-supplied art.

## Screen layout (1920×1080 reference)

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ YARG                                                     01 / THE BEGINNING  │
│ CAREER MODE                                                                  │
│  ┌──────────────────────────────────────┐ ░tape░                             │
│  │█ START A BAND. ██████████████        │  ┌───────────────────────┐         │
│  │  BAND NAME                           │  │                       │         │
│  │  [ The Garage Kids______ ]  (red ~~) │  │   garage rehearsal    │         │
│  │  DIFFICULTY                          │  │   room photo          │         │
│  │  [EASY][MEDIUM][HARD][▣EXPERT]       │  │                       │         │
│  │  INSTRUMENT                          │  │                       │         │
│  │  [ ◀   LEAD GUITAR   ▶ ]             │  └───────────────────────┘         │
│  │  ✎ note: help text / player line     │   "Where it all started..."        │
│  └──────────────────────────────────────┘ (paper, ~3° tilt, layered sheets)  │
│  ▛ LET'S MAKE SOME NOISE ▟                                                   │
│ ─ YARG help bar (Back, hints) ───────────────────────────────────────────── │
└──────────────────────────────────────────────────────────────────────────────┘
```

- Left ~60%: the paper panel (two stacked sheets, the top one slightly crooked, torn edges).
- Right ~40%: Polaroid (white frame, photo, handwritten caption), tilted, held with masking tape.
- Top-left branding, top-right chapter tag: decorative, not interactive.
- Big red button bottom-left, above the help bar.
- The current header bar clone and grey profile-list panel are not used on this screen.

## Fields and navigation (same options, same actions)

Visual and navigation order, top to bottom: **Band name → Difficulty → Instrument → LET'S MAKE SOME NOISE**.
Initial focus: Difficulty. *(My call: the band name isn't first-focused so mashing Green doesn't
open the text dialog, which was the reason for the old order; Difficulty comes before Instrument
because the brief lists it first.)*

| Field | Look | Input |
|---|---|---|
| Band name | aged-paper strip (#BFB49B), handwritten red underline | Green → existing `CareerDialogs.TextAsync` |
| Difficulty | row of irregular labels, one per offered difficulty; charcoal, selected = faded red | Green cycles (as today); **Left/Right step** (new) |
| Instrument | dark strip, cream text, ◀ ▶ arrows | Green cycles; **Left/Right step** (new) |
| Start | big angular faded-red button "LET'S MAKE SOME NOISE" | Green → existing `Create()` |

Left/Right are added to this menu's `NavigationScheme` and act on the focused selector only (no-op
elsewhere). Up/Down, Green, Red (Back) unchanged; guitar strum/frets map through the existing menu bindings.

The help/detail text per field (today's right-hand details, incl. "Player: …" / no-player warning) moves to
a small handwritten "note" line at the bottom of the paper panel. The scan status and progress bar
("Scoring your library…") also live on the panel, drawn as an ink bar. All dialogs and Busy behaviour stay
exactly as today.

## The `GarageDays` kit (reusable)

In `Assets/Script/Career/Menus/GarageDays/`:

- `GarageDays` (static): palette constants, font/texture loading (cached, null-safe), and factories:
  `Paper(parent, tilt)`, `Tape(parent)`, `Polaroid(parent, sprite, caption)`, `TitleBanner(parent, text)`,
  `SectionLabel(parent, text)`, `TextStrip(...)`, `ChoiceRow(...)`, `ArrowSelector(...)`, `StampButton(...)`,
  `Note(parent)`, `InkProgress(parent)`.
- `GarageControl : NavigatableBehaviour`: the themed focusable; sets its own `_selectedVisual`
  (hand-drawn outline), plays focus scale and stamp animation, exposes Confirm/Left/Right callbacks.
- `GarageBackdrop`: background charcoal + grain + halftone, branding and chapter tag. Optional slow grain
  drift (one UV offset per frame, no allocations).
- `CareerMenuBase` gets a way for a subclass to opt into a themed layout instead of the default
  header/panel/list, without changing the other three menus' behaviour. `NewCareerMenu` opts in.

Fallback: if a texture or font fails to load, the kit uses flat palette colours and YARG's font, so the
screen still works (same never-throw spirit as `CareerMenus.Build`).

## Palette

Charcoal #23221E · Paper #DCD3B8 · Red #A13B30 · Brown #87735B · Olive #777E6A · Dark text #292722 ·
Input #BFB49B.

## Assets

Folder: `Assets/Resources/Career/GarageDays/` (decorative assets separate from scripts).

- Supplied by the owner (generated in Nano Banana / Imagen from a prompt Claude wrote; owner's choice):
  - `polaroid_garage.png` — garage rehearsal room, square, photo only (the kit draws the Polaroid frame);
    downscaled to ~1024² on import. The builder uses a flat placeholder until it arrives.
- Generated (ComfyUI, Qwen Image 2.1), post-processed to size and to the palette:
  - `paper.png` — tileable cream paper grain, `paper_torn_edge.png` — torn edge strip (alpha).
  - `tape.png` — masking-tape piece (alpha), `halftone.png` and `grain.png` — tileable overlays.
  - `scribble_outline.png` — hand-drawn rectangle outline for focus (9-sliced), `underline.png` — red marker stroke.
  Hand-drawn strokes (outline, underline) may instead be drawn procedurally if generation looks wrong — builder's call.
- Fonts (TMP font assets built from TTF): **Barlow Condensed ExtraBold Italic** (OFL; matches YARG's Barlow)
  for title/labels/buttons, **Permanent Marker** (Apache-2.0) for handwriting. Licence files go alongside.

## Animation (DOTween, short and cheap)

- Focus: scale to ~1.04 over 0.12 s, outline appears.
- Selection change on a selector: paper panel nudges ~0.5° and settles (0.25 s); new value stamps in
  (scale 1.2→1, alpha 0→1, 0.15 s).
- Start pressed: button stamp punch before `Create()` runs (doesn't delay the action noticeably).
- Grain: optional, very slow drift.

## Verification

- Edit-mode tests for the pure bits (Left/Right stepping wraps over the offered lists; kit fallback when
  assets are missing).
- Build with the Unity CLI, run `Play Career.bat`, check 1920×1080 and 1280×720 with keyboard and a
  controller: every field reachable, Back still cancels a scan, dialogs still work, career still creates.
- Screenshots to the owner for sign-off.

## Left to the builder

Exact pixel positions and sizes, tilt angles, generation prompts and post-processing, how the
`CareerMenuBase` opt-in is shaped, and test structure — within the above.
