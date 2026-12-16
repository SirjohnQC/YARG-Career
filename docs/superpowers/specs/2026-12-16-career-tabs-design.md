# Career tabs: Next Venue / Fame / Band / Settings (design)

## Why
The career's main pages are reached in different ways today: the road map is the home page, Fame hangs off it on
Blue, and there is nowhere to see the band, reread the manager's notes, or pick the gig look without leaving the
career. The owner wants one row of tabs at the top of the main career page so every area is one button away,
in the Garage Days look. This is piece 2 of the 3 agreed on 2026-12-16 (piece 1: manager notes, built). Piece 3,
the Rock Band / Guitar Hero look (spec `2026-12-15-career-gig-look-design.md`), lands here as the Settings tab.

## Decided by the owner
- **Four tabs, in this order:** Next Venue, Fame, Band, Settings.
- **Placement:** a tab strip at the very top of the page, in the empty band between the "CAREER MODE" label and
  the chapter header ("02 / THE ROAD") on the right, above the paper sheets.
- **Controls:** Yellow = previous tab, Blue = next tab, on these four pages.
- **Quick swap, no page turn** between tabs, with a **drum sound** on each switch.
- **Fame points shown next to the chapter header** ("02 / THE ROAD").
- **Messages (rereading the manager's past notes) lives in the Band tab.**
- **Band customization (logo, guitar, lane) comes later**; not in this piece.
- **Approach A:** each tab stays its own page (menu). A tab switch replaces the current page with its neighbour
  in the menu stack, without a page turn.
  - Rejected B: one career home page with four panels shown and hidden. Snappier and keeps cursors for free, but
    it rewrites the road map and fame pages (already playtested) into panels, merges their controls, and puts
    the post-gig return and Fame's "where to get more" jump at risk.

Everything in the next section was proposed to the owner in the conversation and accepted ("for now it is
perfect").

## Behaviour
### Easy careers (owner's answer to the builder check)
- **The Fame tab is hidden when `Fame.Applies(save)` is false** (Easy). Those careers get three tabs: Next Venue,
  Band, Settings. Yellow/Blue wrap over the tabs that are shown. Chapter numbers stay as listed below (Band is
  still `04`), so a number never changes meaning between careers.

### Tab strip and header (all tab pages)
- Tab labels in the Garage Days hand style; the active one is marked (e.g. underlined in red ink / brighter),
  the others dimmed. Labels: `NEXT VENUE`, `FAME`, `BAND`, `SETTINGS`.
- **Yellow / Blue wrap around** (Yellow on Next Venue goes to Settings; Blue on Settings goes to Next Venue).
- Tabs are also clickable with the mouse.
- **Chapter header follows the tab:** `02 / THE ROAD`, `03 / FAME`, `04 / THE BAND`, `05 / SETTINGS`.
- **Fame counter beside the header on every tab**, e.g. `1,240 FAME · 02 / THE ROAD`. On careers where fame does
  not apply (`Fame.Applies(save)` false, i.e. Easy), it shows total stars instead (`37 STARS`), as the map's
  status line does today.
- **Sound:** a drum hit from YARG's own drum samples (`StreamingAssets/drumSfx`), one drum for left (Yellow) and a
  different one for right (Blue), played through `CareerSounds` like the other career sounds.
- **No tab switch while the page is `Busy`** (story pop-up, dialog, page turn running), same guard as other
  page actions.

### Moving around
- Opening a career (slots → map, New Career → map, post-gig return) always lands on **Next Venue**, as today.
- **Back from any tab goes to the save slots** (with the usual page turn back). Tabs replace each other in the
  menu stack, so the stack under them stays: Slots → [current tab].
- Opening a venue from Next Venue, or a song's venue from Fame ("where to get more"), still pushes the setlist
  page with a page turn; Back from it returns to the tab it came from.
- On the setlist page and other non-tab pages, Yellow and Blue keep their current jobs (Reroll etc.); no strip.
- **The road map remembers the selected venue** when you tab away and back within the same career session
  (today `_selected` survives in the menu object; keep it, don't reset it on tab switch). Fame and Settings may
  reset their cursor to the top.

### Next Venue tab
- The road map as it is now.
- **Blue no longer opens Fame** from the map (Blue is "next tab"). The red FAME stamp and the fame meter still
  open Fame; they now switch to the Fame tab rather than pushing Fame on top of the map.
- The bus drive, "you are here", locked pins, manager sticky note: unchanged.

### Fame tab
- The existing fame page, now a tab. Its Back goes to the slots (not to the map).

### Band tab (new)
- **Left: the band.** Band name, origin (`StoryMemory.Band.Origin`) and members (`Band.Members`, role → name) on
  a Garage Days sheet. If the story hasn't written the band sheet yet (or Ollama is off), show the band name and
  a short placeholder line.
- **Right: Messages.** The manager's past notes from `StoryMemory.Beats`, **newest first**, as a scrollable list.
  Each entry: venue name (from `TierIndex`), kind in plain words (e.g. "After the show", "Encore"), and the first
  line of the text. Confirm opens the full note in the existing zine pop-up (`StoryPanel` / `CareerDialogs`,
  same as Orange on a corner note). Empty list: a short "No word from the manager yet." line.
- A small "Coming soon: logo, guitar, lane" note so the owner's later plans have a home.

### Settings tab (new; gig look from the 2026-12-15 spec)
- Two Garage Days choice rows (Left/Right or Confirm cycle, existing Left/Right sounds and stamp effect, like the
  New Career form):
  - **Notes:** `My profile` / `Rock Band` / `Guitar Hero`.
    - Rock Band = YARG "Rectangular" theme + "Default" colors.
    - Guitar Hero = "Circular (Beta)" theme + "Circular" colors; the details line says it is YARG's beta theme.
  - **Lane:** `My profile`, then YARG's built-in cameras (Default, High FOV, The Band 1–4, Hero 2, Hero 3,
    Hero Traveling the World, Hero Live, Clone, Circular).
    - Changing Notes sets Lane to a matching camera: Rock Band → The Band 3, Guitar Hero → Hero 3,
      My profile → My profile. Lane can then be changed on its own.
- **Built-in presets only** (builder's call, from the conversation): the Lane row is the fixed list above, not
  the player's custom cameras, and Notes is the three fixed choices. The unresolved-Guid fallback below stays
  as a safety net only.
- Changes **save to the career at once** (no Save button).
- **Applies only during this career's gigs.** The YARG profile's own look is never changed for Quickplay.
- **Save:** `CareerSave` gains theme, color profile and camera preset Guids. Empty Guid = use the profile's own;
  old saves load as `My profile`. A Guid that no longer resolves (deleted custom preset) falls back to the
  profile's own with one log warning.
- **Gig:** borrow the profile the way `CareerGigLauncher.Play` already borrows instrument, difficulty and
  modifiers: save the profile's theme, color profile and camera when the gig starts, set the career's (only when
  not empty), and put them back in `RestoreProfile`. `GameManager.Loading` calls `player.RefreshPresets()` at
  song load, which picks up the borrowed values. Accepted risk: a crash while YARG saves profiles mid-gig could
  keep the career look (the borrowed instrument already carries this risk).
- The New Career form does **not** get these rows (the look is set from Settings instead).

## Non-goals
- Band customization (logo, guitar, lane art). Later.
- Highway preset, rock meter, note speed, highway length (stay on the profile). Drums/keys looks.
- A picture preview of the note styles.
- Deleting or editing manager notes.

## Anti-goals
- Tab switching that feels slow (page turns, loading waits) or loses the player's place on the map.
- Anything that changes the YARG profile's look outside career gigs.
- Breaking the post-gig return, the fame "where to get more" jump, the manager notes queue or the bus drive.

## Left to the builder
- Exact strip layout, label sizes, active-tab marking and the fame counter's look, within the circled area.
- Which drum samples and velocities to use for left/right.
- How the shared strip is built into `CareerMenuBase` (e.g. an opt-in tab index) and how a tab swap replaces the
  page in `MenuManager` without the page turn.
- Beat-kind wording in the Messages list, row count and scrolling details.
- Tests (save fields and fallback, borrow/restore, tab order/wrap, Messages ordering).
