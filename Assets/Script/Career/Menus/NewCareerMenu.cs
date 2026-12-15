using System;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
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

        protected override void OnShown()
        {
            Refresh(0);
        }

        private static YargPlayer FirstHuman()
        {
            return PlayerContainer.Players.FirstOrDefault(p => !p.Profile.IsBot);
        }

        private void Refresh(int select)
        {
            ClearRows();
            SetStatus("");
            SetProgress(null);

            var player = FirstHuman();
            string playerLine = player != null
                ? $"Player: {player.Profile.Name}"
                : "No player connected. Connect a profile in Profiles first.";

            string band = CareerFlow.CleanBandName(_bandName);
            AddRow($"Band: {band}", () => EditName().Forget(), "Your band's name.\n\n" + playerLine);
            AddRow($"Instrument: {CareerFlow.InstrumentName(_instrument)}", () => PickInstrument().Forget(),
                "Guitar or bass.\n\n" + playerLine);
            AddRow($"Difficulty: {CareerFlow.DifficultyName(_difficulty)}", () => PickDifficulty().Forget(),
                "Songs are picked from your library at this difficulty.\n\n" + playerLine);
            AddRow("Start career", () => Create().Forget(),
                $"Slot {_slot}\n{band}\n{CareerFlow.InstrumentName(_instrument)} on {CareerFlow.DifficultyName(_difficulty)}\n\n" +
                playerLine);
            SelectRow(select);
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
            Refresh(0);
        }

        private async UniTaskVoid PickInstrument()
        {
            Busy = true;
            try
            {
                var options = CareerFlow.OfferedInstruments;
                int choice = await CareerDialogs.ListAsync("Instrument", Lifetime,
                    options.Select(CareerFlow.InstrumentName).ToArray());
                if (choice >= 0)
                {
                    _instrument = options[choice];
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
            Refresh(1);
        }

        private async UniTaskVoid PickDifficulty()
        {
            Busy = true;
            try
            {
                var options = CareerFlow.OfferedDifficulties;
                int choice = await CareerDialogs.ListAsync("Difficulty", Lifetime,
                    options.Select(CareerFlow.DifficultyName).ToArray());
                if (choice >= 0)
                {
                    _difficulty = options[choice];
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
            Refresh(2);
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
                        Manager.PopMenu();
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
            Manager.PopMenu();
            CareerMenus.TierMap.SetSave(save);
            Manager.PushMenu(MenuManager.Menu.CareerTierMap);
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
