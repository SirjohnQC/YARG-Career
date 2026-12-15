using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using YARG.Career.Model;
using YARG.Career.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;
using YARG.Menu.Navigation;
using YARG.Player;

namespace YARG.Career.Menus
{
    /// <summary>
    /// One tier: its songs with best stars and the encore (locked until all songs are passed).
    /// On open it refreshes missing songs, tells the TierIntro on the first visit, and after a gig
    /// narrates the result and acts on the progress event.
    /// </summary>
    public class TierMenu : CareerMenuBase
    {
        private CareerSave _save;
        private int _tier;

        // Set only when opened on the way back from a gig; consumed by the next open.
        private ReturnPlan _plan;
        private AttemptRecord _reaction;
        // Fame and the played song's best stars before the gig just recorded, for the fame stamp.
        private int _fameBefore;
        private float _bestBefore;

        public void SetContext(CareerSave save, int tierIndex, ReturnPlan plan, AttemptRecord reaction,
            int fameBefore = 0, float bestBefore = 0)
        {
            _fameBefore = fameBefore;
            _bestBefore = bestBefore;
            _save = save;
            _tier = save == null ? 0 : CareerFlow.ClampTier(save, tierIndex);
            _plan = plan;
            _reaction = reaction;
        }

        private CareerTier Tier => _save.Tiers[_tier];

        // Song preview: each playable row's song (the locked encore has none, so it stays silent).
        private readonly SetlistPreview _preview = new();
        private readonly Dictionary<NavigatableBehaviour, TierSong> _rowSongs = new();
        private bool _launching;

        private const float RowHeight = 62f;
        // Room for the selection outline (it reaches 14 px past a row, more while it scales up), so the
        // viewport's mask never cuts it.
        private const float OutlinePad = 20f;
        // Sideways the outline reaches 16 px plus half the 4% focus growth of a ~960 px row.
        private const float SideInset = 40f;
        private const float RowGap = 6f;
        private const float SeparatorHeight = 26f;

        private TextMeshProUGUI _banner;
        private RectTransform _viewport;
        private RectTransform _content;
        private RectTransform _photoSlot;
        private int _photoTier = -1;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, "<color=#A13B30>03</color> / THE SETLIST");

            var sheet = GarageDays.PaperSheet(transform, 1f);
            GarageDays.At(sheet, 60, 170, 1150, 760);

            _banner = GarageDays.TitleBanner(sheet, "");
            GarageDays.At((RectTransform) _banner.transform.parent, -24, 36, 700, 112);

            // The setlist: a clipped viewport that scrolls (wheel, or following the selection).
            _viewport = CareerMenus.NewRect("Viewport", sheet);
            GarageDays.At(_viewport, 70, 165, 1010, 500);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _content = CareerMenus.NewRect("Content", _viewport);
            _content.anchorMin = new Vector2(0, 1);
            _content.anchorMax = new Vector2(1, 1);
            _content.pivot = new Vector2(0.5f, 1);
            _content.offsetMin = _content.offsetMax = Vector2.zero;
            var scroll = _viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = _viewport;
            scroll.content = _content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            // The viewport needs a raycast target to take the wheel; an invisible one.
            CareerMenus.NewImage("WheelCatcher", _viewport, Color.clear).transform.SetAsFirstSibling();
            GarageDays.Stretch((RectTransform) _viewport.GetChild(0));

            var status = GarageDays.Hand(sheet, "", 28, GarageDays.Red);
            status.alignment = TextAlignmentOptions.MidlineRight;
            GarageDays.At(status.rectTransform, 560, 680, 520, 40);
            var progress = GarageDays.InkProgress(sheet, out var fill);
            GarageDays.At(progress, 70, 698, 470, 10);

            _photoSlot = CareerMenus.NewRect("Photo", transform);
            GarageDays.At(_photoSlot, 1300, 190, 560, 600);
            _photoSlot.localRotation = Quaternion.Euler(0, 0, -2f);

            var note = GarageDays.StickyNote(transform, 2.5f, out var noteText);
            GarageDays.At(note, 1320, 800, 440, 170);
            UseStatusViews(status, progress, fill, noteText);

