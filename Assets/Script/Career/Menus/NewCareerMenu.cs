using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using YARG.Career.Model;
using YARG.Career.Packs;
using YARG.Career.Persistence;
using YARG.Career.Progression;
using YARG.Career.Setlist;
using YARG.Core;
using YARG.Core.Game;
using YARG.Core.Logging;
using YARG.Menu;
using YARG.Player;

namespace YARG.Career.Menus
{
    /// <summary>
    /// Band name, instrument and difficulty for a new career in an empty slot, bound to the first
    /// non-bot player. Scores the library with a progress bar, then tells the CareerIntro.
    /// </summary>
    public class NewCareerMenu : CareerMenuBase
    {
        private int _slot = 1;
        private string _bandName;
        private Instrument _instrument = Instrument.FiveFretGuitar;
        private Difficulty _difficulty = Difficulty.Medium;

        /// <summary>Sets the (empty) slot the career goes in. Call before pushing the menu.</summary>
        public void SetSlot(int slot)
        {
            _slot = slot;
            _bandName = null;
            // Every new career starts on the whole library; picking songs or a pack is opt-in.
            _source = SourceLibrary;
            _look = GigNoteStyle.MyProfile;
            _voice = 0;
            _returnToSongs = false;
        }

        // Songs: the whole library (0), only the songs ticked in the song picker (1), or a career pack (2+).
        private const int SourceLibrary = 0;
        private const int SourceCustom = 1;
        private const int SourceFirstPack = 2;
        private int _source;
        private GigNoteStyle _look = GigNoteStyle.MyProfile;
        private int _voice; // index into CareerVoice.All
        private IReadOnlyList<CareerPack> _packs;
        private int _packsFailed;

        // The selected pack's readiness, for the instrument and difficulty it was checked with.
        private PackReadiness _readiness;
        private CareerPack _readinessPack;
        private Instrument _readinessInstrument;
        private Difficulty _readinessDifficulty;

        private bool PickOwn => _source == SourceCustom;

        private CareerPack Pack => _packs != null && _source >= SourceFirstPack && _source - SourceFirstPack < _packs.Count
            ? _packs[_source - SourceFirstPack]
            : null;
        private List<string> _picks;
        private PickerList _lastList;
        private Instrument _lastInstrument;
        private Difficulty _lastDifficulty;
        private bool _returnToSongs;

        // Navigation order = visual order, top to bottom.
        private const int BandRow = 0;
        private const int DifficultyRow = 1;
        private const int InstrumentRow = 2;
        private const int SongsRow = 3;
        private const int LookRow = 4;

        private const float FrontTilt = -1f;

        private GarageControl _bandControl;
        private GarageControl _difficultyControl;
        private GarageControl _instrumentControl;
        private GarageControl _songsControl;
        private GarageControl _lookControl;
        private GarageControl _voiceControl;
        private Action<int> _selectVoice;
        private Action<int> _selectLook;
        private GarageControl _startControl;
        private TMPro.TextMeshProUGUI _bandText;
        private TMPro.TextMeshProUGUI _instrumentText;
        private TMPro.TextMeshProUGUI _songsText;
        private Action<int> _selectDifficulty;
        private UnityEngine.RectTransform _frontSheet;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, "<color=#A13B30>01</color> / THE BEGINNING");

            // Paper: two crooked sheets (decoration), with the fields on an unrotated layer above them.
            var back = GarageDays.PaperSheet(transform, 1.4f);
            GarageDays.At(back, 74, 186, 1060, 720);
            _frontSheet = GarageDays.PaperSheet(transform, FrontTilt);
            GarageDays.At(_frontSheet, 60, 175, 1070, 720);

            var form = CareerMenus.NewRect("Form", transform);
            GarageDays.At(form, 60, 175, 1070, 720);

            var banner = GarageDays.TitleBanner(form, "START A BAND.");
            var bannerRect = (UnityEngine.RectTransform) banner.transform.parent;
            GarageDays.At(bannerRect, -24, 36, 700, 112);
            bannerRect.localRotation = UnityEngine.Quaternion.Euler(0, 0, 1.2f);

            var scrawl = GarageDays.Hand(form, "est. in a garage", 30, GarageDays.Red);
            GarageDays.At(scrawl.rectTransform, 760, 70, 280, 44);
            scrawl.rectTransform.localRotation = UnityEngine.Quaternion.Euler(0, 0, 5f);

