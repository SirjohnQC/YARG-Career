# Career Packs Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add "career packs" as a third song source for new careers. A pack is a hand-written setlist in a plain-text file. It has 3–8 venues, each with 4 songs and an encore. Songs the player doesn't have show as locked spots with chart-site search buttons.

**Architecture:**
- Parsing, name matching, tier building, readiness and the missing-spot progress rules all go in the pure `YARG.Career` library under a new `Packs/` folder, with NUnit tests.
- The save copies each spot's spellings at creation, so re-matching never needs the pack file again.
- The Unity side only adds three things:
  - loading the packs from `StreamingAssets/career/packs`
  - the Songs selector and start gate on the New Career screen
  - locked rows on the tier menu

**Tech Stack:** C# (netstandard lib + NUnit via `dotnet test`), Unity 6000.3.5f2 menus (GarageDays UI kit), Newtonsoft JSON saves.

**Spec:** `docs/superpowers/specs/2026-12-17-career-packs-design.md`

## Global Constraints

- Pack files live at `Assets/StreamingAssets/career/packs/*.txt`. Each file holds one pack, and players may add more.
- **Format rules:**
  - `#` starts a comment and blank lines are ignored.
  - Keys are case-insensitive and values are trimmed.
  - `pack:` is required, once, before the first `venue:`. `by:` and `about:` are optional.
  - `venue:` starts a venue, and `mood:` is optional.
  - A song line is `Artist - Title`, split on the FIRST `" - "`. `|` separates other full spellings. `encore: <song line>` is the encore.
  - Each venue needs exactly 4 songs + 1 encore. A pack needs 3–8 venues.
- **Errors:**
  - A bad pack is not offered.
  - The log line is `<file name> line <n>: <reason>`.
  - The New Career screen shows `1 pack could not be read: see log` (or `N packs could not be read: see log`).
- **Matching:**
  - It ignores case, punctuation, extra spaces and accents.
  - `&` equals `and`.
  - It ignores `(feat. …)`, `[feat. …]` and trailing `feat.`/`ft.`/`featuring …` credits, and a leading `The ` on the artist.
  - Only songs in the library's eligible list for the career's instrument and difficulty count.
- **Pack careers:**
  - No reroll and no random replacement of songs.
  - Missing spots are re-matched every time the career opens.
  - A pass belongs to the spot, not to a chart hash.
  - Unlocked venues never re-lock.
- **Start gate:** all 5 songs of the first venue must be installed and playable. Otherwise Start says `Install the N missing <venue> songs to start` and lists them with their search buttons.
- **Readiness line:** `31 of 40 songs ready — 9 will be locked until you install them`, for the current instrument and difficulty.
- **Saves:**
  - Old saves load unchanged, as non-pack careers.
  - `CareerSave.Version` stays 1.
- **Non-goals:** no downloader, no new venue art, no in-game editor.
- **Hard limits:**
  - Never push to origin.
  - Do not commit the pre-existing Garage/Venue working-tree files (BackgroundManager.cs, CharacterManager.cs, VenueLoader.cs, untracked Garage*, `Tools/`).
- **Test command:** `dotnet test YARG.Career/YARG.Career.UnitTests`, run from `D:/YARG-Career/YARG`.

## Review Focus

- **A spot with an empty `SongHash` reaching code that looks songs up by hash.** This covers SetlistPreview, CareerGigLauncher, FameMenu, GigReport and `CareerProgress.Record`. Expected: it is never played, previewed or crashed on. It shows as locked, with 0 fame. *(Task 3 tests `Record` rejecting an empty hash. Task 5 guards the menus.)*
- **A pack career opened after the player installs or removes charts.** Expected: newly installed spots become playable. Removed charts become locked again but keep their pass and stars. An open encore stays open, and a complete venue stays complete. *(Task 3: `Rematch_*` tests.)*
- **A venue where every spot is missing, unlocked by the previous venue's completion.** Expected: it counts as complete at once and the next venue unlocks (subject to fame), so the career isn't stuck. *(Task 3: `Settle_CascadesThroughEmptyVenue`.)*
- **A pack file with Windows line endings, a UTF-8 BOM, tabs, or `Encore:` in any case.** Expected: it parses. *(Task 1: `Parse_ToleratesBomCrlfAndCase`.)*
- **The same chart matching two spots, or several charts matching one spot.** Expected: the choice is stable (the lowest hash, ordinal). A duplicate does not crash. *(Task 2: `Find_PicksLowestHashWhenSeveralMatch`.)*

---

## File Structure

