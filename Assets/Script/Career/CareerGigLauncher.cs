using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Core;
using YARG.Core.Game;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Player;
using YARG.Settings.Customization;
using YARG.Song;

namespace YARG.Career
{
    /// <summary>Launches a career gig and records its outcome. The profile is borrowed for the gig and restored after.</summary>
    public static class CareerGigLauncher
    {
        private static YargProfile _profile;
        private static Instrument _savedInstrument;
        private static Difficulty _savedDifficulty;
        private static Modifier _savedModifiers;
        private static Guid _savedTheme;
        private static Guid _savedColors;
        private static Guid _savedCamera;

        /// <summary>
        /// Starts a gig. Returns false, changing nothing, if the career's profile has no player
        /// or the song is not in the library.
        /// </summary>
        public static bool Play(CareerSave s, int tierIndex, TierSong song, bool encore)
        {
            YargPlayer player = null;
            foreach (var p in PlayerContainer.Players)
            {
                if (p.Profile.Id == s.ProfileId)
                {
                    player = p;
                    break;
                }
            }
            if (player == null)
            {
                return false;
            }

            SongEntry entry = null;
            foreach (var e in SongContainer.Songs)
            {
                if (e.Hash.ToString() == song.SongHash)
                {
                    entry = e;
                    break;
                }
            }
            if (entry == null)
            {
                return false;
            }

            // Borrow the profile. Only save the originals once, so a repeated Play can't overwrite them.
            if (_profile == null)
            {
                _profile = player.Profile;
                _savedInstrument = _profile.CurrentInstrument;
                _savedDifficulty = _profile.CurrentDifficulty;
                _savedModifiers = _profile.CurrentModifiers;
                _savedTheme = _profile.ThemePreset;
                _savedColors = _profile.ColorProfile;
                _savedCamera = _profile.CameraPreset;
            }

            var profile = player.Profile;
            profile.CurrentInstrument = s.Instrument;
            profile.CurrentDifficulty = s.Difficulty;
            profile.RemoveModifiers(profile.CurrentModifiers);

            // Borrow the career's look. An empty or unresolved Guid keeps the profile's own.
            if (s.LookTheme != Guid.Empty)
            {
                if (CustomContentManager.ThemePresets.TryGetPresetById(s.LookTheme, out _))
                {
                    profile.ThemePreset = s.LookTheme;
                }
                else
                {
                    YargLogger.LogFormatWarning("Career: gig look preset {0} not found; using the profile's own", s.LookTheme);
                }
            }
            if (s.LookColors != Guid.Empty)
            {
                if (CustomContentManager.ColorProfiles.TryGetPresetById(s.LookColors, out _))
                {
                    profile.ColorProfile = s.LookColors;
                }
                else
                {
                    YargLogger.LogFormatWarning("Career: gig look preset {0} not found; using the profile's own", s.LookColors);
                }
            }
            if (s.LookCamera != Guid.Empty)
            {
                if (CustomContentManager.CameraSettings.TryGetPresetById(s.LookCamera, out _))
                {
                    profile.CameraPreset = s.LookCamera;
                }
                else
                {
                    YargLogger.LogFormatWarning("Career: gig look preset {0} not found; using the profile's own", s.LookCamera);
                }
            }

            GlobalVariables.State = PersistentState.Default;
            GlobalVariables.State.CurrentSong = entry;
            GlobalVariables.State.SongSpeed = 1f;
            GlobalVariables.State.IsPractice = false;

            CareerSession.PendingReaction = null;
            CareerSession.LastOutcome = default;
            CareerSession.Begin(s, tierIndex, song, encore);
            CareerStory.GigRunning = true; // no new story requests while the song plays
            YARG.Career.Menus.CareerLoadingStrip.Attach();
            GlobalVariables.Instance.LoadScene(SceneIndex.Gameplay);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void HookSceneLoads()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>
        /// A new run of the gig (Retry from the fail menu reloads the gameplay scene) supersedes a failed
        /// attempt from an earlier run: that fail stays recorded, but it is not narrated when the player
        /// then quits without a new result.
        /// </summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.buildIndex == (int) SceneIndex.Gameplay && CareerSession.Active)
            {
                CareerStory.GigRunning = true; // a Retry runs the song again
                if (CareerSession.PendingReaction != null && !CareerSession.PendingReaction.Passed)
                {
                    CareerSession.PendingReaction = null;
                }
            }
        }

        /// <summary>Puts the profile's own instrument, difficulty, modifiers and look back. Safe to call repeatedly.</summary>
        public static void RestoreProfile()
        {
            if (_profile == null)
            {
                return;
            }

            _profile.CurrentInstrument = _savedInstrument;
            _profile.CurrentDifficulty = _savedDifficulty;
            _profile.RemoveModifiers(_profile.CurrentModifiers);
            if (_savedModifiers != Modifier.None)
            {
                _profile.AddSingleModifier(_savedModifiers);
            }
            _profile.ThemePreset = _savedTheme;
            _profile.ColorProfile = _savedColors;
            _profile.CameraPreset = _savedCamera;
            _profile = null;
        }

