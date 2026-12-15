# Career: pick your own songs + a visible Fame button

Date: 2026-12-15 · Branch `career` · Status: awaiting owner approval

## Intent

The owner wants to start a career from **songs they choose**. The game still builds the venues from those songs, sorted by difficulty and shuffled within each venue, just as it does now with the whole library. The picking happens **inside the career's own Garage Days pages**, not in YARG's song browser. Owner, verbatim: "when we keep YARG it breaks the immersion".

Second, the Fame page should be reachable from a **visible button on the tour map**, not only through the Blue key.

## Goals

- New Career offers a choice: build from the whole library (today's behavior) or from songs you pick.
- A song picker page in the Garage Days paper style. You scroll your songs and tick them, and a counter shows how many you have picked and how many venues that makes. It works with a guitar controller, a keyboard and a mouse.
- A career built from picked songs only ever uses those songs. That covers the first build, rerolls, and songs that went missing and need replacing. (The fame page's "where to get more" list already uses only the career's own songs.)
- The tour map shows a clickable Fame button.

## Non-goals

- Changing how difficulty is scored or how venues are laid out (`SetlistBuilder` and `TierLayout` stay as they are).
- Editing the song list of a career that already exists.
- Using or editing YARG playlists.
- Picking which song goes to which venue. The game decides that by difficulty.

## Anti-goals

- Leaving the career's look for a YARG screen while picking.
- A list that stutters or takes seconds to open on a big library (thousands of songs).
- A picked career that quietly falls back to songs you didn't pick.

## Approaches considered

- **A. Use a YARG playlist.** Cheap, and it reuses YARG's search. *Rejected by the owner*: building the list means going into YARG's browser, which breaks immersion.
- **B. A checklist page inside career creation (chosen).** It stays in the career's look, at the cost of building a new list page.

## Design

### New Career page

- A new row, **SONGS**, under INSTRUMENT, with two choices: `WHOLE LIBRARY` and `PICK MY OWN`. Left/Right switches between them, the same way the difficulty row does.
- When `PICK MY OWN` is chosen, the row reads `PICK MY OWN · 23 picked`. Pressing Green on the row opens the picker.
- Before the picker opens, the library is scored for the chosen instrument and difficulty, with today's "Scoring your library…" progress bar. The picker only lists songs the career could actually use: charted for that instrument and difficulty, and 10 minutes or shorter.
- START with `PICK MY OWN` and fewer than 15 eligible picks shows a message: "Pick at least 15 songs. You have N." No career is created.

### Song picker page (Garage Days style)

- A paper "setlist sheet" with a windowed list of about 12 visible rows. Rows are reused as you scroll, so a big library stays smooth.
- Each row shows a tick box, *Title — Artist*, and a small difficulty mark (1 to 5 dots from the difficulty score). The dots let you see what you're adding.
- Songs are sorted by artist, then title.
- Controls:
  - Up/Down moves one row (with auto-repeat).
  - Left/Right jumps one page.
  - Green ticks or unticks the song.
  - Yellow opens **Search**: the same text dialog the band name uses. It filters by title or artist, and an empty search clears the filter.
  - Blue switches to **Show picked only** and back.
  - Red goes back to New Career, keeping the picks.
  - A mouse click on a row ticks it, and the mouse wheel scrolls.
- A header counter reads: `23 picked · 4 venues`. Under 15 it reads `12 picked · need 15`. At 40 or more it adds `· extras used for rerolls`.
- The highlighted song plays its preview, as on the setlist page (reusing `SetlistPreview`).
- The quiet list tick sound plays when moving. A ticked song gets the existing stamp or confirm sound.

### Remembering picks

- Your last picks (song hashes) are kept in a small file next to the career saves. The next PICK MY OWN starts with them already ticked, so a second career doesn't mean ticking 40 songs again.
- Changing the instrument or difficulty keeps the picks. Songs that aren't eligible for the new choice are hidden and not counted.

### The career save

- `CareerSave` gets `SongPool`: a list of song hashes. `null` means the whole library, and old saves load as `null`.
- One shared filter applies the pool everywhere the service asks for eligible songs: create, refresh-missing and reroll.
- Building, rerolling and replacing keep their current rules, run on the filtered list. A small pool can leave no spare songs. A reroll then says no song is free, which is already handled.

### Fame button on the tour map

- A Garage Days tag reading **FAME**, pinned next to the fame meter. Clicking it opens the Fame page, the same as Blue.
- The fame meter itself is also clickable.
- Like today's Blue key, it appears only on Medium and above, and it ignores clicks while the map is busy.

## Left to the builder

- Exact positions, sizes and paper art for the picker and the Fame tag.
- The scroll and row-reuse code.
- Where the picks file lives and what it's called, as long as it sits beside the career saves.
- The difficulty dot thresholds. Use quintiles of the scored list.

## Testing

- Pure-logic tests in `YARG.Career.UnitTests`:
  - The pool filter (null means everything; a list means only its hashes).
  - The picker's counting and venue math, including the 15 and 40 thresholds.
  - Search filtering, sorting and difficulty dots.
  - Picks-file load/save, including a missing or corrupt file.
  - Old saves load with `SongPool == null`.
  - Create, reroll and refresh with a pool never pick outside it.
- Unity: compile and build. The owner playtests the picker feel and the Fame tag.
