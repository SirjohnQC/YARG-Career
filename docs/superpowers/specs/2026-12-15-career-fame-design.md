# Career fame: design

2026-12-15 · status: draft, awaiting owner approval

## Intent

Give the career replay value. Today a band can scrape through every venue on 1–3★ results and never look back.
With fame, scraping by catches up with you: after the encore the road to the next venue stays closed until the
band is famous enough, and the way to get famous is to go back and play songs better. Fame also colours the
story: crowds, reviews and your manager react to a band that keeps barely getting by, or one that's on fire.

## Goals

- Fame comes from **how well** you played, finer than whole stars: a low 3★ and a high 3★ earn different fame.
- Replays pay only the **improvement** over your best on that song (anti-grind).
- The next venue needs enough fame. The wall stands **at the next venue's door**, never in front of an encore.
- The player always sees how much fame they have, how much the next venue needs, and which songs have room
  to grow.
- The story knows the band's reputation, and **your manager** delivers the wall and the call-back.

## Non-goals

- Fame as a currency you spend. That belongs to the Phase 2 money/store work.
- Fame going down. A bad gig costs nothing; only your best counts.
- Any change to YARG's own score screen.
- A separate star-count requirement. The owner first asked for "X fame and Y stars". Since fame is
  calculated from your best stars, a star count would pass or fail along with it, so it was dropped
  (owner agreed by approving approach A).

## Anti-goals (it's a failure if…)

- …raw points decide fame, so long songs become the farm and short songs feel worthless.
- …an existing save gets a venue it already opened locked again.
- …Easy careers hit a wall.
- …a player can't tell why the road is closed or what to replay.

## Rules (decided)

**Who has fame.** Careers on Medium, Hard and Expert. An Easy career plays exactly as today: no meter,
no wall, no fame numbers on screen.

**Exact stars.** YARG already computes fractional stars: the score placed between the song's own star
cutoffs (e.g. 3.87). The score screen has it as `s.Stars` (a float) and today casts it to `int` before
handing it to the career. The career now keeps the float too.

**Song fame.** Each song's fame comes from its **best** exact stars through a steep curve:

    SongFame(stars) = round(100 · (min(stars, 5) / 5)³)

| best stars | 1.0 | 2.0 | 3.0 | 3.5 | 3.87 | 4.0 | 4.5 | 5.0 |
|---|---|---|---|---|---|---|---|---|
| fame | 1 | 6 | 22 | 34 | 46 | 51 | 73 | 100 |

Gold stars (above 5) count as 5. Unplayed and failed-only songs earn 0.

**Band fame** = the sum of `SongFame` over every song in the career, encores included. It is never stored;
it is calculated from the saved bests whenever it's needed (approach A below). "Gap only" falls out of
this for free: a replay changes fame only if it beats the song's best.

**Venue requirement.** To open venue *n* (tier index *n* ≥ 1) the band needs:

    Required(n) = round(SongFame(3.5) · songs in tiers 0..n-1, encores included)

That is, averaging about 3.5★ over everything before the venue just gets you in. With 5 songs + encore per
tier: venue 1 needs 206, venue 2 needs 412, and so on. The garage (tier 0) never needs fame.

**When the wall applies.** Passing an encore for the first time:
- If the band's fame ≥ `Required(next)`, the next venue opens as today (TierCompleted).
- Otherwise the next venue stays locked and the result is a new event, **FameWall**. The tier counts as
  complete (encore passed), and the road to the next venue is drawn closed.
- The last venue's encore completes the career as today. There is no wall after it.

