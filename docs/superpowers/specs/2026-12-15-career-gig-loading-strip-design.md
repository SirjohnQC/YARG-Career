# Career gig loading strip: design (short)

## Intent
When a career gig loads, YARG's plain loading screen gives no sense of where you're playing. The owner wants
YARG's loading screen kept as it is, with a Garage Days strip under it showing the venue's Polaroid. This
continues the Garage Days look used on the other career screens.

## Goals
- During a career gig load only, show a Garage Days paper strip under YARG's loading text. It holds:
  - the taped Polaroid of the venue (this band's photo version, `GarageDays.VenuePhoto(tier, save.Seed)`),
    captioned with the venue name
  - "TONIGHT: <venue>", "Tier <n>" and the song as "Title" — Artist
  - an ENCORE mark when the gig is an encore
- Draw it with the existing `GarageDays` helpers (`PaperSheet`, `Polaroid`, `Tape`, theme fonts) so it
  matches the other career screens.

## Non-goals and anti-goals
- YARG's loading text, its position and its behaviour stay unchanged. Outside career mode nothing changes.
- No added waiting: the strip lives exactly as long as YARG's loading screen. A slower gig launch would be a
  failure even if the strip looks right.
- No new save fields.

## Approaches
1. **Strip added to YARG's loading screen (chosen by the owner).** Built at runtime in code when the loading
   screen shows and `CareerSession.Active`. Removed when it hides.
2. Full Garage Days screen covering YARG's. Rejected: the owner wants YARG's kept.
3. A timed Garage Days card before loading starts. Rejected: it adds waiting to every gig.

## How (decided)
- The data comes from `CareerSession` (Save, TierIndex, Song, IsEncore). The venue name is
  `Save.Tiers[TierIndex].Name`.
- The strip hooks the persistent `LoadingScreen` / `LoadingContext` show path, which the gameplay scene
  already uses ("Loading chart…", "Loading audio…").

## Left to the builder
- The exact hook point, and whether it needs a small change in the YARG file or can attach from career code.
  Prefer the smallest change to YARG's files.
- Exact sizes and tilt, which should sit within the look of the TierMenu and StoryPanel Polaroids.
- A missing photo falls back to the same undeveloped frame the map uses.

## Follow-ups (separate, not in this change)
- Career menu sounds: fail-a-song, up/down, left/right. The owner will supply files in
  `D:\YARG-Career\sound\menuUI`. Designed once the files are there.
- Animations across the career menus: still to be brainstormed.