            Group.SelectionChanged += (selected, _) =>
            {
                ScrollTo(selected);
                PreviewSelected();
            };
        }

        // The setlist plays song previews, so YARG's menu music is off here (as in the music library).
        protected override bool AllowsMusicPlayer => false;

        protected override void OnDisable()
        {
            _preview.Stop(fade: false);
            base.OnDisable();
        }

        /// <summary>Plays the highlighted song's preview; quiet while a dialog or the flow is busy.</summary>
        private void PreviewSelected()
        {
            var selected = Group.SelectedBehaviour;
            if (Busy || _launching || !isActiveAndEnabled || selected == null || !_rowSongs.TryGetValue(selected, out var song))
            {
                _preview.Stop(fade: true);
                return;
            }
            _preview.Play(song);
        }

        protected override void OnShown()
        {
            _launching = false;
            ClearSetlist();
            if (_save == null || _save.Tiers.Count == 0)
            {
                SetStatus("No career loaded.");
                return;
            }

            Render(0);
            OpenFlow().Forget();
        }

        private void Render(int select)
        {
            ClearSetlist();
            var tier = Tier;
            SetStatus($"Tier {_tier + 1}: {tier.Name}");
            if (_banner != null)
            {
                _banner.text = tier.Name;
            }
            ShowPhoto();

            float y = OutlinePad;
            for (int i = 0; i < tier.Songs.Count; i++)
            {
                var s = tier.Songs[i];
                AddSong($"{i + 1}. {SongLabel(s)}", s, () => Play(s, false), SongDetails(s), ref y);
            }

            var encore = tier.Encore;
            if (encore != null)
            {
                var dash = GarageDays.Img("EncoreLine", _content, "dash_stroke",
                    new Color(GarageDays.DarkText.r, GarageDays.DarkText.g, GarageDays.DarkText.b, 0.55f),
                    new Color(GarageDays.DarkText.r, GarageDays.DarkText.g, GarageDays.DarkText.b, 0.35f), Image.Type.Tiled);
                CareerMenus.Place(dash.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(12, -y - SeparatorHeight / 2f - 3f), new Vector2(-12, -y - SeparatorHeight / 2f + 3f));
                y += SeparatorHeight;

                if (CareerProgress.IsEncoreUnlocked(tier))
                {
                    AddSong("Encore: " + SongLabel(encore), encore, () => Play(encore, true), SongDetails(encore), ref y);
                }
                else
                {
                    var row = AddSong("Encore: ???", null, () => { if (!Busy) EncoreLocked().Forget(); },
                        $"Encore\nPass all {tier.Songs.Count} songs to unlock it.", ref y);
                    row.Label.alpha = 0.45f;
                    var stamp = GarageDays.Stamp(row.Stars, "LOCKED", -6f);
                    GarageDays.Stretch((RectTransform) stamp.transform.parent, 30, -4, 20, -4);
                }
            }
            _content.sizeDelta = new Vector2(0, y + OutlinePad);
            _content.anchoredPosition = Vector2.zero;

            SelectRow(select);
            ScrollTo(Group.SelectedBehaviour);
        }

        private (TextMeshProUGUI Label, RectTransform Stars) AddSong(string label, TierSong song, Action confirm,
            string details, ref float y)
        {
            var row = GarageControl.SetlistRow(_content, label, out var text, out var starsSlot);
            text.text = label;
            var rect = (RectTransform) row.transform;
            CareerMenus.Place(rect, new Vector2(0, 1), new Vector2(1, 1), new Vector2(SideInset, -y - RowHeight), new Vector2(-SideInset, -y));
            if (song != null && song.Passed)
            {
                var stars = GarageDays.Stars(starsSlot, song.BestStars, 5, 30);
                stars.anchorMin = stars.anchorMax = new Vector2(1, 0.5f);
                stars.pivot = new Vector2(1, 0.5f);
                stars.anchoredPosition = Vector2.zero;
            }
            else if (CareerProgress.HasFailed(_save, _tier, song))
            {
                var stamp = GarageDays.Stamp(starsSlot, "FAILED", -6f);
                GarageDays.Stretch((RectTransform) stamp.transform.parent, 30, -4, 20, -4);
            }
            row.OnConfirm = confirm;
            if (song != null)
            {
                row.ConfirmSound = CareerSound.SelectGig; // a playable song: Play
            }
            if (song != null)
            {
                _rowSongs[row] = song;
            }
            AddNavigatable(row, details);
            y += RowHeight + RowGap;
            return (text, starsSlot);
        }

        /// <summary>Keeps the selected row inside the viewport.</summary>
        private void ScrollTo(NavigatableBehaviour selected)
        {
            if (_viewport == null || _content == null || selected == null || selected.transform.parent != _content)
            {
                return;
            }
            var rect = (RectTransform) selected.transform;
            float top = -rect.offsetMax.y;
            float bottom = -rect.offsetMin.y;
            float view = _viewport.rect.height;
            float offset = _content.anchoredPosition.y;
            if (top - OutlinePad < offset)
            {
                offset = top - OutlinePad;
            }
            else if (bottom + OutlinePad > offset + view)
            {
                offset = bottom + OutlinePad - view;
            }
            offset = Mathf.Clamp(offset, 0f, Mathf.Max(0f, _content.sizeDelta.y - view));
            _content.anchoredPosition = new Vector2(0, offset);
        }

        private void ShowPhoto()
        {
            if (_photoSlot == null || (_photoTier == _tier && _photoSlot.childCount > 0))
            {
                return;
            }
            _photoTier = _tier;
            foreach (Transform child in _photoSlot)
            {
                Destroy(child.gameObject);
            }
            var polaroid = GarageDays.Polaroid(_photoSlot, GarageDays.VenuePhoto(_tier, _save.Seed), Tier.Name);
            GarageDays.Stretch(polaroid);
            var tape = GarageDays.Tape(polaroid, 5f);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1f);
            tape.anchoredPosition = new Vector2(0, 4);
        }

        private void ClearSetlist()
        {
            _rowSongs.Clear();
            ClearRows();
            if (_content == null)
            {
                return;
            }
            foreach (Transform child in _content)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            _content.DetachChildren();
        }

        private static string SongLabel(TierSong song)
        {
            return $"{song.Title} — {song.Artist}";
        }

        private string SongDetails(TierSong song)
        {
            string year = string.IsNullOrEmpty(song.Year) ? "" : $" ({song.Year})";
            string best = song.Passed
                ? $"Best: {song.BestStars} stars, {song.BestAccuracy * 100f:0}% notes hit"
                : CareerProgress.HasFailed(_save, _tier, song) ? "Failed: not passed yet" : "Not passed yet";
            return $"{song.Artist}{year}\n{best}";
        }

        private async UniTaskVoid OpenFlow()
        {
            var ct = Lifetime;
            var plan = _plan;
            var reaction = _reaction;
            _plan = null;
            _reaction = null;

            Busy = true;
            _preview.Stop(fade: true);
            try
            {
                await RefreshSongs();

                if (plan == null)
                {
                    if (CareerFlow.NeedsTierIntro(_save, _tier))
                    {
                        await StoryPanel.TellAsync(_save, StoryBeatKind.TierIntro, _tier, null, Tier.Name, ct);
                    }
                    return;
                }

                if (plan.ShowReaction)
                {
                    await StoryPanel.TellAsync(_save, StoryBeatKind.SongReaction, plan.TierIndex, reaction,
                        reaction.Title ?? "The gig", ct);
                }

                switch (plan.Step)
                {
                    case ReturnStep.EncoreIntro:
                    {
                        int choice = await StoryPanel.TellAsync(_save, StoryBeatKind.EncoreIntro, plan.TierIndex, null,
                            "Encore", ct, "Play encore", "Later");
                        if (choice == 0 && Tier.Encore != null)
                        {
                            Busy = false;
                            Play(Tier.Encore, true);
                        }
                        break;
                    }
                    case ReturnStep.TierOutroThenMap:
                        // Awaited, so the outro's summary is applied and saved before any next TierIntro is requested.
                        await StoryPanel.TellAsync(_save, StoryBeatKind.TierOutro, plan.TierIndex, null, Tier.Name, ct);
                        CareerMenus.TierMap.FocusCurrentTier();
                        TurnBack(Manager.PopMenu);
                        break;
                    case ReturnStep.FinalOutroThenSlots:
                        await StoryPanel.TellAsync(_save, StoryBeatKind.TierOutro, plan.TierIndex, null,
                            "Career complete", ct);
                        TurnBack(() =>
                        {
                            Manager.PopMenu(); // to the map
                            Manager.PopMenu(); // to the slots
                        });
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                // Menu closed.
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: tier menu flow failed");
            }
            finally
            {
                if (!ct.IsCancellationRequested)
                {
                    Busy = false;
                    PreviewSelected();
                }
            }
        }

        /// <summary>Replaces songs that left the library (with a progress bar), then redraws.</summary>
        private async UniTask RefreshSongs()
        {
            var ct = Lifetime;
            int replaced = 0;
            string error = null;

            BackCancelsBusy = true;
            SetProgress(0f);
            SetStatus("Checking your library…");
            try
            {
                replaced = await CareerRuntime.Service.RefreshTierAsync(_save, ProgressSink(), ct);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                YargLogger.LogException(e, "Career: failed to save refreshed setlist");
                error = "The updated setlist couldn't be saved.";
            }
            finally
            {
                await UniTask.SwitchToMainThread();
                BackCancelsBusy = false;
                SetProgress(null);
            }
            ct.ThrowIfCancellationRequested();

            Render(SelectedRow);
            if (replaced > 0)
            {
                await CareerDialogs.MessageAsync("Setlist updated",
                    replaced == 1 ? "A song left your library and was replaced." : $"{replaced} songs left your library and were replaced.", ct);
            }
            if (error != null)
            {
                await CareerDialogs.MessageAsync("Couldn't save", error, ct);
            }
        }

        private void Play(TierSong song, bool encore)
        {
            if (Busy)
            {
                return;
            }
            _preview.Stop(fade: false);
            if (CareerGigLauncher.Play(_save, _tier, song, encore))
            {
                _launching = true;
                return;
            }

            var profile = PlayerContainer.Profiles.FirstOrDefault(p => p.Id == _save.ProfileId);
            string who = profile != null ? $"{profile.Name}'s profile" : "the career's profile";
            ShowMessage("Can't start the song",
                $"Connect {who} in Profiles, and check the song is still in your library.").Forget();
        }

        private async UniTaskVoid EncoreLocked()
        {
            await ShowMessage("Encore locked", $"Pass all {Tier.Songs.Count} songs to unlock the encore.");
        }

        private async UniTask ShowMessage(string title, string text)
        {
            Busy = true;
            _preview.Stop(fade: true);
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
                PreviewSelected();
            }
        }
    }
}
