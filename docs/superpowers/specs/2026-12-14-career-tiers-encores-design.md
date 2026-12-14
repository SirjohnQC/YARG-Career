# YARG Career Mode — Phase 1: Tiers & Encores

Date: 2026-12-14
Status: draft for approval

## Intent

Recreate the career mode of the early Guitar Hero games (GH1–GH3) on PC, inside a fork of
YARG, so the owner can play a GH-style career with their own guitar controller and song
library. The owner bought Stage Tour expecting this experience and could not play it on PC;
this project is that experience, made personal by an AI-written story about *their* band.

Success: start a career, name the band, climb from a garage gig to a stadium through tiers
of songs that reliably get harder, with a 3D band and a different venue per tier, and a
running story that remembers what happened (including songs you bombed).

## Roadmap (owner's order)

1. **Phase 1 (this doc): tiers + encores + AI story.**
2. Phase 2: money and store (outfits/guitars for the band, likely bonus content).
3. Phase 3: boss battles (guitar duels vs. the rival band).

Phase 1 must not paint Phase 2/3 into a corner: the save file is versioned and has room for
cash/inventory; the rival band exists in the story from day one.

## Goals

- A **Career** entry on YARG's main menu, with save slots.
- New career: band name, instrument, difficulty.
- **Tiers**, one venue each. Each tier = 4 songs + 1 **encore**.
- Song setlists picked **randomly from the player's own scanned YARG library**, ordered
  easy → hard by a chart-based difficulty score (note density, chords, lanes/colors used).
- The tier's **3D venue** shows during gameplay; the band uses YARG's existing characters.
- A **running story** written by a local LLM (Ollama), with memory in the career JSON,
  reacting to results.
- Career always works even when Ollama is off (template text fallback).

## Non-goals (Phase 1)

- Money, store, unlockables (Phase 2). Boss battles (Phase 3).
- Multiplayer / full-band career. Phase 1 is one player, one instrument.
- New rendering, animation or venue tech. We use YARG's existing venue and character
  systems as-is.
- Shipping models inside the build (approach B, rejected below).

## Anti-goals (failure even if it "works")

- The story blocks or breaks play (waiting forever on the LLM, crash on bad output).
- The difficulty ramp is wrong or random (e.g. tier 1 gets a shred song). Difficulty is
  decided by code, never by the LLM.
- The fork becomes impossible to update from upstream YARG. Career code lives in its own
  folder; edits to existing YARG files are small, listed hooks.

## Constraints and what exists today (from reading YARG source, June 2026 HEAD)

- YARG: Unity **6000.3.5f2**, C#, license **LGPL-3.0** (the fork stays LGPL and public-source
  if distributed). Core logic lives in the `YARG.Core` submodule.
- **Venues:** `Assets/Script/Venue/VenueLoader.cs` → `GetVenue(SongEntry, out VenueSource)`
  uses the song's own venue, else picks a **random** file from the global `venue` folder
  (`*.yarground`, videos, images). Venues are Unity asset bundles authored in
  `Assets/Authoring/Venue/VenueCreation.unity` and exported by `BundleBackgroundManager`.
  `VenueAnimator` channels already drive camera, lighting, crowd, stage FX from the chart.
- **Characters:** `Assets/Script/Venue/Characters/*`; per-role custom characters as VRM-based
  `.yargchar` bundles via `CustomCharacterSetting` (experimental setting, `characters`
  folder under the customization directory).
- **Play flow:** `GlobalVariables.State` (`PersistentState`) holds `CurrentSong`,
  `PlayingAShow`/`ShowSongs`/`ShowIndex`, `ScoreScreenStats`. `ScoreScreenMenu.OnEnable`
  reads `ScoreScreenStats` (per-player scores, `BandStars`).
  `MenuManager.Menu` enum lists menus (MainMenu, MusicLibrary, DifficultySelect, …).
- **Difficulty data:** `YARG.Core` `SongEntry` has per-instrument `PartValues` with
  `Difficulties` mask and `Intensity` (from song.ini `diff_*`, often missing = -1). Note
  counts require loading the chart.
- Library: the owner's library is nearly empty today; they will install the YARG official
  setlist via YARC Launcher and download more. Career must degrade gracefully on small
  libraries.
- Hardware: RTX 5070 Ti (16 GB), 32 GB RAM: a 7–8B instruct model runs comfortably.

## Approaches considered

- **A. Career inside the YARG fork; story via Ollama over localhost HTTP.** *Chosen by the
  owner.* Lightest to build, easy to keep in sync with upstream, model is swappable.
  Cost: Ollama must be installed and running.
