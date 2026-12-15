using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;
using YARG.Menu;
using YARG.Menu.Dialogs;

namespace YARG.Career.Menus
{
    /// <summary>
    /// Re-skins one YARG dialog instance as a Garage Days zine page. YARG's DialogManager builds a
    /// fresh dialog for every message and destroys it on close, so this never touches YARG's prefab or
    /// any non-career dialog. Every step is best-effort: if YARG's dialog layout changes, the dialog keeps
    /// YARG's own look and a single warning is logged.
    /// </summary>
    public static class DialogSkin
    {
        private const string Waiting = "The band is talking";
        private static readonly string[] WaitingFrames = { Waiting, Waiting + ".", Waiting + "..", Waiting + "..." };
        private static bool _warned;

        /// <summary>
        /// Paper page, theme fonts and buttons. With <paramref name="story"/> or a photo, a taped Polaroid
        /// (the photo, or an undeveloped frame captioned <paramref name="caption"/>) sits top-right and the
        /// text column narrows to make room.
        /// </summary>
        public static void Apply(Dialog dialog, Sprite photo, string caption, bool story)
        {
            if (dialog == null)
            {
                return;
            }
            try
            {
                var root = dialog.transform;
                var tint = root.Find("Tint")?.GetComponent<Image>();
                if (tint != null)
                {
                    tint.color = new Color(GarageDays.Charcoal.r, GarageDays.Charcoal.g, GarageDays.Charcoal.b, 0.88f);
                }

                var baseRect = root.Find("Base") as RectTransform;
                if (baseRect != null)
                {
                    var baseImage = baseRect.GetComponent<Image>();
                    if (baseImage != null)
                    {
                        baseImage.color = Color.clear;
                    }
                    var sheet = GarageDays.PaperSheet(baseRect, -0.6f);
                    GarageDays.Stretch(sheet);
                    sheet.SetAsFirstSibling();
                }

                var title = dialog.Title;
                if (title != null)
                {
                    if (GarageDays.TitleFont != null)
                    {
                        title.font = GarageDays.TitleFont;
                    }
                    title.fontSize = 60;
                    title.color = GarageDays.Red;
                    title.fontStyle = FontStyles.Italic | FontStyles.UpperCase;
                    title.alignment = TextAlignmentOptions.Left;
                }

                TextMeshProUGUI message = null;
                if (dialog is MessageDialog messageDialog && messageDialog.Message != null)
                {
                    message = messageDialog.Message;
                    StyleMessage(message);
                }

                if ((story || photo != null) && baseRect != null)
                {
                    var polaroid = GarageDays.Polaroid(baseRect, photo, caption ?? string.Empty);
                    polaroid.anchorMin = polaroid.anchorMax = new Vector2(1, 1);
                    polaroid.sizeDelta = new Vector2(360, 430);
                    polaroid.anchoredPosition = new Vector2(-210, -235);
                    polaroid.localRotation = Quaternion.Euler(0, 0, 4f);
                    var tape = GarageDays.Tape(polaroid, -8f);
                    tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1f);
                    tape.anchoredPosition = new Vector2(0, 6);

                    if (message != null)
                    {
                        var m = message.rectTransform;
                        m.offsetMax = new Vector2(m.offsetMax.x - 420, m.offsetMax.y);
                    }
                    if (title != null)
                    {
                        var t = title.rectTransform;
                        t.offsetMax = new Vector2(t.offsetMax.x - 420, t.offsetMax.y);
                    }
                }

                StyleButtons(dialog);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        /// <summary>
        /// Buttons as stamped labels: the first (the default choice) red, the rest brown. Call again
        /// after adding buttons.
        /// </summary>
        public static void StyleButtons(Dialog dialog)
        {
            if (dialog == null)
            {
                return;
            }
            try
            {
                var buttons = dialog.GetComponentsInChildren<ColoredButton>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    var button = buttons[i];
                    button.SetBackgroundAndTextColor(i == 0 ? GarageDays.Red : GarageDays.Brown,
                        GarageDays.Paper, GarageDays.DarkText);
                    if (button.Text != null)
                    {
                        if (GarageDays.TitleFont != null)
                        {
                            button.Text.font = GarageDays.TitleFont;
                        }
                        button.Text.fontStyle = FontStyles.Italic | FontStyles.UpperCase;
                    }
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        /// <summary>"The band is talking…" in marker, with dots that come and go, until <see cref="StopWaiting"/>.</summary>
        public static void StartWaiting(MessageDialog dialog)
        {
            var msg = dialog != null ? dialog.Message : null;
            if (msg == null)
            {
                return;
            }
            DOTween.Kill(msg);
            if (GarageDays.HandFont != null)
            {
                msg.font = GarageDays.HandFont;
            }
            msg.enableAutoSizing = false;
            msg.fontSize = 44;
            msg.alignment = TextAlignmentOptions.Center;
            msg.text = WaitingFrames[0];

            int shown = 0;
            float phase = 0f;
            DOTween.To(() => phase, v =>
                {
                    phase = v;
                    int frame = Mathf.Clamp((int) v, 0, WaitingFrames.Length - 1);
                    if (frame != shown && msg != null)
                    {
                        shown = frame;
                        msg.text = WaitingFrames[frame];
                    }
                }, WaitingFrames.Length - 0.001f, 1.6f)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart)
                .SetTarget(msg)
                .SetLink(msg.gameObject)
                .SetUpdate(true);
        }

        /// <summary>Stops the waiting dots and puts the typewriter style back, ready for the story text.</summary>
        public static void StopWaiting(MessageDialog dialog)
        {
            var msg = dialog != null ? dialog.Message : null;
            if (msg == null)
            {
                return;
            }
            DOTween.Kill(msg);
            StyleMessage(msg);
        }

        private static void StyleMessage(TextMeshProUGUI message)
        {
            if (GarageDays.TypeFont != null)
            {
                message.font = GarageDays.TypeFont;
            }
            message.color = GarageDays.DarkText;
            message.alignment = TextAlignmentOptions.TopLeft;
            message.enableAutoSizing = true;
            message.fontSizeMin = 18;
            message.fontSizeMax = 30;
            message.lineSpacing = 6;
            message.textWrappingMode = TextWrappingModes.Normal;
            message.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static void Warn(Exception e)
        {
            if (_warned)
            {
                return;
            }
            _warned = true;
            YargLogger.LogWarning($"Career: could not re-skin a dialog; it keeps YARG's look. {e.Message}");
        }
    }
}
