using System;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using YARG.Career.Model;
using YARG.Career.Progression;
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
        private Difficulty _difficulty = Difficulty.Expert;

        /// <summary>Sets the (empty) slot the career goes in. Call before pushing the menu.</summary>
        public void SetSlot(int slot)
        {
            _slot = slot;
            _bandName = null;
        }

        // Navigation order = visual order, top to bottom.
        private const int BandRow = 0;
        private const int DifficultyRow = 1;
        private const int InstrumentRow = 2;

        private const float FrontTilt = -1f;

        private GarageControl _bandControl;
        private GarageControl _difficultyControl;
        private GarageControl _instrumentControl;
        private GarageControl _startControl;
        private TMPro.TextMeshProUGUI _bandText;
        private TMPro.TextMeshProUGUI _instrumentText;
        private Action<int> _selectDifficulty;
        private UnityEngine.RectTransform _frontSheet;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, "<color=#A13B30>01</color> / THE BEGINNING");

            // Paper: two crooked sheets (decoration), with the fields on an unrotated layer above them.
            var back = GarageDays.PaperSheet(transform, 1.4f);
            GarageDays.At(back, 74, 186, 1060, 700);
            _frontSheet = GarageDays.PaperSheet(transform, FrontTilt);
            GarageDays.At(_frontSheet, 60, 175, 1070, 700);

            var form = CareerMenus.NewRect("Form", transform);
            GarageDays.At(form, 60, 175, 1070, 700);

            var banner = GarageDays.TitleBanner(form, "START A BAND.");
            var bannerRect = (UnityEngine.RectTransform) banner.transform.parent;
            GarageDays.At(bannerRect, -24, 36, 700, 112);
            bannerRect.localRotation = UnityEngine.Quaternion.Euler(0, 0, 1.2f);

            var scrawl = GarageDays.Hand(form, "est. in a garage", 30, GarageDays.Red);
            GarageDays.At(scrawl.rectTransform, 760, 70, 280, 44);
            scrawl.rectTransform.localRotation = UnityEngine.Quaternion.Euler(0, 0, 5f);

            GarageDays.At(GarageDays.SectionLabel(form, "BAND NAME").rectTransform, 64, 178, 600, 34);
            _bandControl = GarageControl.TextStrip(form, "Band", out _bandText);
            GarageDays.At((UnityEngine.RectTransform) _bandControl.transform, 60, 216, 760, 84);

            GarageDays.At(GarageDays.SectionLabel(form, "DIFFICULTY").rectTransform, 64, 330, 600, 34);
            var difficultyNames = CareerFlow.OfferedDifficulties.Select(CareerFlow.DifficultyName).ToArray();
            _difficultyControl = GarageControl.ChoiceRow(form, "Difficulty", difficultyNames, out _selectDifficulty);
            GarageDays.At((UnityEngine.RectTransform) _difficultyControl.transform, 60, 368, 900, 76);

            GarageDays.At(GarageDays.SectionLabel(form, "INSTRUMENT").rectTransform, 64, 474, 600, 34);
            _instrumentControl = GarageControl.ArrowSelector(form, "Instrument", out _instrumentText);
            GarageDays.At((UnityEngine.RectTransform) _instrumentControl.transform, 60, 512, 560, 76);

            // Rehearsal note (details), status and the inked progress bar at the bottom of the sheet.
            var note = GarageDays.Hand(form, "", 26, GarageDays.Brown);
            note.textWrappingMode = TMPro.TextWrappingModes.Normal;
            note.alignment = TMPro.TextAlignmentOptions.TopLeft;
            GarageDays.At(note.rectTransform, 64, 604, 960, 64);
            var status = GarageDays.Hand(form, "", 28, GarageDays.Red);
            status.alignment = TMPro.TextAlignmentOptions.MidlineRight;
            GarageDays.At(status.rectTransform, 600, 650, 440, 40);
            var progress = GarageDays.InkProgress(form, out var fill);
            GarageDays.At(progress, 64, 668, 520, 10);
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
            _startControl.OnConfirm = () => Guarded(() =>
            {
                _startControl.Stamp();
                Create().Forget();
            });

            AddNavigatable(_bandControl, "");
            AddNavigatable(_difficultyControl, "");
            AddNavigatable(_instrumentControl, "");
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
            Refresh();
            SelectRow(DifficultyRow);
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

            SetDetails(_bandControl, "Your band's name. Press to rename.  ·  " + playerLine);
            SetDetails(_difficultyControl,
                "Songs are picked from your library at this difficulty. Left/Right or press to change.  ·  " + playerLine);
            SetDetails(_instrumentControl, "Guitar or bass. Left/Right or press to change.  ·  " + playerLine);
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

        private void ChangeInstrument(int delta)
        {
            _instrument = CareerFlow.Step(CareerFlow.OfferedInstruments, _instrument, delta);
            Refresh();
            _instrumentControl.Stamp();
            NudgePaper();
        }

        private void ChangeDifficulty(int delta)
        {
            _difficulty = CareerFlow.Step(CareerFlow.OfferedDifficulties, _difficulty, delta);
            Refresh();
            _difficultyControl.Stamp();
            NudgePaper();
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
                    _difficulty, Environment.TickCount, ProgressSink(), ct);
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
                case CreateResult.SlotOccupied:
                    await Message("Slot taken", $"Slot {_slot} already has a career.");
                    if (!ct.IsCancellationRequested)
                    {
                        TurnBack(Manager.PopMenu);
                    }
                    return;
            }

            // The career exists now: tell its intro, then go to the tour map.
            Busy = true;
            try
            {
                await StoryPanel.TellAsync(save, StoryBeatKind.CareerIntro, 0, null, save.BandName, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                Busy = false;
            }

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
