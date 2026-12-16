using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using YARG.Career.Model;
using YARG.Career.Persistence;
using YARG.Career.Progression;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The three career slots as taped index cards: Empty (start a new career), a career, or a damaged save.
    /// </summary>
    public class CareerSlotsMenu : CareerMenuBase
    {
        private readonly CareerSave[] _saves = new CareerSave[CareerStore.SlotCount];
        private readonly SlotState[] _states = new SlotState[CareerStore.SlotCount];
        private string _initError;

        private readonly GarageControl[] _cards = new GarageControl[CareerStore.SlotCount];
        private readonly TextMeshProUGUI[] _cardTitles = new TextMeshProUGUI[CareerStore.SlotCount];
        private readonly TextMeshProUGUI[] _cardBodies = new TextMeshProUGUI[CareerStore.SlotCount];
        private readonly RectTransform[] _cardThumbs = new RectTransform[CareerStore.SlotCount];
        private readonly RectTransform[] _cardExtras = new RectTransform[CareerStore.SlotCount];
        private static readonly float[] CardTilts = { -2f, 1f, -1f };

        // Back from the save cards leaves career mode: no page turn.
        protected override bool BackTurnsPage => false;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, "<color=#A13B30>00</color> / THE LINEUP");

            var banner = GarageDays.TitleBanner(transform, "PICK YOUR BAND.");
            GarageDays.At((RectTransform) banner.transform.parent, 60, 170, 760, 112);

            for (int i = 0; i < CareerStore.SlotCount; i++)
            {
                int index = i;
                var card = GarageControl.IndexCard(transform, $"Slot {i + 1}", out _cardTitles[i], out _cardBodies[i],
                    out _cardThumbs[i]);
                var rect = (RectTransform) card.transform;
                GarageDays.At(rect, 80 + (i % 3) * 620, 310, 520, 560);
                rect.localRotation = Quaternion.Euler(0, 0, CardTilts[i % CardTilts.Length]);
                _cardExtras[i] = CareerMenus.NewRect("Extras", rect);
                GarageDays.Stretch(_cardExtras[i]);
                card.OnLeft = () => Guarded(() => Group.SelectAt(Mathf.Max(0, index - 1)));
                card.OnRight = () => Guarded(() => Group.SelectAt(Mathf.Min(CareerStore.SlotCount - 1, index + 1)));
                _cards[i] = card;
            }

            var status = GarageDays.Hand(transform, "", 30, GarageDays.Paper);
            status.alignment = TextAlignmentOptions.MidlineLeft;
            status.textWrappingMode = TextWrappingModes.Normal;
            GarageDays.At(status.rectTransform, 80, 900, 1300, 44);
            UseStatusViews(status, null, null, null);

            var hint = GarageDays.Hand(transform, "Yellow: delete a band", 26,
                new Color(GarageDays.Paper.r, GarageDays.Paper.g, GarageDays.Paper.b, 0.6f));
            hint.alignment = TextAlignmentOptions.MidlineLeft;
            hint.rectTransform.localRotation = Quaternion.Euler(0, 0, -2f);
            GarageDays.At(hint.rectTransform, 80, 950, 600, 40);

            // The build version, small and dim, bottom-right above the help bar.
            var version = GarageDays.Text("Version", transform, GarageDays.TypeFont, 22,
                new Color(GarageDays.Paper.r, GarageDays.Paper.g, GarageDays.Paper.b, 0.45f));
            version.text = CareerVersion.Label;
            version.alignment = TextAlignmentOptions.MidlineRight;
            version.textWrappingMode = TextWrappingModes.NoWrap;
            GarageDays.At(version.rectTransform, 1340, 955, 520, 34);
        }

        protected override void OnShown()
        {
            CareerRuntime.WarmUpStoryModel();
            Refresh(SelectedRow);
        }

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            var entries = base.BuildScheme();
            entries.Add(new NavigationScheme.Entry(MenuAction.Yellow, "Menu.Common.Delete", () => DeleteSelected()));
            entries.Add(new NavigationScheme.Entry(MenuAction.Left,
                "Menu.Common.Previous", () => GarageControl.Step(Group.SelectedBehaviour as GarageControl, false)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Right,
                "Menu.Common.Next", () => GarageControl.Step(Group.SelectedBehaviour as GarageControl, true)));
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
                ShowCards(false);
                return;
            }

            ShowCards(true);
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
                ResetCard(i);
                switch (_states[i])
                {
                    case SlotState.Empty:
                        FillEmpty(i);
                        _cards[i].OnConfirm = () => Guarded(() => NewCareer(captured));
                        _cards[i].OpensPage = true;
                        break;
                    case SlotState.Ok:
                        FillCareer(i, _saves[i]);
                        _cards[i].OnConfirm = () => Guarded(() => Open(captured));
                        _cards[i].OpensPage = true;
                        break;
                    default:
                        FillDamaged(i);
                        _cards[i].OnConfirm = () => Guarded(() => Damaged(captured).Forget());
                        _cards[i].OpensPage = false;
                        break;
                }
                AddNavigatable(_cards[i], null);
            }
            SelectRow(select);
        }

        private void ShowCards(bool visible)
        {
            foreach (var card in _cards)
            {
                if (card != null)
                {
                    card.gameObject.SetActive(visible);
                }
            }
        }

        private void ResetCard(int i)
        {
            foreach (Transform child in _cardExtras[i])
            {
                Destroy(child.gameObject);
            }
            foreach (Transform child in _cardThumbs[i])
            {
                Destroy(child.gameObject);
            }
            _cardTitles[i].color = GarageDays.DarkText;
            _cardBodies[i].color = GarageDays.DarkText;
        }

        private void FillEmpty(int i)
        {
            _cardTitles[i].text = "EMPTY";
            _cardTitles[i].color = GarageDays.Olive;
            _cardBodies[i].text = $"Slot {i + 1}\nstart a band here";
            _cardBodies[i].color = GarageDays.Olive;
        }

        private void FillCareer(int i, CareerSave save)
        {
            int tier = CareerFlow.ClampTier(save, save.CurrentTierIndex);
            _cardTitles[i].text = save.BandName;
            _cardBodies[i].text =
                $"{CareerFlow.InstrumentName(save.Instrument)} · {CareerFlow.DifficultyName(save.Difficulty)}\n" +
                $"Venue {tier + 1} of {save.Tiers.Count}:\n{save.Tiers[tier].Name}";

            // Total stars, inked at the bottom-left.
            var stars = GarageDays.Stars(_cardExtras[i], 1, 1, 40);
            stars.anchorMin = stars.anchorMax = new Vector2(0, 0);
            stars.pivot = new Vector2(0, 0);
            stars.anchoredPosition = new Vector2(92, 40);
            var count = GarageDays.Hand(_cardExtras[i], CareerProgress.TotalStars(save).ToString(), 44, GarageDays.Red);
            count.alignment = TextAlignmentOptions.MidlineLeft;
            count.rectTransform.anchorMin = count.rectTransform.anchorMax = new Vector2(0, 0);
            count.rectTransform.pivot = new Vector2(0, 0);
            count.rectTransform.sizeDelta = new Vector2(160, 52);
            count.rectTransform.anchoredPosition = new Vector2(142, 32);

            // A tiny snapshot of where the band is playing now.
            var frame = CareerMenus.NewImage("Snapshot", _cardThumbs[i], GarageDays.PhotoWhite);
            GarageDays.Stretch(frame.rectTransform);
            frame.rectTransform.localRotation = Quaternion.Euler(0, 0, 4f);
            var shade = CareerMenus.NewImage("Shadow", frame.transform, new Color(0, 0, 0, 0.35f));
            GarageDays.Stretch(shade.rectTransform, 5, -7, -5, 7);
            shade.transform.SetAsFirstSibling();
            var photo = GarageDays.VenuePhoto(tier, save.Seed);
            var pic = CareerMenus.NewImage("Photo", frame.transform, photo != null ? Color.white : GarageDays.Charcoal);
            pic.sprite = photo;
            pic.preserveAspect = photo != null;
            GarageDays.Stretch(pic.rectTransform, 10, 34, 10, 10);
            var tape = GarageDays.Tape(frame.transform, -10f);
            tape.sizeDelta = new Vector2(90, 32);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1f);
            tape.anchoredPosition = new Vector2(0, 2);
        }

        private void FillDamaged(int i)
        {
            _cardTitles[i].text = $"Slot {i + 1}";
            _cardBodies[i].text = "This save can't be read.\nIt may be in use, or broken.\nPress to retry or delete it.";
            var stain = GarageDays.Img("Stain", _cardExtras[i], "stain", new Color(1f, 1f, 1f, 0.85f), Color.clear);
            stain.rectTransform.anchorMin = stain.rectTransform.anchorMax = new Vector2(0.62f, 0.45f);
            stain.rectTransform.sizeDelta = new Vector2(340, 340);
            stain.rectTransform.localRotation = Quaternion.Euler(0, 0, 25f);
            var stamp = GarageDays.Stamp(_cardExtras[i], "DAMAGED", -12f);
            var root = (RectTransform) stamp.transform.parent;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(300, 84);
            root.anchoredPosition = new Vector2(0, 90);
        }

        /// <summary>Runs an input action unless a dialog or delete is in progress.</summary>
        private void Guarded(Action action)
        {
            if (!Busy)
            {
                action();
            }
        }

        private void NewCareer(int slot)
        {
            if (_initError != null)
            {
                return;
            }
            CareerMenus.NewCareer.SetSlot(slot);
            TurnForward(() => Manager.PushMenu(MenuManager.Menu.NewCareer));
        }

        private void Open(int slot)
        {
            var save = _saves[slot - 1];
            if (save == null)
            {
                return;
            }
            CareerMenus.TierMap.SetSave(save);
            TurnForward(() => Manager.PushMenu(MenuManager.Menu.CareerTierMap));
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
                CareerStory.ForgetSlot(slot);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                YargLogger.LogException(e, "Career: failed to delete a save");
                await CareerDialogs.MessageAsync("Couldn't delete", "The save is in use or read-only. Try again.", Lifetime);
            }
        }
    }
}
