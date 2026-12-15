using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YARG.Career.Model;
using YARG.Career.Story;
using YARG.Core.Logging;
using YARG.Menu.Data;
using YARG.Menu.Dialogs;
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
        /// Tells a beat and returns the index of the button the player picked. The save must not be
        /// changed by anyone while this runs (the writer may read it off the main thread).
        /// Throws <see cref="OperationCanceledException"/> if <paramref name="ct"/> is cancelled.
        /// </summary>
        public static async UniTask<int> TellAsync(CareerSave save, StoryBeatKind kind, int tierIndex,
            AttemptRecord attempt, string title, CancellationToken ct, params string[] buttons)
        {
            await CareerDialogs.WaitForNoDialog(ct);

            var dialog = DialogManager.Instance.ShowMessage(title, WaitingText);
            dialog.ClearButtons();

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
                return 0;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                text = "The band has nothing to say right now.";
            }
            dialog.Message.text = text;
            if (text.Length > 700)
            {
                dialog.Message.fontSize = Mathf.Min(dialog.Message.fontSize, 24);
            }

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

        /// <summary>Replaces the dialog's buttons with the given labels. The first is selectable with Down/Up.</summary>
        internal static int AddChoices(Dialog dialog, string[] labels)
        {
            _choiceDialog = dialog;
            _choice = -1;
            dialog.ClearButtons();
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
            await dialog.WaitUntilClosed();
            ct.ThrowIfCancellationRequested();
        }

        /// <summary>A message with buttons; returns the picked index, or -1.</summary>
        public static async UniTask<int> ChoiceAsync(string title, string message, CancellationToken ct, params string[] options)
        {
            await WaitForNoDialog(ct);
            var dialog = DialogManager.Instance.ShowMessage(title, message);
            AddChoices(dialog, options);
            return await WaitForChoice(dialog, ct);
        }

        /// <summary>A list to pick from (with YARG's Close button); returns the picked index, or -1.</summary>
        public static async UniTask<int> ListAsync(string title, CancellationToken ct, params string[] options)
        {
            await WaitForNoDialog(ct);
            int choice = -1;
            var dialog = DialogManager.Instance.ShowList(title);
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                dialog.AddListButton(options[i], () => choice = index);
            }
            await dialog.WaitUntilClosed();
            ct.ThrowIfCancellationRequested();
            return choice;
        }

        /// <summary>YARG's text-entry dialog; returns the entered text, or null if cancelled.</summary>
        public static async UniTask<string> TextAsync(string title, CancellationToken ct)
        {
            await WaitForNoDialog(ct);
            string entered = null;
            var dialog = DialogManager.Instance.ShowRenameDialog(title, value => entered = value);
            await dialog.WaitUntilClosed();
            ct.ThrowIfCancellationRequested();
            return entered;
        }
    }
}