| File | Responsibility |
|------|----------------|
| `YARG.Career/YARG.Career/Packs/CareerPack.cs` (create) | Pack model: `CareerPack`, `PackVenue`, `PackSong`, `PackSpelling` |
| `YARG.Career/YARG.Career/Packs/PackParser.cs` (create) | Text → `CareerPack`, or a line-numbered error |
| `YARG.Career/YARG.Career/Packs/SongMatch.cs` (create) | Name normalization and finding a spot's chart in the eligible list |
| `YARG.Career/YARG.Career/Packs/PackTiers.cs` (create) | Building tiers from a pack, readiness / start gate, re-matching a save |
| `YARG.Career/YARG.Career/Packs/ChartSearch.cs` (create) | Search URL per chart site |
| `Model/CareerSave.cs`, `Model/TierSong.cs` (modify) | `PackName`/`PackFile`; `Spellings` and `IsInstalled` |
| `Progression/CareerProgress.cs`, `Progression/Fame.cs` (modify) | Missing-spot rules, `Settle` |
| `Setlist/SetlistBuilder.cs`, `CareerService.cs` (modify) | No reroll for packs; pack create and refresh |
| `Assets/Script/Career/CareerPacks.cs` (create) | Loads and parses pack files from StreamingAssets, logs errors |
| `Assets/Script/Career/Menus/NewCareerMenu.cs`, `TierMenu.cs`, `FameMenu.cs`, `SetlistPreview.cs` (modify) | UI |
| `Assets/StreamingAssets/career/packs/poppunk-altrock-screamo.txt` (create) | The first pack |
| `README.md` (modify) | "Career packs" section |

Tests go in `YARG.Career/YARG.Career.UnitTests/Packs/` (new folder) and in the existing `Progression/` and `CareerServiceTests.cs` files.

---

### Task 1: Pack model and parser

**Files:**
- Create: `YARG.Career/YARG.Career/Packs/CareerPack.cs`, `YARG.Career/YARG.Career/Packs/PackParser.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Packs/PackParserTests.cs`

**Interfaces:**
- Produces:
  - `class PackSpelling { string Artist; string Title; }`. Public fields, Newtonsoft-serializable; it is also stored in saves.
  - `class PackSong { List<PackSpelling> Spellings; }`. `Spellings[0]` is the display spelling.
  - `class PackVenue { string Name; string Mood; List<PackSong> Songs; PackSong Encore; }`. `Mood` is null when absent.
  - `class CareerPack { string Name; string By; string About; string FileName; List<PackVenue> Venues; }`
  - `static class PackParser`:
    - `const int SongsPerVenue = 4, MinVenues = 3, MaxVenues = 8;`
    - `static PackParseResult Parse(string fileName, string text)`
  - `class PackParseResult { CareerPack Pack; string Error; bool Ok => Pack != null; }`. `Error` is formatted `"{fileName} line {n}: {reason}"`. Errors about the whole file use the last line number + 1, or `line 1` for an empty file.

- [ ] **Step 1: Write the failing tests** in `PackParserTests`:
  - `Parse_ReadsHeaderVenuesSongsAndEncore`:
    - Input: a 3-venue pack with `pack: Test`, `by: Me`, `about: x`, and each venue with `mood:`, 4 songs and an encore.
    - Assert `Pack.Name == "Test"`, `By == "Me"` and `Venues.Count == 3`.
    - Assert `Venues[0].Songs[1].Spellings[0].Artist == "Bowling for Soup"` and `.Title == "Girl All the Bad Guys Want"`.
    - Assert `Venues[0].Encore` is not null, and `FileName == "t.txt"`.
  - `Parse_SplitsOnFirstDashOnly`: `A - B - C` → Artist `A`, Title `B - C`.
  - `Parse_PipeGivesAlternateSpellings`: `Taking Back Sunday - MakeDamnSure | Taking Back Sunday - Make Damn Sure` → 2 spellings, the second titled `Make Damn Sure`.
  - `Parse_ToleratesBomCrlfAndCase`:
    - Input: `"\uFEFFPACK: X\r\nVenue: V\r\n\tEncore:  a - b \r\n"` plus the songs.
    - Assert it parses and the encore title is `b`.
  - `Parse_IgnoresCommentsAndBlankLines`.
  - `Parse_Errors`, as `[TestCase]` rows of (text, expected error). Each one asserts `Ok == false` and `Error == expected`:
    - A song before any `venue:` → `t.txt line 2: song before any venue:`
    - A missing `pack:` → `t.txt line 1: pack: is required before the first venue:`
    - A second `pack:` → `t.txt line N: pack: appears twice`
    - A line with no `" - "` → `t.txt line N: expected "Artist - Title"`
    - An empty artist or title → the same message
    - An unknown key `stage: x` → `t.txt line N: unknown key "stage"`
    - A venue with 3 songs → `t.txt line N: venue "V" needs 4 songs, has 3`, reported at the venue's own `venue:` line
    - A venue with 2 encores → `t.txt line N: venue "V" has a second encore:`
    - A venue without an encore → `t.txt line N: venue "V" needs an encore:` (at its `venue:` line)
    - 2 venues → `t.txt line N: a pack needs 3 to 8 venues, has 2`
    - 9 venues → the same message, with `has 9`