            GarageDays.At(GarageDays.SectionLabel(form, "BAND NAME").rectTransform, 64, 160, 600, 34);
            _bandControl = GarageControl.TextStrip(form, "Band", out _bandText);
            GarageDays.At((UnityEngine.RectTransform) _bandControl.transform, 60, 194, 760, 80);

            GarageDays.At(GarageDays.SectionLabel(form, "DIFFICULTY").rectTransform, 64, 292, 600, 34);
            var difficultyNames = CareerFlow.OfferedDifficulties.Select(CareerFlow.DifficultyName).ToArray();
            _difficultyControl = GarageControl.ChoiceRow(form, "Difficulty", difficultyNames, out _selectDifficulty);
            _difficultyControl.PlaysOwnSounds = true; // each difficulty has its own guitar sound
            GarageDays.At((UnityEngine.RectTransform) _difficultyControl.transform, 60, 326, 900, 72);

            GarageDays.At(GarageDays.SectionLabel(form, "INSTRUMENT").rectTransform, 64, 416, 460, 34);
            _instrumentControl = GarageControl.ArrowSelector(form, "Instrument", out _instrumentText);
            GarageDays.At((UnityEngine.RectTransform) _instrumentControl.transform, 60, 450, 460, 72);

            GarageDays.At(GarageDays.SectionLabel(form, "SONGS").rectTransform, 564, 416, 160, 34);
            // The Songs row hides two more choices behind its arrows: say so.
            var songsTip = GarageDays.Hand(form, "Left/Right: library · my picks · packs", 24, GarageDays.Red);
            songsTip.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            GarageDays.At(songsTip.rectTransform, 680, 414, 380, 36);
            _songsControl = GarageControl.ArrowSelector(form, "Songs", out _songsText);
            GarageDays.At((UnityEngine.RectTransform) _songsControl.transform, 560, 450, 480, 72);
            _songsText.enableAutoSizing = true;
            _songsText.fontSizeMin = 18;
            _songsText.fontSizeMax = 38;
            _songsText.characterSpacing = 2;

            GarageDays.At(GarageDays.SectionLabel(form, "GIG LOOK").rectTransform, 64, 540, 600, 34);
            _lookControl = GarageControl.ChoiceRow(form, "Gig look", GigLook.StyleLabels, out _selectLook);
            GarageDays.At((UnityEngine.RectTransform) _lookControl.transform, 60, 574, 640, 72);

            GarageDays.At(GarageDays.SectionLabel(form, "VOICE").rectTransform, 734, 540, 300, 34);
            _voiceControl = GarageControl.ChoiceRow(form, "Voice", CareerVoice.Labels, out _selectVoice);
            GarageDays.At((UnityEngine.RectTransform) _voiceControl.transform, 730, 574, 310, 72);

            // Rehearsal note (details), status and the inked progress bar at the bottom of the sheet.
            var note = GarageDays.Hand(form, "", 26, GarageDays.Brown);
            note.textWrappingMode = TMPro.TextWrappingModes.Normal;
            note.alignment = TMPro.TextAlignmentOptions.TopLeft;
            GarageDays.At(note.rectTransform, 64, 650, 960, 36);
            note.enableAutoSizing = true;
            note.fontSizeMin = 18;
            note.fontSizeMax = 26;
            var status = GarageDays.Hand(form, "", 28, GarageDays.Red);
            status.alignment = TMPro.TextAlignmentOptions.MidlineRight;
            GarageDays.At(status.rectTransform, 600, 684, 440, 34);
            var progress = GarageDays.InkProgress(form, out var fill);
            GarageDays.At(progress, 64, 700, 520, 10);
            UseStatusViews(status, progress, fill, note);

            _startControl = GarageControl.StampButton(transform, "Start", "LET'S MAKE SOME NOISE");
            GarageDays.At((UnityEngine.RectTransform) _startControl.transform, 60, 905, 660, 82);

