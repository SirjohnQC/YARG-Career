# YARG Career Mode Phase 1 (Tiers & Encores) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a Guitar-Hero-style career (tiers of 4 songs + encore, per-tier venue, AI-written running story) to a fork of YARG.

**Architecture:** All rules (difficulty scoring, setlists, progression, save files, story prompts/parsing/fallback) live in a new pure-C# package `YARG.Career`, laid out exactly like the `YARG.Core` package (Unity package via `file:` in `Packages/manifest.json` + a `.csproj` for `dotnet test`). Unity-side code in `Assets/Script/Career/` is thin: menus, the song-library adapter, and six small hooks into existing YARG files. The story calls Ollama over localhost HTTP and falls back to templates.

**Tech Stack:** Unity 6000.3.5f2, C# 9 (`LangVersion 9`, netstandard2.1), YARG.Core, Newtonsoft.Json 13.0.3, NUnit 4 via `dotnet test` (.NET SDK 8), Ollama.

**Spec:** `docs/superpowers/specs/2026-12-14-career-tiers-encores-design.md`

## Global Constraints

- Fork must stay mergeable with upstream: new code only in `YARG.Career/` and `Assets/Script/Career/`; edits to existing YARG files are limited to the hooks in Tasks 10–12, each kept small and marked with a `// CAREER:` comment.
- C# 9 only, netstandard2.1 (Unity). No records, no `init`, no file-scoped namespaces, no `required`.
- Namespace `YARG.Career` (pure package) and `YARG.Career.Unity` (Assets side).
- License: LGPL-3.0 (YARG). Keep upstream headers; new files need no header.
- Difficulty is decided by code, never by the LLM.
- Story never blocks play: max 25 s wait, then template text.
- Save folder `<PathHelper.PersistentDataPath>/career/`; files `career_slot1.json`…`career_slot3.json`, `difficulty_cache.json`, `career_settings.json`. Save schema `Version = 1`.
- Tiers: up to 8, each 4 main songs + 1 encore; below 15 eligible songs the career doesn't start.
- Instruments: `Instrument.FiveFretGuitar`, `Instrument.FiveFretBass` only. Songs over 600 s are excluded.
- Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Prerequisites (owner, once)

- Install Unity Hub + Unity **6000.3.5f2** (none is installed on this PC today). Needed from Task 10 on.
- Install Ollama and run `ollama pull llama3.1:8b`. Needed only for Task 14's manual check.
- Install the YARG official setlist via YARC Launcher (needed for Task 14 playtest).

## Review Focus

1. **Corrupt or hand-edited save file:** loading must not crash the menu; the slot shows as "damaged", the file is renamed `*.corrupt`, and the slot becomes empty. Test in Task 3.
2. **Song deleted from the library mid-career:** opening the tier swaps it for an unused song from the same difficulty bucket, without touching passed songs. Test in Task 5.
3. **LLM returns valid JSON but nonsense (empty text, huge text, wrong types):** parser rejects it or truncates it, and the fallback text is used. Test in Task 7.
4. **Ollama is slow, not off:** a reply after 25 s must not overwrite the template text already shown. Test in Task 8.
5. **Library with a song whose chart fails to load:** scoring skips it and doesn't crash or hang the progress bar. Test in Task 4 (null-chart path) + manual in Task 14.

---

### Task 1: Fork workspace + `YARG.Career` package skeleton