- [ ] **Step 2: Run the tests and check that they fail**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter PackParserTests`
Expected: compile failure (`PackParser` not defined)

- [ ] **Step 3: Implement the model and `PackParser.Parse`**

Strip a leading BOM. Split on `\n` and trim `\r`. A line is a key line when it matches `^(pack|by|about|venue|mood|encore)\s*:` (case-insensitive). Any other `word:` prefix, where the word has no spaces and the line has no `" - "` before the colon, is an unknown key. Every other non-comment line is a song line.

- [ ] **Step 4: Run the tests and check that they pass**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter PackParserTests`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add YARG.Career/YARG.Career/Packs YARG.Career/YARG.Career.UnitTests/Packs
git commit -m "feat(career): career pack text format parser"
```

---

### Task 2: Song matching

**Files:**
- Create: `YARG.Career/YARG.Career/Packs/SongMatch.cs`
- Test: `YARG.Career/YARG.Career.UnitTests/Packs/SongMatchTests.cs`

**Interfaces:**
- Consumes: `PackSong`, `PackSpelling` (Task 1); `ScoredSong` (`Hash`, `Title`, `Artist`, `Year`, `LengthSeconds`, `Score`).
- Produces:
  - `static string SongMatch.NormalizeTitle(string)`
  - `static string SongMatch.NormalizeArtist(string)`
  - `static ScoredSong SongMatch.Find(IReadOnlyList<PackSpelling> spellings, SongIndex index)`. Returns null when nothing matches.
  - `class SongIndex { SongIndex(IReadOnlyList<ScoredSong> eligible); }`. It is built once per eligible list: a dictionary keyed by `NormalizeArtist + "\u0001" + NormalizeTitle`, whose values are lists sorted by `Hash` (ordinal).
- My call: the 10-minute cap does NOT apply to packs. A hand-picked song is wanted even when long.

- [ ] **Step 1: Write the failing tests** in `SongMatchTests`:
  - `NormalizeTitle` cases (`[TestCase(input, expected)]`):
    - `"Sugar, We're Goin Down"` → `"sugar were goin down"`
    - `"Sugar, We’re Goin' Down"` → `"sugar were goin down"` (both apostrophe kinds are deleted, not turned into spaces)
    - `"December (Again) (feat. Mark Hoppus)"` → `"december again"`
    - `"King for a Day [feat. Kellin Quinn]"` → `"king for a day"`
    - `"Café  Ñandú"` → `"cafe nandu"`
    - `"Rock & Roll"` → `"rock and roll"`
    - `"What's My Age Again?"` → `"whats my age again"`
  - `NormalizeArtist` cases:
    - `"The Used"` → `"used"`
    - `"blink-182"` → `"blink 182"`
    - `"Neck Deep ft. Mark Hoppus"` → `"neck deep"`
    - `"Neck Deep featuring Mark Hoppus"` → `"neck deep"`
    - `"Theory of a Deadman"` → `"theory of a deadman"` (only the whole word `the` is dropped)
  - `Find_MatchesAnySpelling`: the library has `Taking Back Sunday - Make Damn Sure`. Spellings `[MakeDamnSure, Make Damn Sure]` find it.
  - `Find_ReturnsNullWhenAbsent`.
  - `Find_PicksLowestHashWhenSeveralMatch`: hashes `"b2"` and `"a1"` with the same names → returns `"a1"`, whatever the input order.
  - `Find_IgnoresLengthCap`: a 900-second song is still found.

- [ ] **Step 2: Run the tests and check that they fail**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter SongMatchTests`
Expected: compile failure

- [ ] **Step 3: Implement `SongMatch` and `SongIndex`**

Normalization order:
1. Lowercase with the invariant culture.
2. FormD, then drop `NonSpacingMark` characters.
3. Remove bracketed `(feat…)` / `[feat…]` / `(ft…)`.
4. Cut a trailing `\s(feat\.?|ft\.?|featuring)\s.*$`.
5. Replace `&` with ` and `.
6. Delete `'` and `’`.
7. Turn every other non-letter-or-digit into a space.
8. Collapse spaces and trim.

Steps 3 and 4 apply to both artist and title. The artist also drops a leading `the `.

- [ ] **Step 4: Run the tests and check that they pass**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter SongMatchTests`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add YARG.Career/YARG.Career/Packs/SongMatch.cs YARG.Career/YARG.Career.UnitTests/Packs/SongMatchTests.cs
git commit -m "feat(career): lenient song name matching for packs"
```

---

