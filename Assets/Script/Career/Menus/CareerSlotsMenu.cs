using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using YARG.Career.Model;
using YARG.Career.Persistence;
using YARG.Career.Progression;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>The three career slots: Empty (start a new career), a career, or a damaged save.</summary>
    public class CareerSlotsMenu : CareerMenuBase
    {
        private readonly CareerSave[] _saves = new CareerSave[CareerStore.SlotCount];
        private readonly SlotState[] _states = new SlotState[CareerStore.SlotCount];
        private string _initError;

        protected override void OnShown()
        {
            CareerRuntime.WarmUpStoryModel();
            Refresh(SelectedRow);
        }

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            var entries = base.BuildScheme();
            entries.Add(new NavigationScheme.Entry(MenuAction.Yellow, "Menu.Common.Delete", () => DeleteSelected()));
            return entries;
        }

        private CareerStore Store()
        {
            return new CareerStore(CareerRuntime.CareerDir);
        }

        private void Refresh(int select)
        {
            ClearRows();
            SetStatus("");
            _initError = null;

            try
            {
                CareerRuntime.EnsureInitialized();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: failed to start career mode");
                _initError = "Career mode couldn't start: " + e.Message;
                SetStatus(_initError);
                return;
            }

            var store = Store();
            for (int slot = 1; slot <= CareerStore.SlotCount; slot++)
            {
                int i = slot - 1;
                _saves[i] = null;
                try
                {
                    _states[i] = store.GetSlotState(slot);
                    if (_states[i] == SlotState.Ok)
                    {
                        _saves[i] = store.Load(slot);
                        if (_saves[i] == null)
                        {
                            // Changed between the check and the load.
                            _states[i] = store.GetSlotState(slot);
                        }
                    }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    _states[i] = SlotState.Damaged;
                }

                int captured = slot;
                switch (_states[i])
                {
                    case SlotState.Empty:
                        AddRow($"Slot {slot}: Empty", () => NewCareer(captured), "Start a new career here.");
                        break;
                    case SlotState.Ok:
                        AddRow(CareerFlow.SlotLabel(slot, _saves[i]), () => Open(captured), Describe(_saves[i]));
                        break;
                    default:
                        AddRow($"Slot {slot}: Damaged save", () => Damaged(captured).Forget(),
                            "This save can't be read. It may be in use by another program, or broken.\n\n" +
                            "Select it to retry or delete it.");
                        break;
                }
            }
            SelectRow(select);
        }

        private static string Describe(CareerSave save)
        {
            int tier = save.CurrentTierIndex;
            return $"<b>{save.BandName}</b>\n\n" +
                   $"{CareerFlow.InstrumentName(save.Instrument)} on {CareerFlow.DifficultyName(save.Difficulty)}\n" +
                   $"Tier {tier + 1} of {save.Tiers.Count}: {save.Tiers[tier].Name}\n" +
                   $"{CareerProgress.TotalStars(save)} stars\n\n" +
                   "Yellow: delete this career.";
        }

        private void NewCareer(int slot)
        {
            if (_initError != null)
            {
                return;
            }
            CareerMenus.NewCareer.SetSlot(slot);
            Manager.PushMenu(MenuManager.Menu.NewCareer);
        }

        private void Open(int slot)
        {
            var save = _saves[slot - 1];
            if (save == null)
            {
                return;
            }
            CareerMenus.TierMap.SetSave(save);
            Manager.PushMenu(MenuManager.Menu.CareerTierMap);
        }

        private async UniTaskVoid Damaged(int slot)
        {
            Busy = true;
            int row = SelectedRow;
            try
            {
                int choice = await CareerDialogs.ChoiceAsync("Damaged save",
                    $"Slot {slot} can't be read.", Lifetime, "Retry", "Delete", "Cancel");
                if (choice == 1)
                {
                    await ConfirmAndDelete(slot);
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
            Refresh(row);
        }

        private void DeleteSelected()
        {
            if (Busy || _initError != null)
            {
                return;
            }
            int slot = SelectedRow + 1;
            if (slot < 1 || slot > CareerStore.SlotCount || _states[slot - 1] == SlotState.Empty)
            {
                return;
            }
            DeleteFlow(slot).Forget();
        }

        private async UniTaskVoid DeleteFlow(int slot)
        {
            Busy = true;
            int row = SelectedRow;
            try
            {
                await ConfirmAndDelete(slot);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                Busy = false;
            }
            Refresh(row);
        }

        private async UniTask ConfirmAndDelete(int slot)
        {
            int choice = await CareerDialogs.ChoiceAsync("Delete career?",
                $"Slot {slot} will be deleted. This can't be undone.", Lifetime, "Cancel", "Delete");
            if (choice != 1)
            {
                return;
            }

            try
            {
                Store().Delete(slot);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                YargLogger.LogException(e, "Career: failed to delete a save");
                await CareerDialogs.MessageAsync("Couldn't delete", "The save is in use or read-only. Try again.", Lifetime);
            }
        }
    }
}