        /// <summary>
        /// Ends the gig: restores the profile and clears the in-gig session. Safe to call repeatedly.
        /// The return fields on CareerSession stay set for the menu.
        /// </summary>
        public static void Finish()
        {
            RestoreProfile();
            CareerSession.End();
            CareerStory.GigRunning = false;
        }

        /// <summary>Ends the gig and asks the menu to reopen the career.</summary>
        public static void FinishAndReturn()
        {
            var save = CareerSession.Save;
            if (save != null)
            {
                CareerSession.ReturnSave = save;
                CareerSession.ReturnTierIndex = CareerSession.TierIndex;
                CareerSession.ReturnToCareer = true;
            }
            Finish();
        }

        /// <summary>Builds a pass/fail attempt for the active gig.</summary>
        public static AttemptRecord BuildAttempt(bool passed, int stars, float exactStars, float accuracy, int maxCombo,
            float percentReached)
        {
            return new AttemptRecord
            {
                TierIndex = CareerSession.TierIndex,
                SongHash = CareerSession.Song.SongHash,
                Title = CareerSession.Song.Title,
                IsEncore = CareerSession.IsEncore,
                Passed = passed,
                Stars = stars,
                ExactStars = exactStars,
                Accuracy = accuracy,
                MaxCombo = maxCombo,
                PercentReached = percentReached,
                At = DateTime.UtcNow,
            };
        }

        /// <summary>Records a failed attempt for the active gig. Called once per fail.</summary>
        public static void RecordFail(float percentReached)
        {
            if (!CareerSession.Active)
            {
                return;
            }
            RecordAttempt(BuildAttempt(false, 0, 0f, 0f, 0, Mathf.Clamp01(percentReached)));
        }

        /// <summary>
        /// Records the attempt against the active save and queues it for narration.
        /// A save failure is logged and swallowed: the attempt is lost but the player is never stranded.
        /// </summary>
        public static void RecordAttempt(AttemptRecord attempt)
        {
            var save = CareerSession.Save;
            if (save == null || attempt == null)
            {
                return;
            }

            CareerSession.PendingReaction = attempt;
            CareerSession.FameBefore = Fame.BandFame(save);
            CareerSession.BestBefore = Fame.BestStars(CareerSession.Song);
            try
            {
                CareerRuntime.EnsureInitialized();
                CareerSession.LastOutcome = CareerRuntime.Service.Record(save, attempt);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                CareerSession.LastOutcome = default;
                YargLogger.LogException(e, "Career: failed to save attempt, continuing without it");
            }

            // A pass ends the gig: the story may run again, and the pass queues its beats now so the big ones are
            // usually ready by the time the player is back in career. A fail stays paused (the fail menu may Retry
            // straight into the song); it is narrated on return, and leaving the gig unpauses through Finish.
            if (attempt.Passed)
            {
                CareerStory.GigRunning = false;
                var plan = CareerFlow.PlanReturn(attempt, CareerSession.LastOutcome, CareerSession.TierIndex,
                    Fame.Applies(save));
                foreach (var (kind, tier) in CareerFlow.BeatsAfterGig(plan, save.Tiers.Count))
                {
                    CareerStory.Tell(save, kind, tier, kind == StoryBeatKind.SongReaction ? attempt : null);
                }
            }
        }

        /// <summary>
        /// Hides pause-menu controls that would undermine a career gig (no-fail, practice) and
        /// relabels the fail menu. Does nothing outside a career gig.
        /// </summary>
        public static void ApplyPauseRestrictions(GameObject menu)
        {
            if (!CareerSession.Active)
            {
                return;
            }

            bool isFail = menu.GetComponent<YARG.Gameplay.HUD.FailPause>() != null;
            var expected = isFail
                ? new[] { "Enable No Fail and Resume", "Enable No Fail and Restart", "Practice Mode", "Restart", "Back to Library" }
                : new[] { "Practice", "Settings" };
            var found = new System.Collections.Generic.HashSet<string>();

            foreach (var t in menu.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    // No-fail, practice (speed control) and the quick settings (global NoFail setting) are off-limits.
                    case "Enable No Fail and Resume":
                    case "Enable No Fail and Restart":
                    case "Practice Mode":
                    case "Practice":
                    case "Settings":
                        t.gameObject.SetActive(false);
                        found.Add(t.name);
                        break;
                    case "Restart":
                        Relabel(t, "Retry");
                        found.Add(t.name);
                        break;
                    case "Back to Library":
                    case "Back To Library":
                        Relabel(t, "Back to venue");
                        found.Add("Back to Library");
                        break;
                }
            }

            foreach (var name in expected)
            {
                if (!found.Contains(name))
                {
                    YargLogger.LogWarning($"Career: pause control \"{name}\" not found in {menu.name}; was it renamed?");
                }
            }

            // The Garage Days card replaces the pause and fail menus' look and controls.
            YARG.Career.Menus.CareerPauseCard.Attach(menu);
        }

        private static void Relabel(Transform t, string text)
        {
            var label = t.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = text;
            }
        }
    }
}