**Files:**
- Create: `D:\YARG-Career\YARG\` (clone), `YARG.Career/YARG.Career/{YARG.Career.csproj, YARG.Career.asmdef, package.json, csc.rsp}`, `YARG.Career/YARG.Career.UnitTests/YARG.Career.UnitTests.csproj`, `YARG.Career/Directory.Build.props`
- Modify: `Packages/manifest.json` (add `"in.yarg.career": "file:../YARG.Career/YARG.Career"`)
- Move: `D:\YARG-Career\docs\` → `D:\YARG-Career\YARG\docs\`

**Interfaces:**
- Produces: buildable `YARG.Career` (netstandard2.1, `LangVersion 9`, references `../../YARG.Core/YARG.Core/YARG.Core.csproj` and Newtonsoft.Json 13.0.3); test project `net8.0` with NUnit 4.5.1, NUnit3TestAdapter, Microsoft.NET.Test.Sdk.

- [ ] **Step 1:** `git clone --recurse-submodules https://github.com/YARC-Official/YARG.git D:\YARG-Career\YARG`, then `git switch -c career`. (Pushing to a GitHub fork is the owner's decision; don't do it.)
- [ ] **Step 2:** Verify YARG.Core builds with the installed SDK: `dotnet build YARG.Core/YARG.Core/YARG.Core.csproj`. Expected: `Build succeeded`. If it fails on SDK version, add a `global.json` in `YARG.Career/` only; never edit the submodule.
- [ ] **Step 3:** Create the package files by mirroring `YARG.Core/YARG.Core/{package.json, YARG.Core.asmdef, csc.rsp}`. Package name `in.yarg.career`, asmdef name `YARG.Career`, referencing the `YARG.Core` asmdef and the same Newtonsoft precompiled reference YARG.Core's asmdef uses. Copy `Directory.Build.props` (artifacts redirect) so Unity ignores build output.
- [ ] **Step 4:** Add a smoke test `SmokeTests.PackageLoads()` that asserts `typeof(YARG.Core.Song.SongEntry)` is not null.
- [ ] **Step 5:** Run `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: `Passed: 1`.
- [ ] **Step 6:** Move the docs folder into the repo, add the manifest line, and commit: `chore(career): add YARG.Career package skeleton`.

### Task 2: Save model

**Files:**
- Create: `YARG.Career/YARG.Career/Model/{CareerSave.cs, CareerTier.cs, TierSong.cs, AttemptRecord.cs, StoryMemory.cs}`
- Test: `YARG.Career.UnitTests/Model/CareerSaveTests.cs`

**Interfaces:**
- Produces (plain classes, public fields/properties, Newtonsoft-serializable, all lists initialized non-null):
  - `CareerSave { int Version = 1; int Slot; Guid ProfileId; string BandName; Instrument Instrument; Difficulty Difficulty; int Seed; List<CareerTier> Tiers; StoryMemory Story; long Cash = 0; List<string> Inventory; Newtonsoft.Json.Linq.JObject BossProgress = null; DateTime CreatedAt; }`
  - `CareerTier { int DefinitionIndex; string Name; string Theme; string VenueFile; List<TierSong> Songs /*4*/; TierSong Encore; bool Unlocked; }`
  - `TierSong { string SongHash; string Title; string Artist; string Year; double DifficultyScore; bool Passed; int BestStars; float BestAccuracy; }`
  - `AttemptRecord { int TierIndex; string SongHash; string Title; bool IsEncore; bool Passed; int Stars; float Accuracy; int MaxCombo; float PercentReached; DateTime At; }`
  - `StoryMemory { BandSheet Band; List<CastMember> Cast; string Summary = ""; List<AttemptRecord> History; List<StoryBeat> Beats; }`
  - `BandSheet { string Origin; Dictionary<string,string> Members /*role -> name*/; }`, `CastMember { string Name; string Role; string Description; }`
  - `StoryBeat { StoryBeatKind Kind; int TierIndex; string Text; bool FromFallback; }`, `enum StoryBeatKind { CareerIntro, TierIntro, SongReaction, EncoreIntro, TierOutro }`
  - `CareerSave.CurrentTierIndex` (computed): index of the last `Unlocked` tier.

- [ ] **Step 1:** Write `NewSave_HasVersion1_AndEmptyCollections` (Version==1, Cash==0, Inventory/Tiers/History/Beats/Cast non-null and empty) and `CurrentTierIndex_IsLastUnlocked` (tiers [U,U,L] → 1).
- [ ] **Step 2:** Run `dotnet test YARG.Career/YARG.Career.UnitTests --filter CareerSaveTests`. Expected: FAIL (types missing).
- [ ] **Step 3:** Implement the classes above.
- [ ] **Step 4:** Re-run. Expected: PASS.
- [ ] **Step 5:** Commit `feat(career): save model`.

### Task 3: Career store (atomic save/load, corrupt handling)

**Files:**
- Create: `YARG.Career/YARG.Career/Persistence/CareerStore.cs`, `Persistence/JsonFile.cs`
- Test: `YARG.Career.UnitTests/Persistence/CareerStoreTests.cs`

**Interfaces:**
- Produces:
  - `static class JsonFile { void WriteAtomic<T>(string path, T value); bool TryRead<T>(string path, out T value); }`. Atomic = write `path + ".tmp"`, then `File.Replace` (or `File.Move` if the target is absent). `TryRead` returns false on missing file or bad JSON.
  - `class CareerStore { CareerStore(string directory); const int SlotCount = 3; SlotState GetSlotState(int slot); CareerSave Load(int slot) /*null if empty or damaged*/; void Save(CareerSave save); void Delete(int slot); }`, `enum SlotState { Empty, Ok, Damaged }`
  - Serializer settings: enums as strings (`StringEnumConverter`), `NullValueHandling.Include`.
  - Version handling: `Version > 1` → `Damaged` (don't overwrite); missing Version → treat as 1.

- [ ] **Step 1:** Write tests: `SaveThenLoad_RoundTripsAllFields`; `Save_LeavesNoTmpFile`; `CorruptFile_ReportsDamaged_AndLoadRenamesToCorrupt_AndSlotBecomesEmpty` (write `"{not json"` to `career_slot1.json`; `GetSlotState(1)==Damaged`; `Load(1)==null`; afterwards `career_slot1.json.corrupt` exists and `GetSlotState(1)==Empty`); `FutureVersion_IsDamaged_AndFileUntouched`. Use a temp dir per test.
- [ ] **Step 2:** Run with `--filter CareerStoreTests`. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Re-run. Expected: PASS.
- [ ] **Step 5:** Commit `feat(career): atomic career store`.

### Task 4: Chart features, difficulty score, cache

**Files:**
- Create: `YARG.Career/YARG.Career/Difficulty/{NoteEvent.cs, ChartFeatures.cs, DifficultyScorer.cs, DifficultyCache.cs, GuitarChartAdapter.cs}`
- Test: `YARG.Career.UnitTests/Difficulty/{ChartFeaturesTests.cs, DifficultyScorerTests.cs, DifficultyCacheTests.cs, GuitarChartAdapterTests.cs}`

**Interfaces:**
- Produces:
  - `struct NoteEvent { double Time; int FretMask; }`: one per chord or single gem; bit 0 = open, bits 1–5 = green..orange (`FiveFretGuitarFret` values).
  - `class ChartFeatures { int NoteCount; double AvgNps; double PeakNps10s; double ChordRatio; int LanesUsed; static ChartFeatures Extract(IReadOnlyList<NoteEvent> events, double songLengthSeconds); }`. AvgNps = NoteCount / length; PeakNps10s = max count of events in any 10-s window ÷ 10; ChordRatio = events with ≥2 bits ÷ NoteCount; LanesUsed = popcount of OR of all masks. Empty → all zeros.
  - `class ScoreWeights { double AvgNps = 0.35, PeakNps = 0.30, Chords = 0.15, Lanes = 0.20, Intensity = 0.15; double AvgNpsCap = 8, PeakNpsCap = 14; }` (tunable, loaded from settings in Task 9).
  - `static double DifficultyScorer.Score(ChartFeatures f, sbyte intensity, ScoreWeights w)` → 0..1. base = Σ weight × clamp(feature/cap, 0, 1), with Lanes cap 6 and Chords cap 1. If `intensity >= 0`, result = (1 − w.Intensity) × base + w.Intensity × (intensity / 6.0); else base.
  - `class DifficultyCache { DifficultyCache(string path); bool TryGet(string songHash, Instrument i, Difficulty d, out ChartFeatures f); void Put(...); void Flush(); }`. Key `"{hash}|{instrument}|{difficulty}"`, persisted with `JsonFile`.
  - `static class GuitarChartAdapter { static List<NoteEvent> ToEvents(InstrumentDifficulty<GuitarNote> track); }`. Mask = OR of `1 << note.Fret` over `note.AllNotes` for each top-level note.

- [ ] **Step 1:** Write tests:
  - `Extract_Empty_AllZero`
  - `Extract_TenGreenNotesOver10s_AvgNps1_Lanes1_ChordRatio0`
  - `Extract_PeakWindow_Finds20NotesIn10s_Peak2` (20 notes in 0–9.5 s, 1 note at 60 s, length 100 s)
  - `Extract_ChordGreenRed_CountsAsOneEventAndChord`
  - `Score_ChordHeavyFastChart_GreaterThan_SlowGreenOnlyChart`
  - `Score_IntensityMissing_EqualsBase`
  - `Score_ClampedTo0to1`
  - `Cache_PutFlushReload_ReturnsSameFeatures`
  - `Adapter_ChordGreenRed_MaskHasBits1And2`: build a `GuitarNote` with YARG.Core's five-fret constructor plus a child note; the implementer reads `GuitarNote.cs` for the constructor arguments.
- [ ] **Step 2:** Run `--filter Difficulty`. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Re-run. Expected: PASS.
- [ ] **Step 5:** Commit `feat(career): chart difficulty scoring and cache`.

### Task 5: Tier layout + setlist builder

**Files:**
- Create: `YARG.Career/YARG.Career/Setlist/{ScoredSong.cs, TierLayout.cs, SetlistBuilder.cs}`, `YARG.Career/YARG.Career/Setlist/TierDefinition.cs`
- Test: `YARG.Career.UnitTests/Setlist/{TierLayoutTests.cs, SetlistBuilderTests.cs}`

**Interfaces:**
- Consumes: `CareerTier`, `TierSong` (Task 2).
- Produces:
  - `class ScoredSong { string Hash; string Title; string Artist; string Year; double LengthSeconds; double Score; }`
  - `class TierDefinition { string Name; string Theme; string VenueFile; }` and `static List<TierDefinition> TierDefinition.ParseList(string json)`
  - `static class TierLayout { const int MaxTiers = 8; const int MinTiers = 3; const int SongsPerTier = 5; const double MaxLengthSeconds = 600; static int TierCount(int eligibleSongs) /*0 if < 15*/; static int[] DefinitionIndices(int tierCount); }` with this fixed table (spec: always garage → stadium):
    - 3 → `[0,5,7]`, 4 → `[0,2,5,7]`, 5 → `[0,2,4,6,7]`, 6 → `[0,1,3,5,6,7]`, 7 → `[0,1,2,3,5,6,7]`, 8 → `[0..7]`
  - `static List<CareerTier> SetlistBuilder.Build(IReadOnlyList<ScoredSong> eligible, IReadOnlyList<TierDefinition> defs, int seed)`. Filter `LengthSeconds <= 600`. Sort by Score, then Hash. Bucket i = `[i*n/N, (i+1)*n/N)`. Use `new System.Random(seed)` and pick 5 per bucket without replacement. Encore = highest score of the 5; Songs = the other 4 by ascending score. Tier 0 `Unlocked = true`. Returns an empty list if `TierCount == 0`.
  - `static int SetlistBuilder.ReplaceMissing(CareerSave save, ISet<string> libraryHashes, IReadOnlyList<ScoredSong> eligible)`. Re-bucket the current eligible list into `save.Tiers.Count` buckets. Each missing, **not passed** song is replaced by an unused song from its tier's bucket (rng `new Random(save.Seed ^ tierIndex)`). Passed songs are never replaced. Returns the count replaced.

- [ ] **Step 1:** Write tests:
  - `TierCount_14_Is0_15_Is3_40_Is8_100_Is8`
  - `DefinitionIndices_MatchTable_AlwaysStart0End7`
  - `Build_NoDuplicateSongsAcrossCareer`
  - `Build_RampHolds_MaxScoreOfTierK_LessOrEqual_MinScoreOfTierKPlus1` (distinct scores)
  - `Build_EncoreIsHardestOfTier`
  - `Build_SameSeed_SameCareer_DifferentSeed_Differs`
  - `Build_ExcludesSongsOver600s`
  - `Build_UsesDefinitionNamesFromLayout` (5 tiers → names of defs 0,2,4,6,7)
  - `ReplaceMissing_SwapsUnpassedSongFromSameBucket_LeavesPassedSongAlone`
- [ ] **Step 2:** Run `--filter Setlist`. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Re-run. Expected: PASS.
- [ ] **Step 5:** Commit `feat(career): tier layout and setlist builder`.

### Task 6: Progression rules

**Files:**
- Create: `YARG.Career/YARG.Career/Progression/CareerProgress.cs`
- Test: `YARG.Career.UnitTests/Progression/CareerProgressTests.cs`

**Interfaces:**
- Consumes: Task 2 model.
- Produces:
  - `enum ProgressEvent { None, EncoreUnlocked, TierCompleted, CareerCompleted }`
  - `static ProgressEvent CareerProgress.RecordAttempt(CareerSave save, AttemptRecord a)`. Appends to `Story.History`. On pass: sets `Passed`, keeps max `BestStars`/`BestAccuracy`. Returns `EncoreUnlocked` when this pass makes all 4 main songs passed. An encore pass unlocks the next tier and returns `TierCompleted`, or `CareerCompleted` on the last tier. Failed attempts are recorded and return `None`. Replaying an already-passed song never re-fires an event.
  - `static bool IsEncoreUnlocked(CareerTier t)`, `static bool IsTierComplete(CareerTier t)`, `static int TotalStars(CareerSave s)`.
  - `int StarGate` setting is out of scope (default off; not implemented in Phase 1).

- [ ] **Step 1:** Write tests: `FailedAttempt_RecordedInHistory_NotPassed_ReturnsNone`; `FourthPass_ReturnsEncoreUnlocked_Once`; `EncorePass_UnlocksNextTier_ReturnsTierCompleted`; `EncorePassOnLastTier_ReturnsCareerCompleted`; `BestStars_KeepsMaximum`; `EncoreAttemptWhileLocked_Throws InvalidOperationException`.
- [ ] **Step 2:** Run `--filter CareerProgressTests`. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Re-run. Expected: PASS.
- [ ] **Step 5:** Commit `feat(career): progression rules`.

### Task 7: Story prompt builder + response parser + memory applier

**Files:**
- Create: `YARG.Career/YARG.Career/Story/{StoryRequest.cs, StoryBeatResult.cs, StoryPromptBuilder.cs, StoryResponseParser.cs, StoryMemoryApplier.cs}`
- Test: `YARG.Career.UnitTests/Story/{StoryPromptBuilderTests.cs, StoryResponseParserTests.cs, StoryMemoryApplierTests.cs}`

**Interfaces:**
- Produces:
  - `class StoryRequest { StoryBeatKind Kind; CareerSave Save; int TierIndex; AttemptRecord LastAttempt /*SongReaction only*/; }`
  - `class StoryBeatResult { string Text; List<CastMember> NewCast; string NewSummary; BandSheet Band; bool FromFallback; }`
  - `static (string System, string User) StoryPromptBuilder.Build(StoryRequest r)`. System prompt: early-2000s rock career, PG-13, playful, second person to the band. It always demands JSON `{"text": string, "newCast": [{"name","role","description"}], "summary": string|null, "band": {"origin": string, "members": {role: name}}|null}`; `band` only for CareerIntro and `summary` only for TierOutro (rewrite the whole summary, ≤ 120 words). The CareerIntro instruction must ask for a manager and a rival band in `newCast`. User prompt includes: band name/origin/members, cast list, `Summary`, the **last 5** history entries, venue name + theme, and the tier setlist (title – artist (year)).
  - `static bool StoryResponseParser.TryParse(string json, StoryBeatKind kind, out StoryBeatResult r)`. False if not JSON, if `text` is missing/blank/non-string, or if the shape is wrong. Truncates text to 400 chars for SongReaction and 1200 otherwise (cut at the last sentence end before the limit when possible). Ignores `band`/`summary` for kinds that don't allow them.
  - `static void StoryMemoryApplier.Apply(CareerSave s, StoryRequest req, StoryBeatResult r)`. Appends a `StoryBeat`. Adds cast deduped by name (case-insensitive). Sets `Band` only on CareerIntro and `Summary` only on TierOutro.

- [ ] **Step 1:** Write tests:
  - `Prompt_IncludesOnlyLast5History`
  - `Prompt_IncludesSetlistAndVenueTheme`
  - `Prompt_CareerIntro_AsksForManagerAndRival`
  - `Parse_Valid_ReturnsText`
  - `Parse_NotJson_False`
  - `Parse_BlankText_False`
  - `Parse_TextIsNumber_False`
  - `Parse_SongReaction_TruncatesTo400`
  - `Parse_SummaryIgnoredForTierIntro`
  - `Apply_DedupesCastByName`
  - `Apply_SetsSummaryOnlyOnTierOutro`
- [ ] **Step 2:** Run `--filter Story`. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Re-run. Expected: PASS.
- [ ] **Step 5:** Commit `feat(career): story prompts, parsing, memory`.

### Task 8: Story writers (Ollama, template, fallback)

**Files:**
- Create: `YARG.Career/YARG.Career/Story/{IStoryWriter.cs, OllamaStoryWriter.cs, TemplateStoryWriter.cs, FallbackStoryWriter.cs, CareerSettings.cs}`
- Test: `YARG.Career.UnitTests/Story/{OllamaStoryWriterTests.cs, FallbackStoryWriterTests.cs, TemplateStoryWriterTests.cs}`

**Interfaces:**
- Consumes: Task 7 types.
- Produces:
  - `interface IStoryWriter { Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct); }`. Throws on failure.
  - `class CareerSettings { string OllamaUrl = "http://localhost:11434"; string Model = "llama3.1:8b"; int TimeoutSeconds = 25; ScoreWeights Weights = new ScoreWeights(); static CareerSettings LoadOrCreate(string path); }`. Uses `JsonFile`; writes defaults if missing.
  - `class OllamaStoryWriter : IStoryWriter { OllamaStoryWriter(HttpClient http, CareerSettings s); }`. POSTs `{OllamaUrl}/api/chat` with body `{"model", "messages":[{role:"system"},{role:"user"}], "stream": false, "format": "json"}` and reads `message.content` → `StoryResponseParser.TryParse`. Invalid → one retry → throw `StoryWriterException`.
  - `class TemplateStoryWriter : IStoryWriter`: deterministic canned text per `StoryBeatKind` using band name, venue name, song title, pass/fail. CareerIntro also returns a default manager and rival band so the cast is never empty. `FromFallback = true`.
  - `class FallbackStoryWriter : IStoryWriter { FallbackStoryWriter(IStoryWriter primary, IStoryWriter fallback, TimeSpan timeout); }`. Returns primary's result if it arrives within the timeout. Otherwise it cancels the primary, returns the fallback result, and **ignores** any late primary result.

- [ ] **Step 1:** Write tests with a fake `HttpMessageHandler`:
  - `Ollama_SendsModelStreamFalseFormatJson_ToApiChat`
  - `Ollama_ParsesMessageContent`
  - `Ollama_InvalidTwice_Throws`
  - `Ollama_InvalidThenValid_ReturnsSecond`
  - `Fallback_PrimaryThrows_ReturnsTemplate_FromFallbackTrue`
  - `Fallback_PrimarySlowerThanTimeout_ReturnsTemplate_AndLateResultNotReturned` (primary delays 500 ms, timeout 100 ms)
  - `Template_CareerIntro_HasManagerAndRival`
  - `Settings_LoadOrCreate_WritesDefaultsWhenMissing`
- [ ] **Step 2:** Run `--filter "Ollama|Fallback|Template|Settings"`. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Re-run the full suite `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: all PASS.
- [ ] **Step 5:** Commit `feat(career): ollama + template story writers with fallback`.