            // The Polaroid, taped to the wall.
            var polaroid = GarageDays.Polaroid(transform, GarageDays.LoadSprite("polaroid_garage"), "Where it all started...");
            GarageDays.At(polaroid, 1230, 196, 610, 720);
            polaroid.localRotation = UnityEngine.Quaternion.Euler(0, 0, 3f);
            var tape = GarageDays.Tape(polaroid, -4f);
            tape.anchorMin = new UnityEngine.Vector2(0.5f, 1f);
            tape.anchorMax = new UnityEngine.Vector2(0.5f, 1f);
            tape.anchoredPosition = new UnityEngine.Vector2(0, 4);

            _bandControl.OnConfirm = () => Guarded(() => EditName().Forget());
            _difficultyControl.OnConfirm = () => Guarded(() => ChangeDifficulty(1));
            _difficultyControl.OnLeft = () => Guarded(() => ChangeDifficulty(-1));
            _difficultyControl.OnRight = () => Guarded(() => ChangeDifficulty(1));
            _instrumentControl.OnConfirm = () => Guarded(() => ChangeInstrument(1));
            _instrumentControl.OnLeft = () => Guarded(() => ChangeInstrument(-1));
            _instrumentControl.OnRight = () => Guarded(() => ChangeInstrument(1));
            _songsControl.OnConfirm = () => Guarded(PressSongs);
            _songsControl.OnLeft = () => Guarded(() => FlipSongs(-1));
            _songsControl.OnRight = () => Guarded(() => FlipSongs(1));
            _lookControl.OnConfirm = () => Guarded(() => ChangeLook(1));
            _lookControl.OnLeft = () => Guarded(() => ChangeLook(-1));
            _lookControl.OnRight = () => Guarded(() => ChangeLook(1));
            _voiceControl.OnConfirm = () => Guarded(() => ChangeVoice(1));
            _voiceControl.OnLeft = () => Guarded(() => ChangeVoice(-1));
            _voiceControl.OnRight = () => Guarded(() => ChangeVoice(1));
            _startControl.OnConfirm = () => Guarded(() =>
            {
                _startControl.Stamp();
                Create().Forget();
            });

