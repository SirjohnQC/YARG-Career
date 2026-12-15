using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using YARG.Career.Model;
using YARG.Career.Story;
using YARG.Core.Logging;
using YARG.Menu.Data;
using YARG.Menu.Dialogs;
using YARG.Menu.Navigation;
using YARG.Menu.Persistent;

namespace YARG.Career.Menus
{
    /// <summary>
    /// Shows a story beat in a YARG message dialog: "The band is talking…" while the story writer works,
    /// then the text and the given buttons. The wait is bounded by FallbackStoryWriter's timeout (max 25 s),
    /// after which template text is used, so no extra timer is needed here.
    /// </summary>
    public static class StoryPanel
    {
        public const string WaitingText = "The band is talking…";

        /// <summary>
        /// Tells a beat and returns the index of the button the player picked, or -1 if the dialog was
        /// dismissed any other way (callers treat -1 as Later/Back, never as the first choice). The save must not be
        /// changed by anyone while this runs (the writer may read it off the main thread).
        /// Throws <see cref="OperationCanceledException"/> if <paramref name="ct"/> is cancelled.
        /// </summary>
        public static async UniTask<int> TellAsync(CareerSave save, StoryBeatKind kind, int tierIndex,
            AttemptRecord attempt, string title, CancellationToken ct, params string[] buttons)
        {
            await CareerDialogs.WaitForNoDialog(ct);

            var dialog = DialogManager.Instance.ShowMessage(title, WaitingText);
            dialog.ClearButtons();
            // A zine page with the manager's face for the moment (the venue's photo if the face is missing);
            // "The band is talking..." in marker while the writer works.
            var photo = GarageDays.ManagerPhoto(ManagerMoods.For(kind, attempt));
            string caption = StoryPromptBuilder.Capitalize(StoryPromptBuilder.ManagerName(save));
            if (photo == null)
            {
                photo = GarageDays.VenuePhoto(tierIndex, save?.Seed ?? 0);
                caption = save != null && tierIndex >= 0 && tierIndex < save.Tiers.Count ? save.Tiers[tierIndex].Name : "";
            }
            DialogSkin.Apply(dialog, photo, caption, story: true);
            DialogSkin.StartWaiting(dialog);

            string text;
            try
            {
                var request = new StoryRequest
                {
                    Kind = kind,
                    Save = save,
                    TierIndex = tierIndex,
                    LastAttempt = attempt,
                };
                var result = await CareerRuntime.Service.TellAsync(save, request, ct);
                text = result?.Text;
            }
            catch (OperationCanceledException)
            {
                await UniTask.SwitchToMainThread();
                CloseIfOpen(dialog);
                throw;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                YargLogger.LogException(e, "Career: failed to save the story");
                text = "(The story couldn't be saved.)";
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: story beat failed");
                text = null;
            }

            await UniTask.SwitchToMainThread();
            if (ct.IsCancellationRequested)
            {
                CloseIfOpen(dialog);
                throw new OperationCanceledException(ct);
            }
            if (dialog == null)
            {
                // Destroyed from outside: a dismissal, never a choice.
                return -1;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                text = "The band has nothing to say right now.";
            }
            DialogSkin.StopWaiting(dialog);
            dialog.Message.text = text;

            CareerDialogs.AddChoices(dialog, buttons.Length == 0 ? new[] { "Continue" } : buttons);
            return await CareerDialogs.WaitForChoice(dialog, ct);
        }

        private static void CloseIfOpen(Dialog dialog)
        {
            if (dialog != null && dialog.gameObject.activeSelf)
            {
                DialogManager.Instance.ClearDialog();
            }
        }
    }

    /// <summary>Awaitable wrappers around YARG's dialogs (all controller-navigable).</summary>
    public static class CareerDialogs
    {
        // The choice picked in the dialog currently showing, keyed by the dialog.
        private static Dialog _choiceDialog;
        private static int _choice = -1;