### Task 9: Career service (orchestration, still pure)

**Files:**
- Create: `YARG.Career/YARG.Career/CareerService.cs`, `YARG.Career/YARG.Career/ICareerLibrary.cs`
- Test: `YARG.Career.UnitTests/CareerServiceTests.cs`

**Interfaces:**
- Consumes: Tasks 3–8.
- Produces:
  - `interface ICareerLibrary { Task<IReadOnlyList<ScoredSong>> GetEligibleAsync(Instrument i, Difficulty d, IProgress<float> progress, CancellationToken ct); ISet<string> AllHashes(); }`
  - `enum CreateResult { Ok, NotEnoughSongs }`
  - `class CareerService { CareerService(CareerStore store, ICareerLibrary lib, IStoryWriter writer, IReadOnlyList<TierDefinition> defs); Task<(CreateResult, CareerSave)> CreateAsync(int slot, Guid profileId, string bandName, Instrument i, Difficulty d, int seed, IProgress<float> p, CancellationToken ct); Task<StoryBeatResult> TellAsync(CareerSave s, StoryRequest r, CancellationToken ct) /*writes, applies to memory, saves*/; Task<int> RefreshTierAsync(CareerSave s, CancellationToken ct) /*ReplaceMissing + save*/; ProgressEvent Record(CareerSave s, AttemptRecord a) /*RecordAttempt + save*/; }`
  - `CreateAsync` with 14 eligible → `NotEnoughSongs` and nothing saved. Rejects instruments other than FiveFretGuitar/FiveFretBass with `ArgumentException`.

