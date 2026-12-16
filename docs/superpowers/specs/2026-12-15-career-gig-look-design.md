# Career gig look: notes and lane per career (short design)

## Why
The owner wants to pick how a career's gigs look (Rock Band or Guitar Hero style notes, and the lane camera)
while creating the career, instead of leaving career for YARG's profile menus. Leaving the career screens
"breaks the immersion" (same reason as the in-career song picker).

## Decided by the owner
- The look applies **only during career gigs**. The YARG profile's own look is never changed: Quickplay keeps
  whatever the profile has. Each save slot keeps its own look.
- **Approach A:** borrow the profile the way `CareerGigLauncher.Play` already borrows instrument, difficulty and
  modifiers. Save the profile's theme, color profile and camera when the gig starts, set the career's, and put
  them back in `RestoreProfile`. `GameManager.Loading` calls `player.RefreshPresets()` at song load, which picks
  up the borrowed values with no change to YARG's code.
  - Rejected B: push presets into the loaded player without touching the profile. It is crash-proof, but it needs
    a hook in YARG's gameplay loading code, which is harder to merge and easier to break.
  - Known risk of A, accepted: a crash at the moment YARG saves profiles mid-gig could keep the career look. The
    borrowed instrument and difficulty already carry this risk.

## Design (builder's calls, owner to check)
- **New Career screen:** two new Garage Days choice rows after Instrument, using Left/Right or press like the
  others:
  - **Notes:** `My profile` / `Rock Band` / `Guitar Hero`.
    - Rock Band = YARG's "Rectangular" theme + "Default" colors.
    - Guitar Hero = "Circular (Beta)" theme + "Circular" colors. The details line says it is YARG's beta theme.
    - `My profile` = no change (today's behavior). It is the default, and old saves load as `My profile`.
  - **Lane:** `My profile`, then YARG's built-in cameras (Default, High FOV, The Band 1–4, Hero 2, Hero 3, Hero
    Traveling the World, Hero Live, Clone, Circular).
    - Picking Notes sets Lane to a matching camera: Rock Band → The Band 3, Guitar Hero → Hero 3,
      My profile → My profile. The player can then change Lane on its own.
  - Both rows use the existing Left/Right sounds and stamp effect. Start's summary line mentions the style.
- **Save:** `CareerSave` gains the chosen theme, colors and camera as preset Guids. An empty Guid means
  "use the profile's own". A Guid that no longer resolves (a deleted custom preset) also falls back to the
  profile's own, with one log warning.
- **Gig:** set only when the career's value isn't empty. Restore always puts back exactly what was saved.

## Non-goals
- Changing the look after a career is created (could come later from the tour map).
- A picture preview of the note styles on the New Career screen.
- Highway preset, rock meter, note speed and highway length (these stay on the profile).
- Drums and keys styles (career offers guitar and bass only).

## Left to the builder
Row layout and spacing on the form, the details-line wording, and tests for the save fields, the fallback and
the borrow and restore.
