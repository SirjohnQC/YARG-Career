using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Menu;

namespace YARG.Career.Menus
{
    /// <summary>The career's tiers, locked or unlocked, with their stars.</summary>
    public class TierMapMenu : CareerMenuBase
    {
        private CareerSave _save;
        private int _selected = -1;

        /// <summary>Sets the career to show; <paramref name="selected"/> is the tier to select (-1: current).</summary>
        public void SetSave(CareerSave save, int selected = -1)
        {
            _save = save;
            _selected = selected;
        }

        /// <summary>Next time the map opens, select the current (newest unlocked) tier.</summary>
        public void FocusCurrentTier()
        {
            _selected = -1;
        }

        protected override void OnShown()
        {
            ClearRows();
            if (_save == null)
            {
                SetStatus("No career loaded.");
                return;
            }

            SetStatus($"{_save.BandName}: {CareerProgress.TotalStars(_save)} stars");
            for (int i = 0; i < _save.Tiers.Count; i++)
            {
                var tier = _save.Tiers[i];
                int index = i;
                if (!tier.Unlocked)
                {
                    AddRow($"{i + 1}. {tier.Name} - Locked", () => Locked().Forget(),
                        $"<b>{tier.Name}</b>\n\nPass the previous tier's encore to unlock it.", dimmed: true);
                    continue;
                }

                int passed = tier.Songs.Count(s => s.Passed) + (tier.Encore != null && tier.Encore.Passed ? 1 : 0);
                int total = tier.Songs.Count + (tier.Encore != null ? 1 : 0);
                string done = CareerProgress.IsTierComplete(tier) ? " - Done" : "";
                AddRow($"{i + 1}. {tier.Name} - {CareerFlow.TierStars(tier)} stars{done}", () => OpenTier(index),
                    $"<b>{tier.Name}</b>\n\n{tier.Theme}\n\n{passed} of {total} songs passed\n{CareerFlow.TierStars(tier)} stars");
            }
            SelectRow(_selected >= 0 ? _selected : _save.CurrentTierIndex);
        }

        private void OpenTier(int index)
        {
            _selected = index;
            CareerMenus.Tier.SetContext(_save, index, null, null);
            Manager.PushMenu(MenuManager.Menu.CareerTier);
        }

        private async UniTaskVoid Locked()
        {
            Busy = true;
            try
            {
                await CareerDialogs.MessageAsync("Locked", "Pass the previous tier's encore to unlock this tier.", Lifetime);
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