**Breaking through.** Any later passed result that raises fame so the band reaches `Required(n)` for a venue
whose previous encore is passed and which is still locked unlocks it and returns a new event,
**FameReached**. Only one venue can be waiting at a time (you can't pass the encore of a locked venue), so
at most one unlocks per result.

**Old saves.** A song saved before this has no exact best; it counts as its whole-star best (3★ → 3.00).
A venue already unlocked stays unlocked; the wall is only checked when an encore is passed or fame rises.

## Flow details (settled after the builder check; marked *my call* where not the owner's)

- **Replays.** Every unlocked venue stays enterable from the map and every passed song and encore can be
  replayed (true today: the map only checks `Unlocked`). That is the "go back and improve" loop.
- **Order of the wall check.** The encore's own result is saved first; the wall checks fame including it.
- **Two kinds of event, reported side by side** *(my call)*. `RecordAttempt` keeps its progress event
  (None / EncoreUnlocked / TierCompleted / CareerCompleted) and also reports a separate fame event
  (None / Wall / Reached), so a 5th-song pass can both unlock the encore and break a wall. On the first
  encore pass the result is either TierCompleted or (Easy excepted) Wall-instead-of-TierCompleted: the tier
  counts complete but the next one stays locked. The break-through check runs on every pass, including
  replays of an already-passed encore (today that path returns early; it must check fame first).
- **What the player sees** *(my call)*, after the song reaction as today:
  - Wall: venue outro (as today), then the manager-wall moment, then the tour map, with the road drawn closed.
  - Reached: the "+N FAME" stamp is replaced by the manager call-back, then back to the tour map so the
    player sees the road open. If the same result also unlocked an encore, the call-back is told first and the
    encore intro after it (changed while planning: the encore intro can launch the encore, so it goes last).
  - Otherwise the stamp shows on every pass (Medium+), "+0 FAME" included, and the player stays on the setlist.
- **Stamp data** *(my call)*. Before recording, the score screen notes the song's old exact best and the band's
  old fame on `CareerSession` return fields (like the existing return fields); the setlist reads them back.
- **Weak passes** *(my call)*. A pass still counts toward unlocking the encore even if it earns 0 fame
  (e.g. 0.4★). Reputation's "songs passed so far" counts every passed song.
- **Manager.** The story writer already creates a manager at career start; the new moments only need a guard
  that falls back to a generic "your manager" when the cast has none (old or edited saves).

## Song reroll (added and approved 2026-12-15)

- On a venue's setlist, **each song spot gets one reroll, encore included**: swap a song you don't want for
  another. Used is used; the spot's new song can't be rerolled again.
- The replacement is an unused song from the **same difficulty bucket**, picked the way
  `SetlistBuilder.ReplaceMissing` already picks (reuse it, so a venue never gets easier). If the bucket has
  no unused song, the reroll is unavailable for that spot.
- The new song starts unplayed: no pass, no best stars, **no fame**. Fame on the old song is lost.
- **Nothing already earned re-locks.** An open encore or an open next venue stays open even if the swap drops
  fame below the bar or leaves a song unpassed. (The old song's attempts stay in the story history.)
- Rerolls work on **every difficulty**, Easy included.
- *My call:* the save marks the spot as rerolled (a flag on `TierSong`, carried to the replacement). On the
  setlist, the reroll is a help-bar action on the selected song, asking for a confirm that says what you'll
  lose ("Swap this song? Its 46 fame goes with it."). A used spot shows a small "rerolled" mark in Garage
  Days style.

## Story (decided)

- Every story prompt gets the band's **reputation**, a plain word the writer can use for tone. It comes
  from band fame divided by the fame of a 3.5★ average over the songs the band has passed so far:
  *shaky* (< 0.6), *scraping by* (< 0.9), *solid* (< 1.2), *buzzing* (< 1.6), *hot* (≥ 1.6). No word is
  given for Easy careers or before any song is passed. (The cut-offs are the builder's call to tune.)
- Two new story moments, both in **your manager's** voice:
  - **Manager wall** (after FameWall): the next venue won't book you yet; go back and tighten up.
  - **Manager call-back** (after FameReached): the venue called back; you're booked.
- If the cast has no manager yet, the writer adds one the first time either moment is told. Both need
  fallback text for when Ollama is unavailable, like the other moments.

## Screens (decided; mockup approved 2026-12-15)

Mockup: `.superpowers/brainstorm/228803-1797358342/content/fame-screens.html`. Garage Days style throughout.

1. **Tour map.** A hand-labelled FAME meter with a mark at the next venue's requirement and the text
   "412 / 530 · need 118 more for <venue>". The road past a passed encore to a fame-locked venue is drawn red
   and dashed, with a hand-drawn ✕ on the locked venue. Beside it, your manager's latest wall line on a
   taped note. Once every venue is open, the meter shows fame alone, with no requirement mark.
2. **Setlist.** Each song row adds its best exact stars ("3.87★") and its fame ("46 fame") next to the
   existing star icons. Rows with the most room to grow get a hand-written "← room to grow" (the builder
   decides how many, e.g. the lowest one or two below 4★).
3. **After a song.** Back on the career setlist after a passed song, a stamp shows "+29 FAME", the old and new
   best ("3.65★, best was 2.40★"), the fame total and how much is left to the next requirement, plus the
   existing NEW BEST stamp when it applies. Lower than your best: "+0 FAME" with the best beside it.
   If the gain unlocked a venue, the manager call-back is told instead.

None of these appear on Easy careers.

## Approaches

- **A. Calculate fame from saved bests (chosen).** Save each song's best exact stars; recalculate fame
  whenever it's needed; venue requirements are a formula. The gain is new total − old total. Nothing can
  drift, old saves work, and a later curve change re-scores everyone fairly.
- **B. Store a running fame total.** Each result adds its gap to a saved number. It only helps if fame
  later gets sources other than song results, it can drift if a write fails, and a curve change can't
  fix old totals.
- **Fame as spendable currency** was ruled out here: it belongs to the money/store phase.

## Where it touches (from the code as of 22e83dbc / 4ed1603c)

- `YARG.Career/Model/TierSong.cs`: add the best exact stars (float). `AttemptRecord`: add exact stars.
- `YARG.Career/Progression/CareerProgress.cs`: `RecordAttempt` keeps the exact best, checks the wall on
  first encore pass, and checks for a break-through on any pass; new `ProgressEvent` values FameWall and
  FameReached. A new pure fame class (curve, band fame, requirement, reputation) with unit tests.
- `YARG.Career/Progression/CareerFlow.cs`: return steps for the two new events.
- `YARG.Career/Model/StoryMemory.cs` + the story writer, prompt builder, schema and fallback: two new beat
  kinds and the reputation word in every prompt.
- `Assets/Script/Menu/ScoreScreen/ScoreScreenMenu.cs`: pass the float stars (no visible change there).
- `Assets/Script/Career/CareerGigLauncher.cs`: carry exact stars into the attempt.
- `TierMapMenu` (meter, closed road, manager note), `TierMenu` (row fame, after-song stamp, call-back).

## Left to the builder

- Exact layout, sizes and animation of the meter, note and stamp, in Garage Days style.
- Reputation cut-offs and the "room to grow" rule (sensible defaults above).
- Rounding/display (e.g. "3.87★" two decimals).
- Save version handling, as long as old saves load with the rules above.
