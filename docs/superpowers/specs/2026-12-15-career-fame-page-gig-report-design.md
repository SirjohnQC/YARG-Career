# Career: fame page and gig report — design

Date: 2026-12-15 · Branch `career` · Builds on `2026-12-15-career-fame-design.md` (fame rules unchanged).

## Why

The owner's playtest said fame is hard to see: there is no place to read it, and the end-of-song screen is
still YARG's dark blue card that doesn't match the Garage Days scrapbook. The fame page answers three questions
the owner named: *how much fame do we have, how much did each song earn, and where can we get more.* The gig
report makes the end of a career song look like our art and shows the fame just earned.

## Goals

- A **fame page**: a two-page scrapbook spread (mockup option A, approved).
  - Left page: the band's total in big marker; the fame bar toward the next venue (same numbers as the tour map);
    a ledger of every open venue's songs with stars and fame, venue subtotals.
  - Right page, "Where to get more": the songs with the most fame still to earn, biggest first; picking one
    turns to that venue's setlist with the song selected (owner's choice, see Navigation).
- A **gig report**: in career gigs that are passed, a scrapbook sheet drawn over YARG's score screen (mockup
  option A, approved; build approach 1, approved).
  - Song title on the black strip; artist · instrument · difficulty; score; stars in red ink plus exact stars.
  - Big "+N FAME" in marker, a NEW BEST stamp when the song's best went up.
  - Notes hit / total and %, max streak, Star Power phrases, overstrums · ghost inputs (guitar/bass only).
  - The fame bar toward the next venue.
  - The venue's Polaroid with a CLEARED stamp (ENCORE CLEARED on an encore).
  - Orange "Show Advanced" hides the sheet and shows YARG's own card; pressing it again brings the sheet back.
- The "+N FAME" stamp moves from the setlist to the gig report, so it is seen once, right away.

## Non-goals

- No change to fame rules, numbers, the wall, the call-back or reroll.
- No change to YARG's score screen outside career gigs, and no edits to YARG's score-card prefabs or art.
- No gig report for failed songs (a fail keeps today's career fail flow).
- No AI-written text on the fame page (template line only; it must open instantly).

## Anti-goals

- The score screen must still record the result exactly once, as today; the report only displays.
- Nothing on the report may block Continue or slow leaving the score screen.

## Approaches (score screen)

1. **Scrapbook layer over YARG's score screen** — *picked.* YARG's screen loads and records as now; the career
   code draws the report on top. A few `// CAREER:` lines in `ScoreScreenMenu.cs`, so upstream merges stay easy.
2. Restyle YARG's score card itself — rejected: edits YARG prefabs/art, merge pain, risks the normal screen.
3. Skip YARG's score screen in career, report as a career page — rejected: loses Show Advanced and moves the
   result-recording code, the most delicate part of career.

The fame page has one sensible build: a new career menu built in code like the setlist.

## Design

### Fame page

- **Opening it:** on the tour map, a new **Blue "Fame"** button (Medium and up only — Easy has no fame and gets
  no button). Opens with the page turn; Back turns back to the map. *(my call: Blue is free on the map.)*
- **Left page:** "FAME" black strip; total in big red marker; the meter and line exactly as the map's
  ("384 / 412 · 28 more for The Basement Bar", or "enough for …", or just "{fame} fame" when nothing is ahead).
  Then a ledger grouped by open venue, in venue order: a venue heading with its subtotal, then each song
  (number, title, whole stars, fame in red marker). The encore is listed once it is unlocked; locked venues and
  locked encores are not listed. Unplayed songs show "—" for stars and 0.
- **Right page "Where to get more":** up to 6 rows, songs in open venues (encore only if unlocked), ranked by fame
  still to earn = 100 − current fame, biggest first; ties keep venue then setlist order; songs at 100 are left out.
  Each row: title · venue, whole stars (or "not played"), "+{room}". *(my call: unplayed songs count — they are
  the biggest sources.)*
- **Manager note** (sticky note, template only): when a venue is waiting on fame, "Nail {top song} and {venue}
  will call." Otherwise "Keep the crowds coming." Signed with the manager's name when the cast has one, else
  "— Your manager".
- **Navigation:** Up/Down moves through the right page's rows. Green **turns to that venue's setlist with the
  song already selected** (owner's choice); one more press plays it. Going through the setlist keeps its
  first-visit intro and missing-song refresh in order. Back from that setlist returns to the fame page.
  Left/Right switches focus to the left ledger, which scrolls with Up/Down and also opens a song's setlist on
  Green. *(navigation keys: my call.)*
- **Pure logic** in `YARG.Career` (tested): a `FameReport` (name is the builder's) that returns the venue groups
  with subtotals and the ranked "where to get more" list from a `CareerSave`.

### Gig report

- **When:** in `ScoreScreenMenu`, right after `RecordCareerPass` records a career pass, show the report. Not for
  fails, not outside career.
- **Data:** the career player's score card stats (the same card `RecordCareerPass` reads), the song, the venue
  (`CareerSession.TierIndex`), whether it was the encore, the recorded `AttemptOutcome`, and
  `CareerSession.FameBefore` / `BestBefore` against `Fame.BandFame(save)` and the song's new best after.
  - Fame gained = after − before (never negative).
  - Stamps *(my calls)*: FIRST PLAY when the song was not passed before this gig (a rerolled song counts as
    first play); otherwise NEW BEST when its exact best went up; otherwise none. The stamp is about stars, so it
    shows even when fame didn't move (a 4.21→4.23 rounding or a gold-star result past 100 fame).
  - Fame line *(my call)*: "+N FAME" in big marker when N > 0; otherwise a small "no new fame — best is 4.21★".
  - Venue changes *(my call; the story moments stay on the setlist)*:
    - FameReached: the meter keeps the goal as it stood before the pass, filled past the mark, with
      "enough for {venue}!" — the manager's call-back is still the reveal.
    - FameWall on a first encore pass: the meter shows the waiting venue as usual
      ("need N more for {venue}"); the stamp still says ENCORE CLEARED.
  - Easy career: same sheet without the fame line and meter; FIRST PLAY / NEW BEST stamps stay (they're stars).
- **Look:** Garage Days kit — backdrop, paper sheet, black title strip, Special Elite for stats, Permanent Marker
  for the score/fame, red stars, the venue Polaroid (same photo the setlist uses) with a CLEARED stamp.
  YARG's song title header and band score stay hidden under the sheet.
- **Buttons:** YARG's own help bar stays (Continue, Favorite, Show Advanced, Restart if YARG shows it).
  Show Advanced toggles the sheet off/on in addition to its normal effect.
- **Lifetime:** created on the score screen's enable, destroyed on its disable; never outlives the score screen.

### Setlist

- `TierMenu` no longer shows the fame stamp after a gig (`ShowFameStamp` and `ReturnPlan.FameStamp` go away).
  The manager call-back and wall moments are unchanged.

## Constraints

- Unity 6000.3.5f2; career UI is code-built with the `GarageDays` kit; pure logic in `YARG.Career`
  (netstandard2.1) with NUnit tests.
- YARG files touched only with `// CAREER:` marked lines.
- Private repo; push only to `backup`; LGPL-3.0.

## Left to the builder

Whether the sheet covers other players' cards in a band (the report shows the career player only), whether
Up/Down still scrolls YARG's hidden cards while the sheet is up, exact sizes and positions, class and file names, how the ledger scrolls, the photo lookup reuse, and how the
report finds the career player's card (follow `RecordCareerPass`).
