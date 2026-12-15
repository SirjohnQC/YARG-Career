# Career menus: "Garage Days" for Slots, Tour road map, Setlist and the story pop-up

Date: 2026-12-15 · Branch: `career` (local only, never pushed) · Status: draft for owner approval
Builds on: `2026-12-15-career-garage-days-design.md` (New Career screen + the `GarageDays` kit, shipped).

## Intent

The owner playtested the restyled New Career screen ("looks really good actually") and wants the rest of
the career to match: the Slots screen, the Tour (tier map), the Tier (setlist) screen and the story
pop-up, which today is YARG's plain dark dialog with centred text. The owner also asked for a **road
map**: the Tour screen should show the band's path from the small local venue up to the big stages, so
progress reads at a glance. Venue photos make each tier, and each story beat, less "plain text".

Same rule as before: visual and layout only. Career logic, saves, progression and gameplay don't change.

## Goals

- Restyle `CareerSlotsMenu`, `TierMapMenu`, `TierMenu` and the story/message dialogs to Garage Days.
- Turn the tier map into a hand-drawn **tour road map** (below).
- One Polaroid photo per venue (tier), shown on the map, the setlist screen and in that tier's story beats.
- Grow the `GarageDays` kit with the new reusable pieces (stars, sticky note, stamp, venue photo, route).
- Side effect: the cloned YARG header with its stray **ADD BOT / ADD PROFILE** buttons goes away.

## Non-goals

- Any change to career logic, story text or prompts, saves, unlock rules or the options offered.
- Restyling YARG's own (non-career) menus or dialogs. The in-game (gig) HUD stays YARG's.
- New save fields. Anything the screens need to remember lives in memory only.

## Anti-goals

- Breaking controller / keyboard / guitar / mouse navigation, Busy rules, Back-cancels-scan, or the
  story pop-up's choice semantics (`-1` = dismissed, never the first choice).
- Story text that is hard to read (long beats run to ~700+ characters).
- A screen that depends on the photos existing: every photo has a drawn fallback.
- Per-frame allocations or heavy shaders.

## Constraints (unchanged from the first spec)

Menus built in code (`BuildContent` override), 1920×1080 reference canvas, YARG help bar along the
bottom, YARG `Navigator`/`NavigationGroup`, LGPL-3.0 project with OFL/Apache fonts, DOTween available.
Tier list is data (`StreamingAssets/career/career_tiers.json`, 8 tiers today): names and count may change.

## Approaches

**Story pop-up**
1. **Re-skin YARG's dialog when it opens (chosen).** `DialogManager` creates a fresh `MessageDialog`
   per message and destroys it on close, so changing its images, fonts and buttons per instance is safe
   and touches no other YARG dialog. Navigation, Back and our `AddChoices`/`WaitForChoice` logic stay as
   tested.
2. A brand-new career overlay with its own navigation scheme. Same look, but re-implements dialog
   plumbing (scheme push/pop, choice capture, cancellation) for no visual gain.

**Tour map**
1. **Pins placed along a fixed hand-drawn curve, spaced evenly (chosen).** Works for any tier count.
2. Hand-placed coordinates per venue. Prettier for exactly 8, breaks when the JSON changes.

## Screens (1920×1080 reference; same backdrop, top-left YARG / CAREER MODE, top-right chapter tag)

Chapter tags (builder's call, owner may rename): Slots `00 / THE LINEUP`, New Career `01 / THE BEGINNING`
(existing), Tour `02 / THE ROAD`, Setlist `03 / THE SETLIST`.

### Tour road map (TierMapMenu)

```
┌ road-map sheet, taped corners (≈ x60–1240) ──────┐  ┌ polaroid (≈ x1300–1860) ┐
│                              ⑦ FESTIVAL ── ⑧     │  │ [selected venue photo]  │
│                   ⑥ ARENA ╌╌╌╌╯        STADIUM   │  │ "Dive Bar" (marker)     │
│       ⑤ THEATER ╌╌╯                              │  └─────────────────────────┘
│  ④ CLUB ╌╌╯                                      │  sticky note: theme ·
│    ╰╌╌ ③ COLLEGE HALL                            │  3 of 6 passed · ★★★☆☆
│ ② DIVE BAR ━━╯                                   │  or "Pass the previous
│ ① GARAGE ━╯   ✕ you are here                     │  encore to unlock it."
└──────────────────────────────────────────────────┘
 Losing Motiv · 0 stars        (status line, handwritten)
```

- Sheet: paper texture with faint printed-map lines (procedural), torn edge, tape on corners.
- Route: a smooth curve from bottom-left to top-right through fixed control points (zig-zag up the sheet).
  Pins sit at equal arc-length steps for N tiers. Road already travelled (up to the current tier) is solid
  red marker; road ahead is faint dashed pencil.
- Pin: a small Polaroid thumbnail (venue photo or fallback) with the venue name in marker below; locked
  venues are greyed with a small red LOCKED stamp; completed venues show their stars.
- "You are here": red scribbled circle + ✕ on the current tier, wobbles once when the map opens.
- Selected pin: GarageControl focus (scribble outline, slight scale up, on top).
- Navigation: Up/Down (existing) **and** Left/Right step along the route; mouse click selects + confirms.
  Green on an unlocked pin opens its setlist; on a locked one shows the existing "Locked" message.
- Progress animation: when the map opens and the current tier is further than when this map was last
  shown for this save (remembered in memory only), the red line draws itself to the new pin (~0.8 s).
- Right side: big Polaroid of the selected venue (tilted, taped), a sticky note with the theme, songs
  passed of total, stars, or the unlock hint. Updates on selection change.

### Setlist (TierMenu)

- Left: a handwritten **setlist** sheet titled with the venue name (black TitleBanner), songs as rows
  `1. TITLE — Artist` with stars on the right; the encore under a dashed line, red LOCKED stamp until
  unlocked. Missing-song refresh shows the ink progress bar and status line (existing behaviour).
- Right: the venue Polaroid and a sticky note with the selected song's details (year, best stars,
  accuracy, "Not passed yet"). If a tier has more rows than fit, the list scrolls to keep the selection
  visible.