- [ ] **Step 1:** Write tests with fakes: `Create_14Songs_NotEnough_NoFileWritten`; `Create_40Songs_8Tiers_Saved`; `Create_Drums_Throws`; `Record_SavesAfterEachAttempt`; `Tell_AppendsBeatAndSaves`.
- [ ] **Step 2:** Run `--filter CareerServiceTests`. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Re-run full suite. Expected: all PASS.
- [ ] **Step 5:** Commit `feat(career): career service`.

### Task 10: Unity glue — session, library adapter, tier data, venue hook

**Files:**
- Create: `Assets/Script/Career/{CareerSession.cs, UnityCareerLibrary.cs, CareerRuntime.cs}`, `Assets/StreamingAssets/career/career_tiers.json`
- Modify: `Assets/Script/Venue/VenueLoader.cs` (`GetVenue`, top of method)

**Interfaces:**
- Consumes: `CareerService`, `ICareerLibrary`, `TierDefinition`.
- Produces:
  - `static class CareerSession { CareerSave Save; int TierIndex; TierSong Song; bool IsEncore; bool Active => Save != null && Song != null; void Begin(CareerSave s, int tier, TierSong song, bool encore); void End(); }`
  - `static class CareerRuntime { CareerService Service; CareerSettings Settings; string CareerDir; void EnsureInitialized(); }`. Directory `Path.Combine(PathHelper.PersistentDataPath, "career")`. Writer = `FallbackStoryWriter(Ollama, Template, TimeoutSeconds)`.
  - `UnityCareerLibrary : ICareerLibrary` iterates the scanned song container (find YARG's song cache API, e.g. `SongContainer`, used by `MusicLibraryMenu`). It filters `entry.HasInstrument(i)` and `entry[i][d]`. Features come from `DifficultyCache`, or else from `entry.LoadChart()` → `GuitarChartAdapter` → `ChartFeatures.Extract`. If `LoadChart()` returns null or throws, skip the song and log it (Review Focus 5). Runs on the thread pool (`UniTask.RunOnThreadPool`) and reports progress per song.
  - `career_tiers.json`: 8 entries in order: Garage, Dive Bar, College Hall, Club, Theater, Arena, Festival, Stadium. Each has a one-sentence `Theme` and `VenueFile` `"career_<name>.yarground"` (lowercase, underscores).
  - VenueLoader hook: when `CareerSession.Active` and `<VenueLoader.VenueFolder>/<tier.VenueFile>` exists, load it as a `.yarground` and set `source = VenueSource.Global`. Otherwise fall through unchanged.

- [ ] **Step 1:** Open the project in Unity 6000.3.5f2. Expected: the `YARG.Career` package appears in the Package Manager with no compile errors.
- [ ] **Step 2:** Implement the files and the hook.
- [ ] **Step 3:** Manual check: put any existing `.yarground` copy at `venue/career_garage.yarground`, start a song with `CareerSession.Begin(...)` called from a temporary debug key, and confirm that venue loads. Then delete the file and confirm the normal venue loads. Remove the debug key.
- [ ] **Step 4:** Commit `feat(career): unity session, library adapter, venue override`.

### Task 11: Gig start + fail flow + score screen hooks

**Files:**
- Create: `Assets/Script/Career/CareerGigLauncher.cs`
- Modify: `Assets/Script/Gameplay/GameManager.cs` (`OnSongFailed`, `UnfailSong`), `Assets/Script/Gameplay/HUD/Pause/FailPause.cs`, `Assets/Script/Gameplay/HUD/Pause/PauseMenuManager.cs` (hide quick settings / no-fail / speed when career active), `Assets/Script/Menu/ScoreScreen/ScoreScreenMenu.cs` (`OnEnable`, continue entry ~line 435)

**Interfaces:**
- Consumes: `CareerSession`, `CareerRuntime.Service.Record`.
- Produces:
  - `static class CareerGigLauncher { void Play(CareerSave s, int tierIndex, TierSong song, bool encore); void RestoreProfile(); }`. Finds the player whose `Profile.Id == s.ProfileId` in `PlayerContainer.Players`; if absent, returns false so the menu can prompt (no silent swap). Saves and then sets `CurrentInstrument`/`CurrentDifficulty`. Saves modifiers, then clears all chart-changing modifiers (`RemoveModifiers` for everything in `CurrentModifiers`). Sets `GlobalVariables.State = PersistentState.Default`, `CurrentSong` = the entry with that hash, `SongSpeed = 1`, `IsPractice = false`, then calls `GlobalVariables.Instance.LoadScene(SceneIndex.Gameplay)`, skipping DifficultySelect.
  - `OnSongFailed`: when `CareerSession.Active`, ignore the NoFail setting (treat as Off). On fail, record `AttemptRecord{Passed=false, PercentReached = SongTime/SongLength}`.
  - `UnfailSong` / `FailPause.EnableNoFail`: no-op when the career is active, with buttons hidden. The fail menu shows **Retry** (restart) and **Back to venue** (`LoadScene(SceneIndex.Menu)` → Tier menu, with a SongReaction beat queued).
  - Score screen: when the career is active, build an `AttemptRecord` from the bound player's card. `Passed = true`, `Stars = (int)Stats.Stars`, `Accuracy = NotesHit/TotalNotes`, `MaxCombo`. Call `Record`, keep the `ProgressEvent` in `CareerSession`, and route Continue to the career Tier menu instead of the library. Quit/restart mid-song records nothing.
  - Every exit path calls `RestoreProfile()` and `CareerSession.End()` once the result is recorded.

- [ ] **Step 1:** Implement.
- [ ] **Step 2:** Manual check (with Unity Play mode, using the dev Tier menu from Task 12 or a temporary trigger):
  - (a) Pass a song: the score screen's Continue returns to the career, and `career_slotN.json` shows `Passed: true`.
  - (b) Fail deliberately: no Unfail button; Retry restarts; Back to venue returns to the career; the history has a failed entry.
  - (c) Quit mid-song: nothing is recorded.
  - (d) After any of these, the profile's own instrument, difficulty and modifiers are restored.
- [ ] **Step 3:** Commit `feat(career): gig launch, fail and score hooks`.

### Task 12: Career menus

**Files:**
- Create: `Assets/Script/Career/Menus/{CareerSlotsMenu.cs, NewCareerMenu.cs, TierMapMenu.cs, TierMenu.cs, StoryPanel.cs}` + prefabs under `Assets/Prefabs/Menu/Career/`
- Modify: `Assets/Script/Menu/MenuManager.cs` (add `Career` entries to the `Menu` enum), `Assets/Script/Menu/Main/MainMenu.cs` (add `public void Career()` → `PushMenu(Menu.CareerSlots)`), the main menu prefab (button between Quickplay and Practice)

**Interfaces:**
- Consumes: `CareerRuntime`, `CareerGigLauncher`, `CareerProgress`, `StoryBeatKind`.
- Produces: menu enum values `CareerSlots, NewCareer, CareerTierMap, CareerTier`. Build the prefabs by copying the look and navigation of existing YARG menus (ProfileList for lists).
  - **CareerSlots:** 3 slots showing Empty / band + tier + total stars / "Damaged save" (Review Focus 1, with Delete).
  - **NewCareer:** band name, instrument (Guitar/Bass), difficulty, bound to the first non-bot player. Scoring runs with a progress bar; `NotEnoughSongs` shows "Add at least 15 songs charted for <instrument> on <difficulty>". On success it shows the CareerIntro story, then the Tier Map.
  - **TierMap:** the tiers with locked/unlocked state and stars.
  - **TierMenu:** calls `RefreshTierAsync` on open. Shows the TierIntro (first visit only, requested by the previous TierOutro), 4 songs with best stars, and the encore locked until unlocked. Opening after a result shows the SongReaction. `EncoreUnlocked` → EncoreIntro → auto-launch the encore, with a "Later" option. `TierCompleted` → TierOutro → TierMap. `CareerCompleted` → final outro → CareerSlots.
  - **StoryPanel:** shows "The band is talking…" while awaiting, then the text. The await is bounded by the FallbackStoryWriter timeout, so it never waits longer than 25 s.

- [ ] **Step 1:** Implement scripts and prefabs.
- [ ] **Step 2:** Manual check in the Editor: create a career on a library with fewer than 15 guitar songs (expect the message), then on the official setlist (expect 8 tiers). Damage a save by hand (expect the "Damaged" slot and Delete working).
- [ ] **Step 3:** Commit `feat(career): career menus`.

### Task 13: Block practice/speed/no-fail during gigs (audit)

**Files:**
- Modify: only where Task 11 missed a path, e.g. quick settings in pause, a rewind/practice toggle, or a speed hotkey. Each change gets a `// CAREER:` comment.

- [ ] **Step 1:** Run `git grep -n "SongSpeed\|NoFail\|IsPractice" Assets/Script/Gameplay` and list every runtime entry point that can change these.
- [ ] **Step 2:** Guard each with `if (CareerSession.Active) return;` (or hide the UI).
- [ ] **Step 3:** Manual check: during a gig, the pause menu offers no speed, no-fail or practice controls.
- [ ] **Step 4:** Commit `fix(career): lock gig modifiers`.

### Task 14: End-to-end playtest

- [ ] **Step 1:** Run the full `dotnet test YARG.Career/YARG.Career.UnitTests`. Expected: all PASS.
- [ ] **Step 2:** With Ollama running `llama3.1:8b`, play tier 1 fully (4 songs, encore auto-start, tier outro, tier 2 unlocked). Expected: the story mentions the band, manager and rival, and references a failed song if you failed one.
- [ ] **Step 3:** Stop Ollama and play a song. Expected: template text within 25 s, and the career keeps working.
- [ ] **Step 4:** Quit the game mid-tier, relaunch, and resume. Expected: progress is intact.
- [ ] **Step 5:** Remove one unpassed song folder from the library, rescan, and open the tier. Expected: it's replaced by a song of similar difficulty.
- [ ] **Step 6:** Commit any fixes and note the results in `docs/superpowers/specs/…-design.md` under a new "Playtest notes" heading.
