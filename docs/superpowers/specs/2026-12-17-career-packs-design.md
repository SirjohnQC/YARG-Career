# Career Packs — Design

Status: draft for owner review (2026-12-17)

## Intent

Today a new career draws its setlist from the **whole library** or a **custom** pick list, and the game
arranges the songs by difficulty. The owner wants a third choice: a **career pack**. A pack is a
hand-curated setlist (venues, mood, songs, encores) written in a plain text file. It can be shared on GitHub
because it holds only artist and title text. No audio or charts are hosted.

The first pack is the owner's **Pop-Punk / Alt Rock / Screamo** tour. It has 8 venues of 4 songs plus 1
encore. Venue 1 is written now; the owner fills in the rest. Players who don't own every song can still play.
Missing songs show as locked spots with links that search chart sites in the browser.

## Goals

- A third song source on the New Career screen: `Pack: <name>`, next to Whole library and Custom. It shows
  how many of the pack's songs are installed and playable.
- Pack files are **plain text and easy to edit by hand outside the game** (format below).
- A pack plays exactly as written: its venue names, mood lines, song order and encores. It is never
  re-sorted by difficulty.
- Missing songs are **locked spots**. They never block progress, and they unlock on their own once the
  player installs the song.
- Each locked spot has search buttons for YARG Charts, Chorus Encore and RhythmVerse, which open the browser.
- The first pack file (Venue 1 filled in), plus a short README section on packs.

## Non-goals

- **No auto-downloader.** The owner dropped it. Nothing is fetched and no site is scraped. Search buttons
  only open a URL in the browser.
- No new venue art. A pack venue named "Skatepark" uses the stock stage art for its slot until art is made
  in a separate project.
- No in-game pack editor.
- No change to Whole library and Custom careers.

## Anti-goals (a failure even if it works)

- A player stuck with no way forward because they don't own a song.
- The game quietly swapping a pack song for a random library song. Today's missing-song refresh and
  reroll both do this, and must not in a pack career.
- A typo in the pack file that crashes the game or silently drops songs. Errors must name the line.
- Any copyrighted audio or chart file in the repo.

## Constraints

- Career mode is five-fret guitar and bass only, and played at one difficulty.
- The career has 3 to 8 venues. Each venue has 4 songs plus 1 encore. The encore unlocks once the 4 songs are
  passed. The next venue unlocks once the encore is passed and the band has enough fame
  (`CareerProgress`, `Fame.Required`).
- Venue art and slots come from `career_tiers.json`. `TierLayout.DefinitionIndices(count)` maps N venues onto
  the 8 stock slots, always garage first and stadium last.
- Saves are JSON (`CareerSave`). Existing saves must load unchanged.

## Approaches considered

**File format** (owner picked A):
- **A. Plain text, one song per line (picked).** Nothing can break from a missing comma or quote, and a bad
  line gets a clear error with its line number. The cost: the game splits artist from title on `" - "`, so a
  name that contains `" - "` needs the `|` form.
- B. Slim JSON. It is the standard for sharing and for other tools. Rejected because one stray comma breaks
  the whole file, and nothing else needs to read the file.
- (The original brief's fat JSON with normalized names and pre-built URLs per song was dropped: the game
  works all of that out itself.)

**Missing songs** (owner picked "locked spots"):
- Block the career until every song is installed. Rejected: too harsh for a shared pack.
- Fill the gaps from the player's library. Rejected: the pack stops being the owner's.
- **Locked spots (picked)**, combined with "skip it for now": a missing song never blocks progress.

**Downloader:** dropped for now (owner).

## The design (owner decisions)

### Pack file format

Location: `StreamingAssets/career/packs/*.txt`. The first pack ships with the mod, and players can drop in
more `.txt` packs.

```
# Lines starting with # are comments. Blank lines are ignored.
pack: Pop-Punk / Alt Rock / Screamo
by: Sirjohn
about: Pop-punk, alt rock and screamo, from the garage to the stadium.

venue: The Suburban Garage
mood: Easy, bouncy, garage-band energy. Warming up on chords and simple rhythms.
Good Charlotte - The Anthem
Bowling for Soup - Girl All the Bad Guys Want
The Starting Line - The Best of Me
Simple Plan - I'm Just a Kid
encore: Neck Deep - December (Again) (feat. Mark Hoppus) | Neck Deep - December (Again)
```

- `pack:` is required, once, before the first venue. `by:` and `about:` are optional.
- `venue:` starts a venue. `mood:` (optional, one line) describes it. The manager's story uses the venue name
  and mood the same way it uses `Name` and `Theme` today.
- A song line is `Artist - Title`, split on the **first** `" - "` (space, hyphen, space).
- `|` separates other spellings: `Artist - Title | Other Artist - Other Title`. All spellings match the same spot.
- `encore:` marks the venue's encore.
- Each venue needs exactly **4 songs + 1 encore**. A pack needs **3 to 8 venues**, so an unfinished pack can be
  tested once it has 3 venues.