- **B. Same, with llama.cpp embedded in Unity.** No external install, but a ~4–5 GB build,
  fiddly GPU native libraries with Unity 6, heavier fork. Can be added later behind the
  same story-writer interface.
- Rejected: a separate companion app feeding YARG setlists/story. Splits one experience
  across two programs once we're already in the fork.
- Rejected (Clone Hero instead of YARG): Clone Hero is closed-source IL2CPP; nothing can be
  added in-game.

## Design

### Player flow

```
Main Menu ─► Career ─► [Slot 1 | Slot 2 | Slot 3]
                          │ empty: New Career (band name, instrument, difficulty)
                          ▼
                     Story: "How the band formed" (LLM)
                          ▼
                     Tier Map  (tiers listed, locked/unlocked, stars per tier)
                          ▼
                     Tier Screen
                     ┌─────────────────────────────────────────┐
                     │ TIER 2 — The Rusty Anchor (dive bar)    │
                     │ "Word got around after the garage show…"│
                     │  ★★★★☆  Song A                         │
                     │  ★★★☆☆  Song B                         │
                     │  -----  Song C                          │
                     │  -----  Song D                          │
                     │  🔒 ENCORE (clear all 4)                │
                     └─────────────────────────────────────────┘
                          ▼ pick any song
                     Gameplay (tier venue + band) ─► Score Screen
                          ▼
                     Story reaction (1–3 lines) ─► back to Tier Screen
                     All 4 passed ─► "ENCORE!" beat ─► encore plays immediately
                     Encore passed ─► tier outro story ─► next tier unlocks
```

### Progression rules (my calls, easy to change in one config file)

- Songs in a tier can be played in any order, replayed any time; best result kept.
- **Pass** = finish the song without failing (YARG no-fail off). Failing records the
  attempt (story can mention it) and the player may retry; no other penalty.
- Encore unlocks when all 4 songs are passed; it starts right after the 4th pass (with an
  option to play it later from the tier screen).
- Next tier unlocks when the encore is passed. No star gate in Phase 1 (stars are shown and
  totaled; a star gate can be added as a config value, default off).
- Career instrument and difficulty are fixed per career (like GH). Phase 1 instruments:
  five-fret guitar and bass (the GH career instruments). Other instruments: later.
- Practice mode, song speed changes and no-fail are disabled inside a career gig.
- **Failing (my call, GH-style):** YARG today handles failure in `GameManager.OnSongFailed`
  (pause/fail menu with restart, quit and "unfail" via `GameManager.UnfailSong`; no score
  screen). In a career gig: "unfail" is hidden/blocked; the fail is recorded in `history`
  as a failed attempt (with % of song reached); the fail menu offers **Retry** or **Back to
  venue**. Back to venue shows a short story reaction, then the Tier Screen.
- Quitting or restarting mid-song without failing is **not** recorded (no story penalty
  for pausing to fix a strap).
- **Player/profile (my call):** a career is bound to the YARG profile that created it
  (profile id stored in the save). Starting a gig skips `DifficultySelect` and applies the
  career's instrument/difficulty to that profile for the song. Profile modifiers that change
  the chart (all-HOPO, all-strum, etc.) are forced off for the gig and restored after. If
  the bound profile isn't active or its device isn't connected, the career prompts the
  player to pick/connect it before starting (no silent swap).

### Tiers and venues

- **8 tiers** by default, defined in a data file (`career_tiers.json`, shipped in
  StreamingAssets): name, venue theme blurb for the LLM, `.yarground` filename.
  Default themes: garage, dive bar, college hall, club, theater, arena, festival, stadium.
- Venue hook: when a career gig is active, `VenueLoader.GetVenue` uses the tier's
  `.yarground` first; if the file is missing, fall back to normal YARG behavior. Code ships
  before the venues exist.
- Band: uses YARG's existing per-role character settings. No career-specific character code
  in Phase 1.

### Song difficulty scoring and setlist building

1. **Eligible pool:** songs in the scanned library with the career instrument charted at
   the career difficulty. Exclude songs over 10 minutes (my call).
2. **Difficulty score** per song for that instrument+difficulty, computed by loading the
   chart once and cached in `career/difficulty_cache.json` keyed by song hash + instrument +
   difficulty:
   - notes per second over the song (average) and in the densest 10-second window,
   - chord ratio (notes that are 2+ frets),
   - distinct lanes/colors used (green-only charts are easier; open notes count),
   - sustain-heavy vs. strum-heavy is ignored in Phase 1.
   Combine as a weighted sum of normalized features. If song.ini `Intensity` (0–6) exists,
   blend it in at a low weight. Exact weights are left to the builder, tuned so the
   official setlist sorts sensibly. Weights live in config.
