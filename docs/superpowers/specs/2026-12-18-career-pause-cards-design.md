# Career pause, fail and band-name screens in Garage Days

Date: 2026-12-18. Status: awaiting owner approval.

## Why

The owner wants the last three career screens that still show YARG's stock blue UI to match the
Garage Days art: the Band Name text-entry dialog on New Career, the pause menu during a career gig
(which still says QUICKPLAY PAUSED), and the SONG FAILED screen.

## Goals

- Career gigs pause on a taped paper card over the darkened venue (owner picked "card over the
  stage" over a full zine page).
- The card is the career's own UI, not a restyle of YARG's menu (owner picked approach 2).
- The Band Name dialog looks like the other career pop-ups (paper page, stamped buttons).

## Non-goals

- Quickplay, practice, replays and every non-career pause keep YARG's look and behaviour.
- No new pause options. Practice, quick settings and no-fail stay unavailable in career gigs, as today.

## Anti-goals

- A pause or fail screen a controller player cannot get out of. Navigation must work with the
  guitar/drums the same way YARG's menu does (strum/up/down, Green confirm, Red back on pause).
- Breaking YARG's pause state (song time, audio, input) or the career's Retry / Back to venue flow.

## Approaches

1. Restyle YARG's own pause objects in place (paper behind, fonts, recolored highlight). Cheapest,
   keeps YARG's wiring, but the layout stays YARG's.
2. **Chosen by owner:** a career-owned card. YARG's pause machinery still pauses the song and opens
   its menu; in a career gig the career hides that menu's visuals and shows its own card, whose
   choices call the same actions (resume, restart, save replay, quit to venue).
3. Full-screen zine page: dropped when the owner chose "card over the stage".

## Design

**Pause card (QuickPlayPause in a career gig): layout B, my call.** A narrow taped paper card on the
left, where YARG's list sits now, tilted ~2°, so the lane and the incoming notes stay visible for
picking back up. From top: "GIG PAUSED" in red title font; venue name and "SONG n OF m" in the
typewriter font (an encore reads "ENCORE"); the song title in marker; a dashed rule; then
Resume / Retry / Save replay / Back to venue in marker. The current choice is red with the
scribble-ring art around it and a small red pointer. Green confirms, Red resumes, up/down move.
Venue darkened behind with the charcoal tint (~60%).

**Fail card (FailPause in a career gig): centered, my call.** Nothing to resume, so the card sits in
the middle: venue + song line, the song, a big tilted red FAILED stamp, then Retry / Back to venue.
Same navigation; no Red/back (as YARG's fail menu today). Keeps the 0.5 s input delay YARG's fail
menu has, so a frantic strum doesn't pick Retry by accident.

**Band Name dialog.** `StoryPanel.TextAsync` runs `DialogSkin.Apply` on the rename dialog, and the
skin also styles its text field: Input-colored paper field, typewriter font, dark text, red caret.

**Wiring.** The hook is the existing `CareerGigLauncher.ApplyPauseRestrictions` point in
`PauseMenuManager`, which already runs each time a pause menu opens in a career gig. The card is
built in code from the Garage Days kit (paper, tape, fonts, scribble ring), like the gig report.
Its choices call the same `GenericPause` / `PauseMenuManager` actions YARG's buttons call. If the
expected YARG menu is not found, the stock menu shows (and is logged), as with the other skins.

## Left to the builder

Exact sizes and positions, how the song number is worked out from the save, how the card owns the
navigation scheme while YARG's menu object stays active but invisible, and whether the career
miss/menu sounds play on move/confirm (use the career's existing menu sounds if they fit).