### Slots (CareerSlotsMenu)

- Three taped index cards side by side. Empty: "EMPTY — start a band". Career: band name in marker,
  instrument · difficulty, venue N of M, stars, tiny venue thumbnail. Damaged: stained card with a red
  DAMAGED stamp. Up/Down and Left/Right move between cards; Yellow still deletes (help bar shows it).
  The init-error case shows the error on the status line as today.

### Story pop-up and career messages (StoryPanel / CareerDialogs)

- Re-skinned `MessageDialog`: charcoal dim behind, a torn **zine page** (paper texture, slight tilt)
  instead of the dark panel; title in the TitleBanner style; body in a typewriter font, dark ink,
  left-aligned, with comfortable line spacing; auto-size down for long beats instead of the 700-char rule.
- For story beats, the tier's venue Polaroid is pinned at the page's top-right (text column narrows);
  plain career messages (Locked, Delete career?, Setlist updated…) get the page without a photo.
- "The band is talking…" is a Permanent Marker scrawl with animated dots.
- Buttons: first choice is the red stamp style, the others brown/olive tape style; labels unchanged.
- Rename dialog (band name entry) gets the same page skin if it's cheap; otherwise it stays YARG's
  (builder's call, ledger it).

## Venue photos

- One per tier index: `Assets/Resources/Career/GarageDays/Venues/venue_<n>.png` (n = 1-based tier index),
  imported as sprites, resized to 1024. `venue_1` is the existing garage photo.
- The owner generates venues 2–8 (Nano Banana / Imagen) from the prompts given in chat and drops them in
  `D:\YARG-Career\image\venue_<n>_<name>.png`; the builder imports them when they arrive.
- Fallback when a photo is missing: Polaroid with a dark charcoal "film" area and the venue name scrawled
  in marker. No warning spam (warn once per missing file, as the kit does).

## Kit additions (GarageDays)

`Stars(parent, count, max)`, `StickyNote(parent, out text)`, `Stamp(parent, text)` (LOCKED / DAMAGED),
`VenuePhoto(tierIndex)` (sprite or null), `Polaroid` accepting a null photo (fallback face), route drawing
(segments as stretched marker/dash sprites), `IndexCard`, `SetlistRow`, `SkinDialog(MessageDialog, photo)`.
New procedural textures from the same script: map paper lines, marker stroke, dashed stroke, star,
pin, sticky note. One new font: a typewriter face under OFL/Apache (e.g. Special Elite, Apache-2.0), with
its licence file next to it and the README updated.

## Pure, tested logic (YARG.Career)

- `TourRoute.Points(int count)` → `count` positions in 0..1 space along the fixed curve, equal arc
  length, first at the start and last at the end; tests for count 1, 2, 8 and monotonic progress.
- Anything else new that is pure (e.g. "how far the red line reaches") goes beside it with tests.

## Verification

- `dotnet test` green; Unity compile 0 errors; Windows player build.
- Owner playtest: each screen with keyboard, guitar and mouse; map with a fresh career and one with a
  tier finished (line draws); setlist refresh progress + Back; story beats short and long; locked
  messages; delete flow on Slots; 1920×1080 and 1280×720; with and without venue photos present.

## Left to the builder

Exact coordinates, curve control points, sizes, tilts, colours within the palette, animation timings,
chapter-tag wording, whether the rename dialog is skinned. Each call is ledgered.

## Addendum — after the first playtest (owner-approved, 2026-12-15)

- **Map selection** is a red hand-drawn circle (`scribble_ring.png`) around the venue photo only, not a dark frame around the whole pin. "x you are here" is text only, so it never reads as a second selection.
- **Map tape** sits bottom-left and top-right, so nothing covers the "CAREER MODE" label.
- **Story dialogs** select their first button as soon as the text arrives, so Confirm works on a controller or keyboard without pressing Up or Down first.
- **Venue photo versions**: a venue may ship `venue_<n>_<letter>` versions. Each band sees one version per venue, picked from its existing save seed (random across bands, fixed per band). With no versions, the plain `venue_<n>` is used. No new save fields. Import with `YARG.Career/tools/import_venue_photos.py`.
- **Setlist preview**: resting on a song for 0.6 s plays its preview, faded in at YARG's preview volume (0 turns it off). Moving to another row fades it out; playing a song or leaving the menu cuts it. The locked encore stays silent, and nothing plays while a dialog is open.
