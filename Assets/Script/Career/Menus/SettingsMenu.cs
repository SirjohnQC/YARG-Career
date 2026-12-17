using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu.Navigation;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The Settings tab: the career's own gig look. Notes (My profile / Rock Band / Guitar Hero) and the lane
    /// camera, used only for this career's gigs. Picking a note style also picks its lane.
    /// </summary>
    public class SettingsMenu : CareerMenuBase
    {
        private const int NotesRow = 0;

        private const string BetaNote = "YARG's Circular theme is still in beta.";
        private const string CareerOnlyNote = "Only for this career's gigs. Quickplay keeps your profile's look.";

        protected override CareerTab? Tab => CareerTab.Settings;

        private CareerSave _save;
        private GarageControl _notesControl;
        private GarageControl _laneControl;
        private Action<int> _selectNotes;
        private TextMeshProUGUI _laneText;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, CareerTabs.Chapter(CareerTab.Settings));

            // A crooked sheet (decoration) with the fields on an unrotated layer above it.
            var sheet = GarageDays.PaperSheet(transform, -0.8f);
            GarageDays.At(sheet, 70, 180, 1100, 640);
            var form = CareerMenus.NewRect("Form", transform);
            GarageDays.At(form, 70, 180, 1100, 640);

            var banner = GarageDays.TitleBanner(form, "GIG LOOK");
            var bannerRect = (RectTransform) banner.transform.parent;
            GarageDays.At(bannerRect, -24, 36, 520, 112);
            bannerRect.localRotation = Quaternion.Euler(0, 0, 1.2f);

            GarageDays.At(GarageDays.SectionLabel(form, "NOTES").rectTransform, 64, 190, 600, 34);
            _notesControl = GarageControl.ChoiceRow(form, "Notes", GigLook.StyleLabels, out _selectNotes);
            GarageDays.At((RectTransform) _notesControl.transform, 60, 228, 960, 76);

            GarageDays.At(GarageDays.SectionLabel(form, "LANE").rectTransform, 64, 344, 600, 34);
            _laneControl = GarageControl.ArrowSelector(form, "Lane", out _laneText);
            GarageDays.At((RectTransform) _laneControl.transform, 60, 382, 760, 76);
            _laneText.enableAutoSizing = true;
            _laneText.fontSizeMin = 22;
            _laneText.fontSizeMax = 38;

            var details = GarageDays.Hand(form, "", 28, GarageDays.Brown);
            details.textWrappingMode = TextWrappingModes.Normal;
            details.alignment = TextAlignmentOptions.TopLeft;
            GarageDays.At(details.rectTransform, 64, 500, 960, 90);
            UseStatusViews(null, null, null, details);

            _notesControl.OnConfirm = () => Guarded(() => ChangeNotes(1));
            _notesControl.OnLeft = () => Guarded(() => ChangeNotes(-1));
            _notesControl.OnRight = () => Guarded(() => ChangeNotes(1));
            _laneControl.OnConfirm = () => Guarded(() => ChangeLane(1));
            _laneControl.OnLeft = () => Guarded(() => ChangeLane(-1));
            _laneControl.OnRight = () => Guarded(() => ChangeLane(1));

            AddNavigatable(_notesControl, "");
            AddNavigatable(_laneControl, "");
        }

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            var entries = base.BuildScheme();
            entries.Add(new NavigationScheme.Entry(MenuAction.Left, "Menu.Common.Previous",
                () => GarageControl.Step(Group.SelectedBehaviour as GarageControl, false)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Right, "Menu.Common.Next",
                () => GarageControl.Step(Group.SelectedBehaviour as GarageControl, true)));
            return entries;
        }

        protected override void OnShown()
        {
            _save = CareerMenus.TabSave;
            Refresh();
            SelectRow(NotesRow);
        }

        /// <summary>Runs an input action unless a dialog is up or there is no career to change.</summary>
        private void Guarded(Action action)
        {
            if (!Busy && _save != null)
            {
                action();
            }
        }

        private void ChangeNotes(int delta)
        {
            int lane = GigLook.CameraIndex(_save);
            GigLook.SetStyle(_save, (GigNoteStyle) Wrap((int) GigLook.StyleOf(_save) + delta, GigLook.StyleLabels.Count));
            Persist();
            Refresh();
            _notesControl.Stamp();
            if (GigLook.CameraIndex(_save) != lane)
            {
                _laneControl.Stamp();
            }
        }

        private void ChangeLane(int delta)
        {
            GigLook.SetCamera(_save, Wrap(GigLook.CameraIndex(_save) + delta, GigLook.CameraLabels.Count));
            Persist();
            Refresh();
            _laneControl.Stamp();
        }

        private static int Wrap(int index, int count)
        {
            return ((index % count) + count) % count;
        }

        /// <summary>Writes the save; a failure is logged, never thrown into the menu.</summary>
        private void Persist()
        {
            try
            {
                CareerRuntime.Service.Save(_save);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: saving the gig look failed");
            }
        }

        /// <summary>Shows the save's current look and the matching details line.</summary>
        private void Refresh()
        {
            var style = _save == null ? GigNoteStyle.MyProfile : GigLook.StyleOf(_save);
            int lane = _save == null ? 0 : GigLook.CameraIndex(_save);
            _selectNotes((int) style);
            _laneText.text = GigLook.CameraLabels[lane];

            string details = style == GigNoteStyle.GuitarHero ? BetaNote : CareerOnlyNote;
            SetDetails(_notesControl, details);
            SetDetails(_laneControl, details);
        }
    }
}