### Task 3: Pack tiers, save shape and missing-spot progress

**Files:**
- Create: `YARG.Career/YARG.Career/Packs/PackTiers.cs`
- Modify:
  - `Model/CareerSave.cs`
  - `Model/TierSong.cs`
  - `Progression/CareerProgress.cs` (`IsEncoreUnlocked`, `IsTierComplete`, `Record`)
  - `Progression/Fame.cs` (`Required`)
  - `Setlist/SetlistBuilder.cs` (`CanReroll`)
- Test:
  - `YARG.Career/YARG.Career.UnitTests/Packs/PackTiersTests.cs`
  - `YARG.Career/YARG.Career.UnitTests/Progression/PackProgressTests.cs`

**Interfaces:**
- Consumes:
  - `CareerPack`, `PackSong` (Task 1)
  - `SongIndex`, `SongMatch.Find` (Task 2)
  - `TierDefinition`
  - `TierLayout.DefinitionIndices(int)`
- Produces:
  - **`CareerSave`:**
    - `string PackName` (null = not a pack career)
    - `string PackFile`
    - `[JsonIgnore] bool IsPack => PackName != null`
  - **`TierSong`:**
    - `List<PackSpelling> Spellings` (null on non-pack saves)
    - `[JsonIgnore] bool IsInstalled => !string.IsNullOrEmpty(SongHash)`
    - A missing spot has `SongHash = ""` and `Title`/`Artist` from `Spellings[0]`.
  - **`PackTiers`:**
    - `static List<CareerTier> Build(CareerPack pack, IReadOnlyList<TierDefinition> defs, SongIndex index)`
      - Venue i uses `defs[TierLayout.DefinitionIndices(n)[i]]` for `DefinitionIndex` and `VenueFile`.
      - `Name` = venue name, and `Theme` = `Mood ?? def.Theme`.
      - Tier 0 is `Unlocked`.
    - `static PackReadiness Readiness(CareerPack pack, SongIndex index)`
    - `class PackReadiness { int Ready; int Total; List<PackSong> MissingFirstVenue; bool CanStart => MissingFirstVenue.Count == 0; }`
    - `static string ReadinessText(PackReadiness r)`
      - Wording: `"{Ready} of {Total} songs ready — {Total-Ready} will be locked until you install them"`
      - With nothing missing: `"All {Total} songs ready"`
    - `static string StartGateText(PackReadiness r, string venueName)` → `"Install the {n} missing {venueName} songs to start"`. With n == 1: `"Install the missing {venueName} song to start"`.
    - `static int Rematch(CareerSave save, SongIndex index)`
      - First it freezes earned state: for every tier, `IsEncoreUnlocked` → `EncoreKeptOpen = true`, and `IsTierComplete` → `CompletedKept = true`.
      - Then, for every spot with `Spellings != null`, it re-finds the chart.
        - A found chart sets hash, title, artist, year and score.
        - A spot that is not found gets `SongHash = ""` and its title/artist reset from `Spellings[0]`.
        - `Passed`, `BestStars`, `BestExactStars` and `BestAccuracy` are always kept.
      - Returns the number of spots whose installed state changed.
  - **`CareerProgress`:**
    - `IsEncoreUnlocked(t) = t.EncoreKeptOpen || (t.Songs.Count > 0 && t.Songs.Where(s => s.IsInstalled).All(s => s.Passed))`
    - `IsTierComplete(t) = t.CompletedKept || (IsEncoreUnlocked(t) && t.Encore != null && (t.Encore.Passed || !t.Encore.IsInstalled))`
    - `Record` throws `ArgumentException` when `a.SongHash` is null or empty.
    - `Record`'s first-completion branch is triggered by `!tierWasComplete && IsTierComplete(tier)`. It covers an encore pass AND the last installed song of a venue with a missing encore. When that happens with a missing encore, set `tier.CompletedKept = true`.
    - After it unlocks the next tier, it calls `Settle`.
    - `static int Settle(CareerSave save)`: for i in order, if tier i is unlocked and complete, tier i+1 is locked, and fame allows it (`!Fame.Applies(save) || Fame.BandFame(save) >= Fame.Required(save, i+1)`), unlock i+1. Repeat in one pass. Returns the count unlocked.
  - **`Fame.Required`:** counts only `IsInstalled` songs and encores in earlier tiers. Stock saves are unchanged, because every stock spot is installed.
  - **`SetlistBuilder.CanReroll`:** returns false when `save.IsPack`.

- [ ] **Step 1: Write the failing tests**

