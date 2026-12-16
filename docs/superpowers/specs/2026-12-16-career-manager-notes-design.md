# Career manager notes: no more waiting on the story (design)

## Why
Every story beat opens a YARG dialog at once with "The band is talking…" and blocks the screen until Ollama
answers (up to 25 s, `FallbackStoryWriter`'s timeout). The owner finds staring at that screen annoying. The
manager should come across as notifications that arrive when they are ready, and only big moments should
stop the player.

This is piece 1 of 3 agreed on 2026-12-16. Piece 2 is tabs on the main career page (Map / Fame / Settings /
Messages). Piece 3 is the Rock Band / Guitar Hero look (spec 2026-12-15-career-gig-look-design.md), moved into
the Settings tab.

## Decided by the owner
- **Option B:** the menus never wait for the story. A beat is written in the background, and the player keeps
  browsing.
- **Full pop-ups only when switching venue.** These are the middle-of-screen Garage Days zine dialog with the
  manager's face, closed with Continue. Today's look stays; only the waiting is gone.
  - `CareerIntro`: arriving at the first venue.
  - `TierOutro`: a venue's last song is done (also "Career complete").
  - `ManagerCallback`: fame opened the next venue.
  - `TierIntro`: the first time a new venue is opened.
  - Each shows **only once its text is ready**, never with a "talking…" placeholder.
- **Corner notes for everything else:** `SongReaction`, `EncoreIntro` (the manager's encore line) and
  `ManagerWall` (builder's call, accepted: it is not a venue switch, and the map already shows the blocked road).
  - A card slides in at the bottom right with the manager's face (mood from `ManagerMoods`), his name and the
    first line of the note, in the Garage Days ink-on-paper look.
  - It stays about 6 s, then fades.
  - **Orange** opens the full note in the same zine pop-up as above. Orange is unused on all career pages.
- **Encore offer:** "Play encore / Later" becomes an instant Garage Days prompt with no wait. The manager's
  encore line follows as a corner note.
- **Messages tab** (in piece 2): reread past notes from the save's story history. Not built here.

## Builder's calls, shown to the owner
- **Notes only show in career menus,** never during a song or on YARG's score screen. A note that becomes ready
  there waits until the player is back in a career menu.
- **No new requests start during a gig,** so Ollama doesn't compete with gameplay for the GPU (stutter, audio).
  A request already running may finish. Queued beats start once the player is back in career menus.
- **One request at a time, in order.** Beats go through a single queue, because the story builds on itself: the
  outro's summary must be applied and saved before the next venue's intro is requested (today's code awaits for
  this reason).
- **Write from a copy of the save.** The writer reads a deep copy of the save taken when the beat starts. The
  result is applied to the live save with `StoryMemoryApplier.Apply` and saved on the main thread, so a gig
  recorded meanwhile can't clash. Today `CareerService.TellAsync` writes, applies and saves in one call; split
  it into write (on the copy) and apply plus save (on the live save).
- **Start the big beats early.**
  - The `TierOutro` for a venue's last song (and the call-back) is queued when the result is recorded on the
    score screen (`ScoreScreenMenu.RecordCareerPass`), so it is usually ready on return. It is not shown until
    the player is back in career.
  - Once a `TierOutro` is applied, the next venue's `TierIntro` is queued right away, so it is usually waiting
    when the player opens the venue.
  - If the player opens the venue first, the intro pops up over the setlist when ready; browsing isn't blocked.
- **Offline or Ollama off:** the template fallback is used as today and arrives at once as a note or pop-up.
- **Pending at quit:** a beat not yet applied is simply lost when the game closes (a template line is not
  re-created). The menus never depend on a beat having been told, except `NeedsTierIntro`, which still asks for
  the intro the next time the venue opens.

- **After a venue's last song** the setlist turns back to the map at once (`FocusCurrentTier`, `TurnBack`), and
  the outro pops up over the map when ready. **After "Career complete"** it goes back to the slots page at once,
  and the outro pops up there: the slots page counts as a career menu. So the notifier lives above the menus
  (on the career runtime), not in `TierMenu`.
- **Encore line when "Play encore" is picked at once:** the `EncoreIntro` beat is not written. A line written
  after the encore would read oddly. With "Later", it is queued and arrives as a corner note.
- **Leaving the career with beats pending:** each beat is bound to the save it came from and is applied and
  saved to that slot's file, even if the player went back to the slots page or opened another slot. Its note
  shows only while that same career is open; otherwise it waits in the story history (the Messages tab, piece
  2). If the slot was deleted meanwhile, the beat is dropped and nothing is written back.
- **No duplicate beats:** the queue skips a beat whose kind and venue are already queued or being written. So
  opening a venue whose `TierIntro` is already on its way doesn't ask for a second intro.

## Approaches
One sensible way: a single **story queue** owned by the career runtime (not by any menu). Menus enqueue beats.
The queue runs them in order on copies of the save, applies results on the main thread, and hands each finished
beat to a **notifier** that shows a corner note or a full pop-up depending on its kind.
- Rejected: keeping today's per-menu awaits but making the dialog non-modal. Menus close and reopen (page
  turns, gigs), and their lifetimes would cancel pending beats; ordering across menus would be lost.

## Non-goals
- The Messages tab and the tabs themselves (piece 2).
- Changing story text, prompts, length rules or manager moods.
- Notes outside career (YARG's own menus).

## Left to the builder
- Card size, motion and exact timing.
- How several queued corner notes follow each other (one at a time, never overlapping).
- What Orange opens when two notes have arrived (the latest).
- How pop-ups wait for other YARG dialogs (`CareerDialogs.WaitForNoDialog`).
- Tests for the queue order, the copy-then-apply split, and the "not during a gig" rule.
