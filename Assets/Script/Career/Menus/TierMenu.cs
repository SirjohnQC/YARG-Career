using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using YARG.Career.Model;
using YARG.Career.Packs;
using YARG.Career.Progression;
using YARG.Career.Setlist;
using YARG.Career.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;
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

        /// <summary>The venue this page shows (the notifier shows its intro only here).</summary>
        public int TierIndex => _tier;

        // Set only when opened on the way back from a gig; consumed by the next open.
        private ReturnPlan _plan;
        // A song to select when the setlist opens (the fame page's "where to get more"); consumed by the next open.
        private string _selectHash;

        public void SetContext(CareerSave save, int tierIndex, ReturnPlan plan, AttemptRecord reaction,
            string selectSongHash = null)
        {
            _selectHash = selectSongHash;
            _save = save;
            _tier = save == null ? 0 : CareerFlow.ClampTier(save, tierIndex);
            _plan = plan;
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
        // The label's right inset in a setlist row (GarageControl.SetlistRow), the fame column, and the rerolled mark.
        private const float LabelInset = 230f;
        private const float FameWidth = 150f;
        private const float RerolledWidth = 96f;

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

        protected override List<NavigationScheme.Entry> BuildScheme()
        {
            var entries = base.BuildScheme();
            // A pack's setlist is the pack's: no rerolls.
            if (_save == null || !_save.IsPack)
            {
                entries.Add(new NavigationScheme.Entry(MenuAction.Yellow, "Menu.Common.Reroll", RerollSelected));
            }
            return entries;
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

            int select = RowOfSong(_selectHash);
            _selectHash = null;
            Render(select);
            OpenFlow().Forget();
        }

        /// <summary>The setlist row of the song with this hash (the encore is the row after the songs), or 0.</summary>
        private int RowOfSong(string hash)
        {
            if (string.IsNullOrEmpty(hash))
            {
                return 0;
            }
            var tier = Tier;
            int i = tier.Songs.FindIndex(x => x.SongHash == hash);
            if (i >= 0)
            {
                return i;
            }
            return tier.Encore != null && tier.Encore.SongHash == hash ? tier.Songs.Count : 0;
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

            _roomToGrow.Clear();
            if (Fame.Applies(_save))
            {
                // The one or two weakest passed songs under four stars: where replays pay most.
                foreach (var song in tier.Songs.Concat(new[] { tier.Encore })
                    .Where(x => x != null && x.IsInstalled && Fame.RoomToGrow(x))
                    .OrderBy(x => Fame.SongFame(Fame.BestStars(x)))
                    .Take(2))
                {
                    _roomToGrow.Add(song);
                }
            }

            float y = OutlinePad;
            for (int i = 0; i < tier.Songs.Count; i++)
            {
                var s = tier.Songs[i];
                if (!s.IsInstalled)
                {
                    AddMissing($"{i + 1}. {MissingLabel(s)}", s, ref y);
                    continue;
                }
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

                if (CareerProgress.IsEncoreUnlocked(tier) && !encore.IsInstalled)
                {
                    AddMissing("Encore: " + MissingLabel(encore), encore, ref y);
                }
                else if (CareerProgress.IsEncoreUnlocked(tier))
                {
                    AddSong("Encore: " + SongLabel(encore), encore, () => Play(encore, true), SongDetails(encore), ref y);
                }
                else
                {
                    var row = AddSong("Encore: ???", null, () => { if (!Busy) EncoreLocked().Forget(); },
                        $"Encore\n{EncoreUnlockText()} to unlock it.", ref y);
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

        private readonly HashSet<TierSong> _roomToGrow = new();

        /// <summary>
        /// A pack spot the player's library lacks: dimmed like the locked encore, no stars or fame; pressing it
        /// offers a chart search.
        /// </summary>
        private void AddMissing(string label, TierSong song, ref float y)
        {
            var row = AddSong(label, null, () => { if (!Busy) SearchMissing(song).Forget(); },
                "Not installed. Press to search chart sites. Locked spots don't block the tour.", ref y);
            row.Label.alpha = 0.45f;
        }

        private static string MissingLabel(TierSong song)
        {
            return $"{song.Title} — {song.Artist}  · not installed";
        }

        /// <summary>"Pass all N songs", counting only installed songs in a pack (missing spots don't block).</summary>
        private string EncoreUnlockText()
        {
            if (_save.IsPack)
            {
                int installed = Tier.Songs.Count(x => x.IsInstalled);
                return $"Pass all {installed} installed songs";
            }
            return $"Pass all {Tier.Songs.Count} songs";
        }

        private async UniTaskVoid SearchMissing(TierSong song)
        {
            Busy = true;
            _preview.Stop(fade: true);
            try
            {
                var spelling = song.Spellings != null && song.Spellings.Count > 0
                    ? song.Spellings[0]
                    : new PackSpelling { Artist = song.Artist ?? "", Title = song.Title ?? "" };
                await CareerPacks.ShowSearch(spelling, Lifetime);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: chart search failed");
            }
            finally
            {
                Busy = false;
                PreviewSelected();
            }
        }

        private (TextMeshProUGUI Label, RectTransform Stars) AddSong(string label, TierSong song, Action confirm,
            string details, ref float y)
        {
            var row = GarageControl.SetlistRow(_content, label, out var text, out var starsSlot);
            text.text = label;
            var rect = (RectTransform) row.transform;
            CareerMenus.Place(rect, new Vector2(0, 1), new Vector2(1, 1), new Vector2(SideInset, -y - RowHeight), new Vector2(-SideInset, -y));

            // Fame column at the far right (Medium and up, passed songs); stars and the label make room for it.
            float right = 0f;
            if (song != null && song.Passed && Fame.Applies(_save))
            {
                AddFameColumn(row.transform, song);
                right += FameWidth;
            }
            starsSlot.anchoredPosition = new Vector2(starsSlot.anchoredPosition.x - right, starsSlot.anchoredPosition.y);
            if (song != null && song.Rerolled)
            {
                var mark = GarageDays.Hand(row.transform, "rerolled", 20, GarageDays.Brown);
                mark.alignment = TextAlignmentOptions.MidlineRight;
                var markRect = mark.rectTransform;
                markRect.anchorMin = markRect.anchorMax = new Vector2(1, 0.5f);
                markRect.pivot = new Vector2(1, 0.5f);
                markRect.sizeDelta = new Vector2(RerolledWidth, 30);
                markRect.anchoredPosition = new Vector2(starsSlot.anchoredPosition.x - starsSlot.sizeDelta.x - 4f, 0);
                markRect.localRotation = Quaternion.Euler(0, 0, 4f);
                right += RerolledWidth;
            }
            text.rectTransform.offsetMax = new Vector2(-(LabelInset + right), text.rectTransform.offsetMax.y);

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

        /// <summary>A big red "60 FAME" in marker at the row's right edge (exact stars live on the sticky note), with a red "← room to grow" under it when it applies.</summary>
        private void AddFameColumn(Transform row, TierSong song)
        {
            float best = Fame.BestStars(song);
            bool grow = _roomToGrow.Contains(song);
            var fame = GarageDays.Hand(row, $"{Fame.SongFame(best)} FAME", 30, GarageDays.Red);
            fame.alignment = TextAlignmentOptions.MidlineRight;
            fame.textWrappingMode = TextWrappingModes.NoWrap;
            var rect = fame.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0.5f);
            rect.pivot = new Vector2(1, 0.5f);
            rect.sizeDelta = new Vector2(FameWidth - 8f, 36);
            fame.overflowMode = TextOverflowModes.Overflow;
            rect.anchoredPosition = new Vector2(-8, grow ? 10 : 0);
            if (!grow)
            {
                return;
            }
            var note = GarageDays.Hand(row, "← room to grow", 18, GarageDays.Red);
            note.alignment = TextAlignmentOptions.MidlineRight;
            note.textWrappingMode = TextWrappingModes.NoWrap;
            var noteRect = note.rectTransform;
            noteRect.anchorMin = noteRect.anchorMax = new Vector2(1, 0.5f);
            noteRect.pivot = new Vector2(1, 0.5f);
            noteRect.sizeDelta = new Vector2(FameWidth - 8f, 24);
            noteRect.anchoredPosition = new Vector2(-8, -18);
            note.overflowMode = TextOverflowModes.Overflow;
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
            string label = $"{song.Title} — {song.Artist}";
            return song.StandIn ? label + "  · stand-in" : label;
        }

        private string SongDetails(TierSong song)
        {
            string year = string.IsNullOrEmpty(song.Year) ? "" : $" ({song.Year})";
            string best = song.Passed
                ? $"Best: {song.BestStars} stars, {song.BestAccuracy * 100f:0}% notes hit"
                : CareerProgress.HasFailed(_save, _tier, song) ? "Failed: not passed yet" : "Not passed yet";
            string details = $"{song.Artist}{year}\n{best}";
            if (song.Passed && Fame.Applies(_save))
            {
                float exact = Fame.BestStars(song);
                details += $"\nBest exact: {exact:0.00} stars = {Fame.SongFame(exact)} fame";
            }
            details += RerollLine(song);
            if (song.StandIn && song.Spellings != null && song.Spellings.Count > 0)
            {
                details += $"\nStand-in for {song.Spellings[0].Title} — {song.Spellings[0].Artist}: "
                    + "install it and it takes this spot.";
            }
            return details;
        }

        private async UniTaskVoid OpenFlow()
        {
            var ct = Lifetime;
            var plan = _plan;
            _plan = null;

            Busy = true;
            _preview.Stop(fade: true);
            try
            {
                await RefreshSongs();

                // The gig's beats were queued when it was recorded; the page never waits for the manager.
                if (plan == null)
                {
                    if (CareerFlow.NeedsTierIntro(_save, _tier))
                    {
                        CareerStory.Tell(_save, StoryBeatKind.TierIntro, _tier);
                    }
                    return;
                }

                switch (plan.Step)
                {
                    case ReturnStep.EncoreIntro:
                    {
                        int choice = await CareerDialogs.ChoiceAsync("Encore", "The crowd wants one more.", ct,
                            "Play encore", "Later");
                        if (choice == 0 && Tier.Encore != null)
                        {
                            Busy = false;
                            Play(Tier.Encore, true);
                        }
                        else
                        {
                            CareerStory.Tell(_save, StoryBeatKind.EncoreIntro, plan.TierIndex);
                        }
                        break;
                    }
                    case ReturnStep.TierOutroThenMap:
                    case ReturnStep.CallbackThenMap:
                        // The outro or call-back pops up on the map once it is written.
                        CareerMenus.TierMap.FocusCurrentTier();
                        TurnBack(Manager.PopMenu);
                        break;
                    case ReturnStep.FinalOutroThenSlots:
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

        /// <summary>The song details' reroll line: what the next one costs (Medium and up), or that Easy's one is used.</summary>
        private string RerollLine(TierSong song)
        {
            if (_save.IsPack)
            {
                return "";
            }
            if (!Fame.Applies(_save))
            {
                return song.Rerolled ? "\nRerolled (no reroll left)" : "";
            }
            string done = song.Rerolls > 1 ? $"Rerolled {song.Rerolls} times · " : song.Rerolled ? "Rerolled · " : "";
            return $"\n{done}Reroll: {Fame.RerollCost(_save, song)} fame ({Fame.Spare(_save)} spare)";
        }

        private void RerollSelected()
        {
            if (Busy || _launching)
            {
                return;
            }
            var selected = Group.SelectedBehaviour;
            if (selected == null || !_rowSongs.TryGetValue(selected, out var song))
            {
                return; // the locked encore has no song to swap
            }
            Reroll(song).Forget();
        }

        private async UniTaskVoid Reroll(TierSong song)
        {
            var ct = Lifetime;
            Busy = true;
            _preview.Stop(fade: true);
            try
            {
                if (!SetlistBuilder.CanReroll(_save, _tier, song))
                {
                    await CareerDialogs.MessageAsync("Already rerolled", "On Easy, each song spot gets one reroll.", ct);
                    return;
                }

                int cost = Fame.RerollCost(_save, song);
                int fame = song.Passed && Fame.Applies(_save) ? Fame.SongFame(Fame.BestStars(song)) : 0;
                int spare = Fame.Spare(_save);
                if (!Fame.CanAffordReroll(_save, song))
                {
                    string lost = fame > 0 ? $", plus the {fame} fame this song earned" : "";
                    string why = Fame.NextGoalTier(_save) >= 0
                        ? $"You have {spare} spare fame (fame over what the next venue needs)."
                        : $"You have {spare} fame.";
                    await CareerDialogs.MessageAsync("Not enough fame",
                        $"Rerolling this spot costs {cost} fame{lost}. {why} Play songs better to earn more.", ct);
                    return;
                }

                string text = $"{song.Title} will be swapped for another song of the same difficulty.";
                if (cost > 0)
                {
                    text += $" It costs {cost} fame (you have {spare} spare).";
                }
                if (fame > 0)
                {
                    text += $" Its {fame} fame goes with it.";
                }
                if (await CareerDialogs.ChoiceAsync("Reroll this song?", text, ct, "Reroll", "Keep it") != 0)
                {
                    return;
                }

                bool changed = false;
                string error = null;
                BackCancelsBusy = true;
                SetProgress(0f);
                SetStatus("Finding a new song…");
                try
                {
                    changed = await CareerRuntime.Service.RerollAsync(_save, _tier, song, ProgressSink(), ct);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    YargLogger.LogException(e, "Career: failed to save rerolled setlist");
                    error = "The new setlist couldn't be saved.";
                    changed = true;
                }
                finally
                {
                    await UniTask.SwitchToMainThread();
                    BackCancelsBusy = false;
                    SetProgress(null);
                }
                ct.ThrowIfCancellationRequested();

                // Songs re-sort by difficulty; keep the cursor on the spot that changed.
                int index = Tier.Songs.IndexOf(song);
                Render(index >= 0 ? index : Tier.Songs.Count);
                if (error != null)
                {
                    await CareerDialogs.MessageAsync("Couldn't save", error, ct);
                }
                else if (!changed)
                {
                    await CareerDialogs.MessageAsync("No reroll", "No other song fits this spot.", ct);
                }
            }
            catch (OperationCanceledException)
            {
                // Menu closed.
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: reroll failed");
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
            int installedBefore = InstalledSpots();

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

            // Re-matching can also open venues (no event), so the setlist redraws either way.
            Render(SelectedRow);
            if (replaced > 0 && _save.IsPack)
            {
                // The count covers both directions; only when every change was a song arriving say so.
                bool onlyArrived = InstalledSpots() - installedBefore == replaced;
                string text = !onlyArrived
                    ? $"Your library changed: {replaced} setlist spots updated."
                    : replaced == 1 ? "1 song is now installed." : $"{replaced} songs are now installed.";
                await CareerDialogs.MessageAsync("Setlist updated", text, ct);
            }
            else if (replaced > 0)
            {
                await CareerDialogs.MessageAsync("Setlist updated",
                    replaced == 1 ? "A song left your library and was replaced." : $"{replaced} songs left your library and were replaced.", ct);
            }
            if (error != null)
            {
                await CareerDialogs.MessageAsync("Couldn't save", error, ct);
            }
        }

        /// <summary>Installed spots across the whole career (songs and encores).</summary>
        private int InstalledSpots()
        {
            return _save.Tiers.Sum(t => t.Songs.Count(x => x.IsInstalled) + (t.Encore != null && t.Encore.IsInstalled ? 1 : 0));
        }

        private void Play(TierSong song, bool encore)
        {
            // A missing pack spot has no song to launch.
            if (Busy || song == null || !song.IsInstalled)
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
            await ShowMessage("Encore locked", $"{EncoreUnlockText()} to unlock the encore.");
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