`PackTiersTests`, with a 3-venue pack and an eligible list where some songs are present:
- `Build_MapsVenuesOntoStockSlots`: 3 venues → `DefinitionIndex` matches `TierLayout.DefinitionIndices(3)`. Names and themes come from the pack, and `Theme` falls back to the stock theme when there is no mood.
- `Build_MissingSpotHasEmptyHashAndPackSpelling`.
- `Build_OnlyFirstTierUnlocked`.
- `Readiness_CountsReadyAndFirstVenueMissing`: 15 spots, 12 ready, 2 missing in venue 1 → `Ready == 12`, `Total == 15`, `MissingFirstVenue.Count == 2` and `CanStart == false`.
- `ReadinessText_Wording`: `"31 of 40 songs ready — 9 will be locked until you install them"`.
- `StartGateText_Wording`:
  - `"Install the 2 missing The Suburban Garage songs to start"`
  - `"Install the missing The Suburban Garage song to start"`
- `Rematch_InstallsNewlyAddedSong`: returns 1, and the spot now has the hash.
- `Rematch_RemovedChartKeepsPassAndStars`: the spot becomes `SongHash == ""`, `Passed` stays true and `BestStars` is unchanged.
- `Rematch_KeepsEncoreOpenAndVenueComplete`:
  - The encore was open because its venue's only installed songs were passed.
  - After a new song installs, `IsEncoreUnlocked` is still true.
  - The same holds for a complete venue.

