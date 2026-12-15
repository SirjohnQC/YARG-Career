using System;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Core.Logging;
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

        public void SetContext(CareerSave save, int tierIndex, ReturnPlan plan, AttemptRecord reaction)
        {
            _save = save;
            _tier = save == null ? 0 : CareerFlow.ClampTier(save, tierIndex);
            _plan = plan;
            _reaction = reaction;
        }

        private CareerTier Tier => _save.Tiers[_tier];

        protected override void OnShown()
        {
            ClearRows();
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
            ClearRows();
            var tier = Tier;
            SetStatus($"Tier {_tier + 1}: {tier.Name}");

            foreach (var song in tier.Songs)
            {
                var s = song;
                AddRow(SongLabel(s), () => Play(s, false), SongDetails(s));
            }

            var encore = tier.Encore;
            if (encore != null)
            {
                if (CareerProgress.IsEncoreUnlocked(tier))
                {
                    AddRow("Encore: " + SongLabel(encore), () => Play(encore, true), "<b>Encore</b>\n\n" + SongDetails(encore));
                }
                else
                {
                    AddRow("Encore: Locked", () => EncoreLocked().Forget(),
                        $"<b>Encore</b>\n\nPass all {tier.Songs.Count} songs to unlock it.", dimmed: true);
                }
            }
            SelectRow(select);
        }

        private static string SongLabel(TierSong song)
        {
            string stars = song.Passed ? $" - {song.BestStars} stars" : "";
            return $"{song.Title} - {song.Artist}{stars}";
        }

        private static string SongDetails(TierSong song)
        {
            string year = string.IsNullOrEmpty(song.Year) ? "" : $" ({song.Year})";
            string best = song.Passed
                ? $"Best: {song.BestStars} stars, {song.BestAccuracy * 100f:0}% notes hit"
                : "Not passed yet";
            return $"<b>{song.Title}</b>\n{song.Artist}{year}\n\n{best}";
        }

        private async UniTaskVoid OpenFlow()
        {
            var ct = Lifetime;
            var plan = _plan;
            var reaction = _reaction;
            _plan = null;
            _reaction = null;

            Busy = true;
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
                        Manager.PopMenu();
                        break;
                    case ReturnStep.FinalOutroThenSlots:
                        await StoryPanel.TellAsync(_save, StoryBeatKind.TierOutro, plan.TierIndex, null,
                            "Career complete", ct);
                        Manager.PopMenu(); // to the map
                        Manager.PopMenu(); // to the slots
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
            if (CareerGigLauncher.Play(_save, _tier, song, encore))
            {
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