3. **Tier buckets:** sort the pool by score, split into N equal-sized percentile buckets
   (N = tier count). Each tier randomly picks 5 songs from its bucket. The hardest of the
   5 becomes the encore, the other 4 are the main set. No song appears twice in a career.
4. **Small libraries:** tier count = min(8, floor(pool / 5)). With fewer than 8 tiers, the
   tier definitions are **spread across the 8** so a career always starts in the garage and
   ends at the stadium (my call; e.g. 3 tiers = garage, arena, stadium; 5 = garage, college
   hall, theater, festival, stadium). Tier definitions are therefore selected by an
   evenly-spaced index mapping, not used in order. Below 3 tiers (fewer than 15
   eligible songs), the Career button shows "Add at least 15 songs charted for <instrument>
   on <difficulty>" and starts nothing.
5. Setlists are generated **at career creation** using a seeded RNG (seed stored in the
   save), so a career is stable. Songs later removed from the library are replaced from the
   same bucket when the tier is opened.
6. Scoring a large library takes time: show a progress bar on first use; it's cached after.

### Story (AI) system

- `IStoryWriter` interface with two implementations:
  - `OllamaStoryWriter`: POST `http://localhost:11434/api/chat`, `stream:false`, JSON-format
    output, timeout ~25 s. Model name and URL set in career settings (default: a current
    7–8B instruct model the builder picks and documents).
  - `TemplateStoryWriter`: fills canned templates with band/venue/song names. Used whenever
    Ollama is unreachable, times out, or returns invalid JSON (after 1 retry).
- **Story beats:** career intro (band formation; invents a manager and a rival band), tier
  intro, post-song reaction (short), encore intro, tier outro.
- **Prompt inputs:** a fixed system prompt (tone: early-2000s rock career, PG-13, playful),
  the band sheet, the rolling summary, the last ~5 gig results, the current venue blurb,
  and the setlist (title/artist/year). The LLM writes text only. It never picks songs or
  decides progression.
- **Memory (in the career save):** band (name, members per role, origin), recurring cast
  (manager, rival band, others the LLM introduces, kept as name + one-line description),
  `history` of every attempt (tier, song, passed/failed, stars, accuracy %, best streak,
  date), and `summary`: a rolling paragraph the LLM rewrites at each tier outro so prompts
  stay small.
- **Never blocking:** the tier intro is requested as soon as the previous tier ends.
  Post-song reactions are requested while the score screen shows. The UI shows a short
  "the band is talking…" state, max ~25 s, then falls back to template text.

### Save data

- Folder: `<YARG persistent data>/career/`. Files: `career_slot{1..3}.json`,
  `difficulty_cache.json`, `career_settings.json` (Ollama URL/model).
- Schema has `version`; loader migrates older versions. Reserved (unused in Phase 1):
  `cash`, `inventory`, `bossProgress`.
- Writes are atomic (write temp file, then replace) after every gig.

### Code layout and hooks into existing YARG

- New code: `Assets/Script/Career/` (menus, session, story, save) and pure logic
  (difficulty scoring, setlist building, progression rules, save/migration) kept free of
  Unity UI so it can be unit-tested.
- Hooks into existing files (keep each small):
  1. `MenuManager.Menu` + main menu: add `Career` entry and career menu screens.
  2. `VenueLoader.GetVenue`: career venue override.
  3. Song start: set a `CareerSession` (current career, tier, song) alongside
     `GlobalVariables.State`; block practice/speed/no-fail while it's active.
  4. `ScoreScreenMenu`: when a career session is active, record the result to the career and
     route "Continue" to the story reaction and tier screen, not the music library.
  5. `GameManager` fail flow / pause-fail menu: block unfail, record failed attempt, offer
     Retry / Back to venue.
  6. Song start / profile setup: skip `DifficultySelect`, apply career instrument +
     difficulty to the bound profile, force chart-changing modifiers off, restore after.
- Content (venues, VRM band) is a separate workstream that needs no code: venues built in
  `VenueCreation.unity` and exported as `.yarground`; band members made in VRoid Studio,
  exported as `.yargchar`.

### Testing

- Unit tests (Unity Test Framework, edit mode) for: difficulty scoring order on fixture
  charts, bucket/setlist building (no duplicates, ramp holds, small-library rules),
  progression rules, save round-trip and migration, story JSON parsing and fallback.
- Manual playtest checklist: full tier 1 with Ollama on, then again with Ollama off; quit
  mid-tier and resume; library with 14 vs. 40+ songs.

## Left to the builder

- Exact difficulty-score weights (tune on the official setlist), default Ollama model, UI
  layout/styling within YARG's menu look, template text, prompt wording, how the encore
  "ENCORE!" moment is presented, and whether the career menus reuse YARG's existing menu
  prefabs.