`PackProgressTests`:
- `EncoreOpensWhenInstalledSongsPassed`: 2 of 4 installed, both passed → the encore is unlocked.
- `EncoreOpensAtOnceWhenAllSongsMissing`.
- `MissingEncore_VenueCompletesOnLastInstalledPass`:
  - `Record` on the last installed song returns `ProgressEvent.TierCompleted` on an Easy save (fame doesn't apply).
  - The next tier is unlocked and `CompletedKept` is true.
- `MissingEncore_FameWallStillApplies`: on a Medium save with low stars → `FameEvent.Wall`, and the next tier stays locked.
- `Settle_CascadesThroughEmptyVenue`: venue 2 is entirely missing. Completing venue 1 unlocks venues 2 and 3 (Easy).
- `Record_RejectsEmptyHash`.
- `FameRequired_CountsInstalledOnly`: tier 0 has 3 installed + an installed encore → `Required(save, 1) == round(Curve(3.5) * 4)`.
- `CanReroll_FalseForPack`.
- `OldSaveJson_LoadsAsNonPack`: deserialize a save JSON without the new fields through `CareerStore` → `IsPack == false`, and `Spellings` is null.

- [ ] **Step 2: Run the tests and check that they fail**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter "PackTiersTests|PackProgressTests"`
Expected: compile failure

- [ ] **Step 3: Implement** the members listed under Produces. Build the TierSong for a found chart with the same field mapping as `SetlistBuilder.ToTierSong`, plus `Spellings`.

- [ ] **Step 4: Run the whole suite** (the progress rules touch every career)

Run: `dotnet test YARG.Career/YARG.Career.UnitTests`
Expected: all pass (420 existing + new)

- [ ] **Step 5: Commit**

```bash
git add YARG.Career/YARG.Career YARG.Career/YARG.Career.UnitTests
git commit -m "feat(career): pack tiers, missing spots and re-matching"
```

---

### Task 4: Service wiring and chart-site search URLs

**Files:**
- Modify: `YARG.Career/YARG.Career/CareerService.cs`
- Create: `YARG.Career/YARG.Career/Packs/ChartSearch.cs`
- Test:
  - `YARG.Career/YARG.Career.UnitTests/CareerServiceTests.cs`
  - `YARG.Career/YARG.Career.UnitTests/Packs/ChartSearchTests.cs`

**Interfaces:**
- Consumes: everything in Task 3.
- Produces:
  - `CreateResult.FirstVenueMissing` (a new enum value).
  - `CareerService.CreateAsync(..., IReadOnlyCollection<string> songPool = null, CareerPack pack = null)`
    - With a pack:
      - Use the unfiltered eligible list, build a `SongIndex`, and check `PackTiers.Readiness(...).CanStart`. If it fails, return `(FirstVenueMissing, null)`.
      - Otherwise `tiers = PackTiers.Build(...)`, and the save gets `PackName = pack.Name`, `PackFile = pack.FileName` and `SongPool = null`.
  - `CareerService.RefreshTierAsync`
    - When `s.IsPack`: always score, then `PackTiers.Rematch` → `CareerProgress.Settle`. Save if either changed anything.
    - Return the Rematch count.
    - It never calls `ReplaceMissing`.
  - `CareerService.PackReadinessAsync(CareerPack pack, Instrument, CoreDifficulty, IProgress<float>, CancellationToken)` → `Task<PackReadiness>`
  - `enum ChartSite { YargCharts, ChorusEncore, RhythmVerse }`
  - `static string ChartSearch.Url(ChartSite site, string artist, string title)`
  - `static string ChartSearch.SiteName(ChartSite)`: `"YARG Charts"`, `"Chorus Encore"`, `"RhythmVerse"`

- [ ] **Step 1: Verify the search URLs on the live sites before writing tests.** Use the web-fetch agent and send no personal data. For each site, find the URL that shows search results for a query. Candidates to check:
  - Chorus Encore: `https://www.enchor.us/?search=<q>`
  - RhythmVerse: `https://rhythmverse.co/songfiles/game/all?text=<q>` (or whatever the site's search form produces)
  - "YARG Charts": find the community chart index the YARG site links to.

  Record what you find in the ledger as a `Ruling:`. A site with no working search URL uses its home page.

- [ ] **Step 2: Write the failing tests**
  - `ChartSearchTests.Url_EscapesQuery`: `Url(ChorusEncore, "Fall Out Boy", "Sugar, We're Goin Down")` equals the verified pattern, with `Uri.EscapeDataString("Fall Out Boy Sugar, We're Goin Down")` in it. Add one case per site.
  - `CareerServiceTests`:
    - `CreatePack_FirstVenueMissing_ReturnsFirstVenueMissing` (nothing is saved)
    - `CreatePack_Ok_SavesPackNameAndSpots` (`IsPack`, 3 tiers, missing later spots have an empty hash)
    - `RefreshPack_InstallsAddedSongAndNeverReplaces`: add a song to `FakeLibrary.Songs` → it returns 1. A still-missing spot keeps its empty hash and is not filled with a random song.
    - `RerollAsync_PackReturnsFalse`

- [ ] **Step 3: Run the tests and check that they fail**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter "ChartSearchTests|CareerServiceTests"`
Expected: compile failure

- [ ] **Step 4: Implement** the members listed under Produces.

- [ ] **Step 5: Run the whole suite**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests`
Expected: all pass

- [ ] **Step 6: Commit**

```bash
git add YARG.Career/YARG.Career YARG.Career/YARG.Career.UnitTests
git commit -m "feat(career): create and refresh pack careers; chart search links"
```

---

### Task 5: Unity UI — loading packs, New Career songs source, locked rows

**Files:**
- Create: `Assets/Script/Career/CareerPacks.cs` (+ `.meta` generated by Unity on build)
- Modify:
  - `Assets/Script/Career/Menus/NewCareerMenu.cs` (Songs selector ~265–303, `Create()` ~384–460)
  - `Assets/Script/Career/Menus/TierMenu.cs` (reroll entry :127, `Render` :184–241, `AddSong` :247, `Play` :616, `RefreshSongs` :578)
  - `Assets/Script/Career/Menus/SetlistPreview.cs` (`Play` :26)
  - `Assets/Script/Career/Menus/FameMenu.cs`

**Interfaces:**
- Consumes:
  - `PackParser.Parse`
  - `CareerService.CreateAsync(..., pack)`
  - `PackReadinessAsync`
  - `PackTiers.ReadinessText` and `StartGateText`
  - `CreateResult.FirstVenueMissing`
  - `ChartSearch.Url` and `SiteName`
  - `TierSong.IsInstalled`
  - `CareerSave.IsPack`
  - `StoryPanel`'s `CareerDialogs.ChoiceAsync(title, message, ct, params string[] options)`
- Produces:
  - `static class CareerPacks`:
    - `static IReadOnlyList<CareerPack> Load(out int failed)` reads `Path.Combine(Application.streamingAssetsPath, "career", "packs", "*.txt")`. It sorts packs by `Name` (ordinal, ignoring case) and logs each error via `YargLogger.LogWarning("Career pack: " + error)`.
    - `static UniTask ShowSearch(PackSpelling s, CancellationToken ct)` shows a choice dialog `"<Artist> - <Title>"`, `"Not installed. Search a chart site:"` with the 3 site names + `"Back"`. It runs `Application.OpenURL(ChartSearch.Url(...))` for the one picked.

Steps (Unity code has no test harness here; the build is the compile check, and Task 6 is the playtest):

- [ ] **Step 1: `CareerPacks`.** Write the file as described under Produces.

- [ ] **Step 2: New Career Songs selector.**
  - Replace `_pickOwn` with `_source` (an int): 0 = whole library, 1 = custom, 2+ = pack `_packs[_source-2]`.
    - Left/Right cycle through all of them.
    - Green on a pack does nothing extra.
    - Green on Custom keeps today's picker behaviour.
  - `SongsText()` shows `"PACK · <name>"` for a pack.
  - The Songs details line:
    - For a pack, it shows the pack's `by`/`about` and the cached readiness text. It is computed via `PackReadinessAsync` when the pack is selected and when instrument or difficulty change, with the existing progress bar.
    - It appends `"  ·  1 pack could not be read: see log"` when `failed > 0`.
  - Load packs once in the menu's first show.

- [ ] **Step 3: Start gate.**
  - In `Create()`, for a pack, compute readiness first.
  - If `!CanStart`, show `ChoiceAsync(StartGateText(...), <one line per missing song>, ct, <each missing song's "Artist - Title">..., "Back")`.
    - Picking a song opens `CareerPacks.ShowSearch`.
    - Return without creating.
  - Otherwise call `CreateAsync(..., pack: pack)`.
  - Handle `CreateResult.FirstVenueMissing` with the same dialog. This is a race: the library changed in between.

- [ ] **Step 4: Tier menu.**
  - Add the Yellow reroll entry only when `!_save.IsPack`.
  - In `Render`, a spot with `!song.IsInstalled`:
    - Label: `"{n}. {Artist} - {Title}  · not installed"` (or `"Encore: … · not installed"`).
    - Dimmed with the GarageDays locked-row style used for `"Encore: ???"`.
    - No stars and no fame column.
    - Its confirm runs `CareerPacks.ShowSearch(song.Spellings[0], ct)`.
    - Its details read `"Not installed. Press to search chart sites. Locked spots don't block the tour."`.
  - The locked-encore message and details use the installed-song count: `"Pass all {installed} installed songs to unlock it."`.
  - `RefreshSongs` for a pack shows `"{n} songs are now installed."` instead of the replacement message.
    - The count is the Rematch count; it can also include spots that went missing.
    - My call: when any spot went missing, say `"Your library changed: {n} setlist spots updated."`.

- [ ] **Step 5: Guards.**
  - `SetlistPreview.Play` returns early for `!song.IsInstalled`.
  - `TierMenu.Play` and `CareerGigLauncher` callers never launch an empty hash. Add an early return in `TierMenu.Play`.
  - `FameMenu` labels a missing spot `"not installed"` with no fame number. `GigReport` needs no change, because it only sees played songs.

- [ ] **Step 6: Build the player** (the compile check for all Unity code)

Run: `"/d/Unity/Editors/6000.3.5f2/Editor/Unity.exe" -batchmode -quit -projectPath "D:/YARG-Career/YARG" -buildWindows64Player "D:/YARG-Career/Build/YARG.exe" -logFile D:/YARG-Career/build-packs.log`
Expected: exit 0, and the log contains `Build Finished, Result: Success`

- [ ] **Step 7: Commit** (stage only these files and their new `.meta`, never the pre-existing Garage/Venue changes)

```bash
git add Assets/Script/Career/CareerPacks.cs Assets/Script/Career/CareerPacks.cs.meta Assets/Script/Career/Menus/NewCareerMenu.cs Assets/Script/Career/Menus/TierMenu.cs Assets/Script/Career/Menus/SetlistPreview.cs Assets/Script/Career/Menus/FameMenu.cs
git commit -m "feat(career): pick a career pack; locked spots with chart search"
```

---

### Task 6: The first pack, README, build and playtest list

**Files:**
- Create: `Assets/StreamingAssets/career/packs/poppunk-altrock-screamo.txt` (+ the folder's `.meta` and the file's `.meta`, generated by the build)
- Modify: `README.md` (add `## Career packs` after `## How to play`)
- Test: `YARG.Career/YARG.Career.UnitTests/Packs/ShippedPackTests.cs`

- [ ] **Step 1: Write the failing test** `ShippedPack_Parses`
  - It reads `../../../../../Assets/StreamingAssets/career/packs/poppunk-altrock-screamo.txt`, resolved from the test assembly directory the way existing tests find `career_tiers.json`. If none do, walk up to the folder that contains `Assets`.
  - Assert `Ok`, 8 venues, the name `"Pop-Punk / Alt Rock / Screamo"`, 40 songs in total, and `Venues[3].Songs[0].Spellings[0].Artist == "Thursday"`.

- [ ] **Step 2: Run it and check that it fails**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter ShippedPackTests`
Expected: FAIL (file not found)

- [ ] **Step 3: Write the pack file exactly as follows**

```text
# Pop-Punk / Alt Rock / Screamo career pack.
# One song per line: Artist - Title. "|" adds another spelling of the same song.
# Each venue: 4 songs, then one "encore:" line. Edit freely; the game reads this file when you start a new career.

pack: Pop-Punk / Alt Rock / Screamo
by: Sirjohn
about: From garage pop-punk to festival screamo, one tour.

venue: The Suburban Garage
mood: Easy, bouncy, garage-band energy. Great for warming up on chords and simple rhythms.
Good Charlotte - The Anthem
Bowling for Soup - Girl All the Bad Guys Want
The Starting Line - The Best of Me
Simple Plan - I'm Just a Kid
encore: Neck Deep - December (Again) (feat. Mark Hoppus) | Neck Deep - December (Again)

venue: Local Dive Bar
mood: Tighter grooves, faster strumming, and a bit more grit.
Jimmy Eat World - The Middle
Sum 41 - In Too Deep
Green Day - American Idiot
Yellowcard - Ocean Avenue
encore: Paramore - Misery Business

venue: Skate Park Jam
mood: Higher BPMs, fast down-picking, and early-2000s skate-punk energy.
The Offspring - You're Gonna Go Far, Kid
Fall Out Boy - Sugar, We're Goin Down | Fall Out Boy - Sugar, We're Going Down
All Time Low - Dear Maria, Count Me In
New Found Glory - My Friends Over You
encore: A Day To Remember - The Downfall of Us All

venue: Underground VFW Hall
mood: The shift into heavier emo, post-hardcore riffs, and the first taste of screams.
Thursday - Understanding in a Car Crash
Taking Back Sunday - MakeDamnSure | Taking Back Sunday - Make Damn Sure
Silverstein - Smile in Your Sleep
The Used - The Taste of Ink
encore: Senses Fail - Can't Be Saved

venue: Mid-Size Club Stage
mood: More technical lead parts, faster drum fills, and intense vocal dynamics.
Rise Against - Savior
Story of the Year - Until the Day I Die
Hawthorne Heights - Ohio Is for Lovers
Alexisonfire - This Could Be Anywhere in the World
encore: Pierce the Veil - King for a Day (feat. Kellin Quinn)

venue: Theater Tour Stop
mood: Big choruses mixed with heavy breakdowns and tighter chart patterns.
Linkin Park - Faint
Underoath - Writing on the Walls
Saosin - Seven Years
Chiodos - Baby, You Wouldn't Last a Minute on the Creek
encore: Escape the Fate - Situations

venue: Arena Support Slot
mood: Endurance tests: relentless riffs, tricky syncopation, and crowd-shattering breakdowns.
System of a Down - Toxicity
Bullet for My Valentine - Tears Don't Fall
Asking Alexandria - The Final Episode (Let's Change the Channel) | Asking Alexandria - The Final Episode
Falling in Reverse - Just Like You
encore: Avenged Sevenfold - Bat Country

venue: Mainstage Festival Headliner
mood: The climax of the career: iconic, demanding charts that combine every style from the tour.
My Chemical Romance - Welcome to the Black Parade
blink-182 - What's My Age Again? | Blink 182 - What's My Age Again
Bring Me The Horizon - Throne
Sleeping with Sirens - If I'm James Dean, You're Audrey Hepburn
encore: Alesana - Annabel
```

- [ ] **Step 4: Run it and check that it passes**

Run: `dotnet test YARG.Career/YARG.Career.UnitTests --filter ShippedPackTests`
Expected: PASS

- [ ] **Step 5: README `## Career packs` section.** Plain words, short paragraphs. It covers:
  - Picking a pack: the Songs row on New Career.
  - Where pack files live, and that new `.txt` files there show up.
  - The format, as a short example: `pack:`, `venue:`, `mood:`, song lines, `|`, `encore:`.
  - That missing songs are locked spots with search buttons, and that installing them later unlocks them.
  - That the repo hosts no audio or charts: packs only list names.

- [ ] **Step 6: Build** (same command as Task 5 Step 6)

Expected: `Build Finished, Result: Success`, and `D:/YARG-Career/Build/YARG_Data/StreamingAssets/career/packs/poppunk-altrock-screamo.txt` exists.

- [ ] **Step 7: Commit**

```bash
git add Assets/StreamingAssets/career/packs Assets/StreamingAssets/career/packs.meta README.md YARG.Career/YARG.Career.UnitTests/Packs/ShippedPackTests.cs
git commit -m "feat(career): Pop-Punk / Alt Rock / Screamo pack and README"
```

- [ ] **Step 8: Give the owner this playtest checklist** (in the final message, not in a file):
  1. New Career → Songs: Left/Right goes Whole library → Pick my own → Pack · Pop-Punk / Alt Rock / Screamo, and back.
  2. On the pack, the details line shows "N of 40 songs ready — …". Changing difficulty updates it.
  3. With a Garage song missing, Start shows "Install the … missing The Suburban Garage songs to start" and lists the songs. Picking one opens the browser on a chart-site search.
  4. With the Garage complete, the career starts. Venue names and moods are the pack's, and there is no reroll button.
  5. A missing spot shows "not installed". Pressing it offers the 3 sites. It can't be played or previewed.
  6. Install a missing chart, reopen the career: the spot is playable, and nothing already earned re-locks.
  7. Old careers still open and play as before, with reroll still there.
  8. Break the pack file (delete an encore line): the pack disappears from Songs, and the screen says "1 pack could not be read: see log". The log names the file and line.