            AddNavigatable(_bandControl, "");
            AddNavigatable(_difficultyControl, "");
            AddNavigatable(_instrumentControl, "");
            AddNavigatable(_songsControl, "");
            AddNavigatable(_lookControl, "");
            AddNavigatable(_voiceControl, "");
            AddNavigatable(_startControl, "");
        }

        /// <summary>Runs an input action unless a scan, story or dialog is in progress (like AddRow does).</summary>
        private void Guarded(Action action)
        {
            if (!Busy)
            {
                action();
            }
        }

        protected override System.Collections.Generic.List<YARG.Menu.Navigation.NavigationScheme.Entry> BuildScheme()
        {
            var entries = base.BuildScheme();
            entries.Add(new YARG.Menu.Navigation.NavigationScheme.Entry(YARG.Core.Input.MenuAction.Left,
                "Menu.Common.Previous", () => GarageControl.Step(SelectedControl(), false)));
            entries.Add(new YARG.Menu.Navigation.NavigationScheme.Entry(YARG.Core.Input.MenuAction.Right,
                "Menu.Common.Next", () => GarageControl.Step(SelectedControl(), true)));
            return entries;
        }

        private GarageControl SelectedControl()
        {
            return Group.SelectedBehaviour as GarageControl;
        }

        protected override void OnShown()
        {
            ReloadPacks();
            Refresh();
            SelectRow(_returnToSongs ? SongsRow : DifficultyRow);
            _returnToSongs = false;
        }

        /// <summary>
        /// Reads the pack folder again, so a pack dropped in shows up without a restart. Keeps the selected pack
        /// by file name; if it is gone, falls back to the whole library.
        /// </summary>
        private void ReloadPacks()
        {
            string selected = Pack?.FileName;
            _packs = CareerPacks.Load(out _packsFailed);
            if (_source < SourceFirstPack)
            {
                return;
            }

            int index = -1;
            for (int i = 0; selected != null && i < _packs.Count; i++)
            {
                if (string.Equals(_packs[i].FileName, selected, StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }
            _source = index >= 0 ? SourceFirstPack + index : SourceLibrary;
        }

        private static YargPlayer FirstHuman()
        {
            return PlayerContainer.Players.FirstOrDefault(p => !p.Profile.IsBot);
        }

        /// <summary>Shows the current choices and each field's note, in place.</summary>
        private void Refresh()
        {
            SetStatus("");
            SetProgress(null);

            var player = FirstHuman();
            string playerLine = player != null
                ? $"Player: {player.Profile.Name}"
                : "No player connected. Connect a profile in Profiles first.";

            string band = CareerFlow.CleanBandName(_bandName);
            string instrument = CareerFlow.InstrumentName(_instrument);
            string difficulty = CareerFlow.DifficultyName(_difficulty);

            _bandText.text = band;
            _selectDifficulty(Array.IndexOf(CareerFlow.OfferedDifficulties, _difficulty));
            _instrumentText.text = instrument;
            _songsText.text = SongsText();
            _songsControl.OpensPage = PickOwn;
            _selectLook((int) _look);
            _selectVoice(_voice);

            SetDetails(_bandControl, "Your band's name. Press to rename.  ·  " + playerLine);
            SetDetails(_difficultyControl,
                "Songs are picked from your library at this difficulty. Left/Right or press to change.  ·  " + playerLine);
            SetDetails(_instrumentControl, "Guitar or bass. Left/Right or press to change.  ·  " + playerLine);
            SetDetails(_songsControl, SongsDetails());
            SetDetails(_lookControl, _look == GigNoteStyle.GuitarHero
                ? "Notes and lane for this career's gigs. YARG's Circular theme is still in beta. Fine-tune it later in Settings."
                : "Notes and lane for this career's gigs; Quickplay keeps your profile's look. Fine-tune it later in Settings.");
            SetDetails(_voiceControl, "Who cheers (or groans) when a song ends. Left/Right or press to change.");
            SetDetails(_startControl, $"Slot {_slot}  ·  {band}  ·  {instrument} on {difficulty}  ·  {playerLine}");
        }

        private async UniTaskVoid EditName()
        {
            Busy = true;
            try
            {
                string name = await CareerDialogs.TextAsync("Band name", Lifetime);
                if (name != null)
                {
                    _bandName = CareerFlow.CleanBandName(name);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                Busy = false;
            }
            Refresh();
            SelectRow(BandRow);
            _bandControl.Stamp();
        }

        private void ChangeLook(int delta)
        {
            int count = GigLook.StyleLabels.Count;
            _look = (GigNoteStyle) ((((int) _look + delta) % count + count) % count);
            Refresh();
            _lookControl.Stamp();
        }

        private void ChangeVoice(int delta)
        {
            int count = CareerVoice.All.Count;
            _voice = ((_voice + delta) % count + count) % count;
            Refresh();
            _voiceControl.Stamp();
        }

        private void ChangeInstrument(int delta)
        {
            _instrument = CareerFlow.Step(CareerFlow.OfferedInstruments, _instrument, delta);
            Refresh();
            _instrumentControl.Stamp();
            NudgePaper();
            CheckSelectedPack();
        }

        private void ChangeDifficulty(int delta)
        {
            _difficulty = CareerFlow.Step(CareerFlow.OfferedDifficulties, _difficulty, delta);
            CareerSounds.PlayDifficulty(_difficulty);
            Refresh();
            _difficultyControl.Stamp();
            NudgePaper();
            CheckSelectedPack();
        }

        private string SongsText()
        {
            var pack = Pack;
            if (pack != null)
            {
                return $"PACK · {pack.Name}";
            }
            if (!PickOwn)
            {
                return "WHOLE LIBRARY";
            }
            int n = _lastList != null && _lastInstrument == _instrument && _lastDifficulty == _difficulty
                ? _lastList.PickedEligibleCount
                : Picks().Count;
            return $"PICK MY OWN · {n} picked";
        }

        /// <summary>The last picks, read from the picks file the first time picking is used.</summary>
        private List<string> Picks()
        {
            return _picks ??= PicksStore.Load(CareerRuntime.CareerDir);
        }

        private string SongsDetails()
        {
            string details;
            var pack = Pack;
            if (pack != null)
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(pack.By))
                {
                    parts.Add("by " + pack.By);
                }
                if (!string.IsNullOrWhiteSpace(pack.About))
                {
                    parts.Add(pack.About);
                }
                parts.Add(ReadinessFresh(pack) ? PackTiers.ReadinessText(_readiness) : "Checking your library…");
                details = string.Join("  ·  ", parts);
            }
            else
            {
                details = "Build the tour from your whole library, only from songs you pick, or from a career pack. "
                    + "Left/Right to switch, press to pick.";
            }
            if (_packsFailed > 0)
            {
                details += _packsFailed == 1
                    ? "  ·  1 pack could not be read: see log"
                    : $"  ·  {_packsFailed} packs could not be read: see log";
            }
            return details;
        }

        /// <summary>Whether the cached readiness is for this pack at the current instrument and difficulty.</summary>
        private bool ReadinessFresh(CareerPack pack)
        {
            return _readiness != null && _readinessPack == pack && _readinessInstrument == _instrument
                && _readinessDifficulty == _difficulty;
        }

        /// <summary>Left/Right on SONGS: whole library, pick my own, then each pack, round and round.</summary>
        private void FlipSongs(int delta)
        {
            int count = SourceFirstPack + (_packs?.Count ?? 0);
            _source = ((_source + delta) % count + count) % count;
            Refresh();
            _songsControl.Stamp();
            NudgePaper();
            CheckSelectedPack();
        }

        /// <summary>Green on SONGS: switch to picking, or (already picking) open the song picker. Nothing extra on a pack.</summary>
        private void PressSongs()
        {
            if (Pack != null)
            {
                return;
            }
            if (!PickOwn)
            {
                _source = SourceCustom;
                Refresh();
                _songsControl.Stamp();
                NudgePaper();
                return;
            }
            OpenPicker().Forget();
        }

        /// <summary>Works out the selected pack's readiness (unless already known) and shows it on the Songs line.</summary>
        private void CheckSelectedPack()
        {
            var pack = Pack;
            if (pack != null && !ReadinessFresh(pack))
            {
                ShowReadiness(pack).Forget();
            }
        }

        private async UniTaskVoid ShowReadiness(CareerPack pack)
        {
            if (await CheckPack(pack) != null)
            {
                Refresh();
            }
        }

        /// <summary>
        /// How much of the pack the library covers at the current instrument and difficulty, with the progress bar;
        /// cached for the Songs line. Null when cancelled (Back, or the menu closed) or when it failed (after telling
        /// the player).
        /// </summary>
        private async UniTask<PackReadiness> CheckPack(CareerPack pack)
        {
            var ct = Lifetime;
            var instrument = _instrument;
            var difficulty = _difficulty;
            Busy = true;
            BackCancelsBusy = true;
            SetStatus("Checking your library…");
            SetProgress(0f);

            PackReadiness readiness;
            try
            {
                readiness = await CareerRuntime.Service.PackReadinessAsync(pack, instrument, difficulty, ProgressSink(), ct);
                await UniTask.SwitchToMainThread();
                ct.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception e)
            {
                await UniTask.SwitchToMainThread();
                if (ct.IsCancellationRequested)
                {
                    return null;
                }
                YargLogger.LogException(e, "Career: failed to check a career pack");
                Done();
                await Message("Couldn't read your songs", "Something went wrong: " + e.Message);
                return null;
            }

            Done();
            _readiness = readiness;
            _readinessPack = pack;
            _readinessInstrument = instrument;
            _readinessDifficulty = difficulty;
            return readiness;
        }

        /// <summary>
        /// Some of the pack's songs are missing. If the first venue lacks any, lists them with a chart search for
        /// each; either way offers to fill the gaps with other songs from the library. When only later venues
        /// lack songs, they can also be kept locked.
        /// </summary>
        private async UniTask<GateChoice> ShowStartGate(CareerPack pack, PackReadiness readiness)
        {
            int missingAll = readiness.Total - readiness.Ready;
            string title = missingAll == 1 ? "1 song missing" : $"{missingAll} songs missing";
            string[] buttons;
            string body;
            var names = readiness.MissingFirstVenue.Select(SongName).ToArray();
            if (!readiness.CanStart)
            {
                string venue = pack.Venues.Count > 0 ? pack.Venues[0].Name : "first venue";
                body = PackTiers.StartGateText(readiness, venue) + ":\n\n"
                    + string.Join("\n", names.Select((name, i) => $"{i + 1}.  {name}"))
                    + "\n\nPick a number to search for its chart, or Fill in to play other songs from your "
                    + "library in the missing spots for now.";
                buttons = names.Select((_, i) => $"Search {i + 1}").Append("Fill in").Append("Back").ToArray();
            }
            else
            {
                body = (missingAll == 1 ? "1 song of this setlist isn't" : $"{missingAll} songs of this setlist aren't")
                    + " in your library (or not charted for this instrument and difficulty).\n\n"
                    + "Fill in plays other songs from your library in those spots. Keep locked leaves them locked "
                    + "until you install them. Either way, an installed song takes its spot back.";
                buttons = new[] { "Fill in", "Keep locked", "Back" };
            }

            Busy = true;
            try
            {
                int choice = await CareerDialogs.ChoiceAsync(title, body, Lifetime, buttons);
                if (choice < 0 || choice >= buttons.Length)
                {
                    return GateChoice.Back;
                }
                switch (buttons[choice])
                {
                    case "Fill in":
                        return GateChoice.FillIn;
                    case "Keep locked":
                        return GateChoice.KeepLocked;
                    case "Back":
                        return GateChoice.Back;
                }
                var spellings = readiness.MissingFirstVenue[choice].Spellings;
                if (spellings.Count > 0)
                {
                    await CareerPacks.ShowSearch(spellings[0], Lifetime);
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                Busy = false;
            }
            return GateChoice.Back;
        }

        private enum GateChoice { Back, FillIn, KeepLocked }

        private static string SongName(PackSong song)
        {
            var s = song.Spellings.Count > 0 ? song.Spellings[0] : null;
            return s == null ? "?" : $"{s.Artist} - {s.Title}";
        }

        private async UniTaskVoid OpenPicker()
        {
            var eligible = await ScoreLibrary();
            if (eligible == null)
            {
                return;
            }

            var instrument = _instrument;
            var difficulty = _difficulty;
            CareerMenus.SongPicker.SetContext(eligible, Picks(), list =>
            {
                _lastList = list;
                _lastInstrument = instrument;
                _lastDifficulty = difficulty;
                _picks = list.AllPicked.ToList();
                _returnToSongs = true;
            });
            TurnForward(() => Manager.PushMenu(MenuManager.Menu.CareerSongPicker));
        }

        /// <summary>
        /// Scores the library for the current instrument and difficulty, with the progress bar. Null when
        /// cancelled (Back, or the menu closed) or when it failed (after telling the player).
        /// </summary>
        private async UniTask<IReadOnlyList<ScoredSong>> ScoreLibrary()
        {
            var ct = Lifetime;
            Busy = true;
            BackCancelsBusy = true;
            SetStatus("Scoring your library…");
            SetProgress(0f);

            IReadOnlyList<ScoredSong> eligible;
            try
            {
                eligible = await CareerRuntime.Service.ScoreLibraryAsync(_instrument, _difficulty, ProgressSink(), ct);
                await UniTask.SwitchToMainThread();
                ct.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception e)
            {
                await UniTask.SwitchToMainThread();
                if (ct.IsCancellationRequested)
                {
                    return null;
                }
                YargLogger.LogException(e, "Career: failed to score the library");
                Done();
                await Message("Couldn't read your songs", "Something went wrong: " + e.Message);
                return null;
            }

            Done();
            return eligible;
        }

        /// <summary>The sheet shifts a little under the pen, then settles.</summary>
        private void NudgePaper()
        {
            _frontSheet.DOKill();
            _frontSheet.localRotation = UnityEngine.Quaternion.Euler(0, 0, FrontTilt);
            _frontSheet.DOPunchRotation(new UnityEngine.Vector3(0, 0, 0.5f), 0.25f, 4, 0.5f).SetUpdate(true);
        }

        protected override void OnDisable()
        {
            if (_frontSheet != null)
            {
                _frontSheet.DOKill();
                _frontSheet.localRotation = UnityEngine.Quaternion.Euler(0, 0, FrontTilt);
            }
            base.OnDisable();
        }

        private async UniTaskVoid Create()
        {
            var ct = Lifetime;
            var player = FirstHuman();
            if (player == null)
            {
                await Message("No player", "Connect a profile in Profiles (not a bot), then come back.");
                return;
            }

            var profile = player.Profile;
            if (!profile.GameMode.PossibleInstruments().Contains(_instrument))
            {
                await Message("Wrong game mode",
                    $"{profile.Name}'s profile isn't set up for {CareerFlow.InstrumentName(_instrument)}. " +
                    "Change its game mode to Five Fret Guitar in Profiles, then come back.");
                return;
            }

            var pack = Pack;
            bool fillGaps = false;
            if (pack != null)
            {
                var readiness = await CheckPack(pack);
                if (readiness == null)
                {
                    return;
                }
                Refresh();
                if (readiness.Ready < readiness.Total)
                {
                    var gate = await ShowStartGate(pack, readiness);
                    if (gate == GateChoice.Back)
                    {
                        return;
                    }
                    fillGaps = gate == GateChoice.FillIn;
                }
            }

            List<string> pool = null;
            if (PickOwn)
            {
                var eligible = await ScoreLibrary();
                if (eligible == null)
                {
                    return;
                }
                var picked = new PickerList(eligible, Picks());
                if (picked.PickedEligibleCount < PickerList.MinPicks)
                {
                    await Message("Not enough songs", CareerFlow.NotEnoughPicksMessage(picked.PickedEligibleCount));
                    return;
                }
                pool = Picks();
            }

            Busy = true;
            BackCancelsBusy = true;
            SetStatus("Scoring your library…");
            SetProgress(0f);

            CreateResult result;
            CareerSave save;
            string band = CareerFlow.CleanBandName(_bandName);
            try
            {
                (result, save) = await CareerRuntime.Service.CreateAsync(_slot, profile.Id, band, _instrument,
                    _difficulty, Environment.TickCount, ProgressSink(), ct, pool, pack, fillGaps);
                await UniTask.SwitchToMainThread();
                ct.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                await UniTask.SwitchToMainThread();
                if (ct.IsCancellationRequested)
                {
                    return;
                }
                YargLogger.LogException(e, "Career: failed to create a career");
                Done();
                bool io = e is IOException || e is UnauthorizedAccessException;
                await Message("Couldn't create career",
                    io ? "The career couldn't be saved. Check the disk and try again." : "Something went wrong: " + e.Message);
                return;
            }

            Done();
            switch (result)
            {
                case CreateResult.NotEnoughSongs:
                    await Message("Not enough songs", CareerFlow.NotEnoughSongsMessage(_instrument, _difficulty));
                    return;
                case CreateResult.FirstVenueMissing:
                {
                    // The library changed since the check: show what is missing now.
                    var readiness = await CheckPack(pack);
                    if (readiness == null)
                    {
                        return;
                    }
                    Refresh();
                    await Message(fillGaps ? "Not enough songs" : "Your library changed", fillGaps
                        ? "Your library doesn't have enough other songs to fill the first venue's missing spots."
                        : "Your songs changed while the tour was being set up. Try again.");
                    return;
                }
                case CreateResult.SlotOccupied:
                    await Message("Slot taken", $"Slot {_slot} already has a career.");
                    if (!ct.IsCancellationRequested)
                    {
                        TurnBack(Manager.PopMenu);
                    }
                    return;
            }

            save.Voice = CareerVoice.All[_voice];
            if (_look != GigNoteStyle.MyProfile || save.Voice != CareerVoice.Male)
            {
                if (_look != GigNoteStyle.MyProfile)
                {
                    GigLook.SetStyle(save, _look);
                }
                try
                {
                    CareerRuntime.Service.Save(save);
                }
                catch (Exception e)
                {
                    YargLogger.LogException(e, "Career: saving the gig look and voice failed");
                }
            }

            // The career exists now: queue its intro (it pops up on the map once the manager has written it).
            CareerStory.Tell(save, StoryBeatKind.CareerIntro, 0);

            // Leave the slots menu under the map so Back from the map goes to the slots.
            TurnForward(() =>
            {
                Manager.PopMenu();
                CareerMenus.TierMap.SetSave(save);
                Manager.PushMenu(MenuManager.Menu.CareerTierMap);
            });
        }

        private void Done()
        {
            Busy = false;
            BackCancelsBusy = false;
            SetStatus("");
            SetProgress(null);
        }

        private async UniTask Message(string title, string text)
        {
            Busy = true;
            try
            {
                await CareerDialogs.MessageAsync(title, text, Lifetime);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                Busy = false;
            }
        }
    }
}