- Keys are case-insensitive. Spaces around values are trimmed.
- **Errors:** an invalid pack is not offered, and its reason is logged as `packname.txt line 12: venue "X"
  has 5 songs (needs 4 + encore)`. If any pack fails, the New Career screen shows one line such as "1 pack
  could not be read: see log". Other packs still load.

### Matching songs to the library

- A spot matches an installed song when the artist and title both match any of its spellings. Matching
  ignores case, punctuation, extra spaces and accents, and treats `&` and `and` as equal. Tests pin the exact
  rule. Example: "Im Just a Kid" matches "I'm Just a Kid".
  *(Claude's call)* Matching is lenient. It also ignores a `(feat. …)` / `[feat. …]` / `ft.` part and a
  leading "The " on the artist name. The `|` spellings are for real differences, such as a renamed song or a
  band spelled differently.
- The song must be **playable for this career**: it has a part for the career's instrument at the career's
  difficulty, i.e. it is in the library's eligible list. A song installed without a bass chart, on a bass
  career, counts as missing.
- **Rechecks:** missing spots are matched again each time the career opens, where today's missing-song
  refresh runs. A newly installed song unlocks on its own.

### Playing a pack career

- Venues map onto the stock art slots with the same layout as today: N venues use
  `TierLayout.DefinitionIndices(N)`. The pack's name and mood replace the stock `Name` and `Theme`.
- Each spot is pinned to its pack song. **No reroll** in pack careers (the reroll button is hidden or
  disabled), and **no random replacement** of missing or deleted songs.
- **Missing songs don't block** (owner choice "skip it for now"):
  - A venue's encore opens once every *installed* song in it is passed. If all 4 are missing, it opens at once.
  - If the encore is missing, the venue counts as complete once its encore would have opened.
  - The fame needed for a venue counts only the installed songs before it, so a missing song never leaves
    the band short of fame.
  - A missing song can still be played once it is installed, and it earns fame then.
  - An unlocked venue never locks again when more songs get installed.
  - *(Claude's call)* The fame bar is worked out live each time from the spots that are installed now. It is
    not frozen. Installing a song can raise the bar for a venue that is still waiting, but that song also
    becomes playable for fame, and venues already unlocked stay unlocked.
  - *(Claude's call)* A venue with a missing encore is complete once every installed song in it is passed.
    That completion sticks, like today's `CompletedKept`: installing the encore later makes it playable but
    never re-opens the venue as incomplete.
  - *(Claude's call)* A pass belongs to the **spot** (venue + position), not to one chart's hash. If the
    player swaps in a different chart, or deletes and reinstalls the song, the pass and best stars stay.
- Locked spot on the venue screen:
  ```
   3. The Starting Line – The Best of Me      🔒 not installed
      [ YARG Charts ]  [ Chorus Encore ]  [ RhythmVerse ]
  ```
  Each button opens the browser on that site's search for `Artist Title`.

### New Career screen

```
Songs:  < Whole library | Custom | Pack: Pop-Punk / Alt Rock / Screamo >
        31 of 40 songs ready — 9 will be locked until you install them
```

Cycling Songs goes through Whole library, Custom, then each valid pack in name order. The count is for the
current instrument and difficulty, and it updates when either changes.

**Start gate (owner decision):** a pack career can start only once **all 5 songs of the first venue (4 + encore)
are installed and playable**. Until then, Start is disabled and the screen says why, e.g. "Install the 2
missing Garage songs to start". It lists those songs with their search buttons. After the start, gaps in later
venues are skipped as described above. The first venue's songs are pinned at creation, so a song deleted
later becomes a locked spot like any other.

### Repo and README

- The pack lives at `Assets/StreamingAssets/career/packs/poppunk-altrock-screamo.txt`. It holds text only.
- The README gets a "Career packs" section covering:
  - how to choose a pack and where to add more;
  - the file format in short;
  - that no audio or charts are hosted;
  - that missing songs show search buttons for the three sites.

## Left to the builder

- The save shape for a pack spot: for example `TierSong` gains the pack's spellings and an empty
  `SongHash` while missing, and `CareerSave` records that it is a pack career and which pack. Old saves
  must load as non-pack careers.
- Whether the career keeps a copy of the pack's spots in the save, so that later edits to the `.txt` don't
  reshuffle a running career. **Recommended: copy at creation.** A running career doesn't change when the file
  is edited.
- The exact search URL for each site. Verify each one against the live site. If a site has no search URL, open
  its home page.
- Which chart to pick when several installed charts match one spot. Pick a stable choice; the game must
  never re-pick it on each open.
- Whether pack matching ignores the library's 10-minute song cap.
- How the locked row and its three buttons fit the existing Garage Days setlist row style.