        public static async UniTask WaitForNoDialog(CancellationToken ct)
        {
            while (DialogManager.Instance.IsDialogShowing)
            {
                await DialogManager.Instance.WaitUntilCurrentClosed();
                await UniTask.Yield();
                ct.ThrowIfCancellationRequested();
            }
        }

        /// <summary>
        /// Replaces the dialog's buttons with the given labels and selects the first, so Confirm works at once
        /// (ClearButtons drops the selection YARG gave the dialog's original button).
        /// </summary>
        internal static int AddChoices(Dialog dialog, string[] labels)
        {
            _choiceDialog = dialog;
            _choice = -1;
            dialog.ClearButtons();
            NavigatableBehaviour first = null;
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var color = i == 0 ? MenuData.Colors.ConfirmButton : MenuData.Colors.BrightButton;
                var button = dialog.AddDialogButton("Menu.Common.Continue", color, () =>
                {
                    if (_choiceDialog == dialog)
                    {
                        _choice = index;
                    }
                    DialogManager.Instance.ClearDialog();
                });
                button.Text.text = labels[i];
                if (i == 0)
                {
                    first = button.GetComponentInChildren<NavigatableBehaviour>();
                }
            }
            DialogSkin.StyleButtons(dialog);
            if (first != null && first.NavigationGroup != null)
            {
                first.NavigationGroup.SelectFirst();
            }
            return labels.Length;
        }

        /// <summary>Waits for the dialog to close; returns the picked index, or -1 if closed otherwise.</summary>
        internal static async UniTask<int> WaitForChoice(Dialog dialog, CancellationToken ct)
        {
            await dialog.WaitUntilClosed();
            int choice = _choiceDialog == dialog ? _choice : -1;
            if (_choiceDialog == dialog)
            {
                _choiceDialog = null;
            }
            ct.ThrowIfCancellationRequested();
            return choice;
        }

        public static async UniTask MessageAsync(string title, string message, CancellationToken ct)
        {
            await WaitForNoDialog(ct);
            var dialog = DialogManager.Instance.ShowMessage(title, message);
            DialogSkin.Apply(dialog, null, null, story: false);
            await dialog.WaitUntilClosed();
            ct.ThrowIfCancellationRequested();
        }

        /// <summary>A message with buttons; returns the picked index, or -1.</summary>
        public static async UniTask<int> ChoiceAsync(string title, string message, CancellationToken ct, params string[] options)
        {
            await WaitForNoDialog(ct);
            var dialog = DialogManager.Instance.ShowMessage(title, message);
            DialogSkin.Apply(dialog, null, null, story: false);
            AddChoices(dialog, options);
            return await WaitForChoice(dialog, ct);
        }

        /// <summary>YARG's text-entry dialog; returns the entered text, or null if cancelled.</summary>
        public static async UniTask<string> TextAsync(string title, CancellationToken ct)
        {
            await WaitForNoDialog(ct);
            string entered = null;
            var dialog = DialogManager.Instance.ShowRenameDialog(title, value => entered = value);
            await LeaveTextFieldUnfocused(dialog);
            await dialog.WaitUntilClosed();
            ct.ThrowIfCancellationRequested();
            return entered;
        }

        /// <summary>
        /// ShowRenameDialog focuses its text field (on the next LateUpdate), and while it is focused
        /// TextFieldNavigationDisabler pushes an empty navigation scheme, so a controller-only player
        /// could not reach Cancel or Confirm. Once the field has taken focus, deselect it: the dialog's
        /// buttons stay navigable, and a keyboard player can still click into the field to type.
        /// </summary>
        private static async UniTask LeaveTextFieldUnfocused(Dialog dialog)
        {
            var field = dialog.GetComponentInChildren<TMP_InputField>(true);
            if (field == null)
            {
                return;
            }

            for (int frame = 0; frame < 5 && dialog != null && dialog.gameObject.activeSelf; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.PostLateUpdate);
                if (dialog == null || field == null)
                {
                    return;
                }
                if (field.isFocused)
                {
                    field.DeactivateInputField();
                    if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == field.gameObject)
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }
                    return;
                }
            }
        }
    }
}
