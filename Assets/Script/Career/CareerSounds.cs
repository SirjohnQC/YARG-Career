using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using YARG.Career.Story;
using YARG.Core.Audio;
using YARG.Core.Logging;
using YARG.Settings;

namespace YARG.Career
{
    public enum CareerSound
    {
        Up,
        Down,
        Left,
        Right,
        Select,
        SelectGig,
        PageTurn,
        /// <summary>The quiet click when the selection moves up or down a list.</summary>
        Tick,
        /// <summary>The tour bus pulling away to the next venue (CAREER).</summary>
        Bus,
        /// <summary>Switching to the tab on the left (Yellow): a drum hit.</summary>
        TabLeft,
        /// <summary>Switching to the tab on the right (Blue): a different drum.</summary>
        TabRight,
    }

    /// <summary>
    /// Plays the owner's career sounds from StreamingAssets/career/sounds/{UI,failing,winning} through YARG's
    /// audio engine at the SFX volume. Each file loads once and restarts on every play, so a held key never
    /// stacks it. A missing or unreadable file is skipped with one warning; nothing here ever throws.
    /// </summary>
    public static class CareerSounds
    {
        /// <summary>The career's chosen voice for spoken lines (male when there is no career).</summary>
        private static string Voice => YARG.Career.Model.CareerVoice.Normalize(CareerSession.Save?.Voice);

        private static readonly string[] Extensions = { ".wav", ".mp3", ".ogg", ".opus", ".flac" };

        private static readonly Dictionary<CareerSound, string> UiNames = new()
        {
            { CareerSound.Up, "menu_tick" },
            { CareerSound.Down, "menu_tick" },
            { CareerSound.Left, "menu_tick" },
            { CareerSound.Right, "menu_tick" },
            { CareerSound.Select, "select" },
            { CareerSound.SelectGig, "selecting_gig" },
            { CareerSound.PageTurn, "page_turn" },
            { CareerSound.Tick, "menu_tick" },
            { CareerSound.Bus, "bus_drive" },
            { CareerSound.TabLeft, "tab_left" },
            { CareerSound.TabRight, "tab_right" },
        };

        /// <summary>The line for a 5-star pass that is also a new high score (in winning/).</summary>
        public const string FiveStarHighScore = "five_stars_high_score";

        private static readonly Dictionary<string, StemMixer> Loaded = new(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> Missing = new(StringComparer.OrdinalIgnoreCase);

        private static string Root => Path.Combine(Application.streamingAssetsPath, "career", "sounds");

        /// <summary>Loads the menu sounds so the first keypress plays without a delay.</summary>
        public static void Preload()
        {
            foreach (var name in UiNames.Values)
            {
                Get("UI", name);
            }
            foreach (var name in DifficultyNames)
            {
                Get("UI", name);
            }
            foreach (var name in MissTakes())
            {
                Get("missing", name);
            }
        }

        public static void Play(CareerSound sound)
        {
            PlayFile("UI", UiNames[sound]);
        }

        /// <summary>The difficulties with their own sound, easiest (sloppiest guitar) first.</summary>
        private static readonly string[] DifficultyNames =
        {
            "difficulty_easy", "difficulty_medium", "difficulty_hard", "difficulty_expert",
        };

        /// <summary>
        /// The guitar for a difficulty on the New Career screen: a sloppy clunk for Easy up to a shred for Expert.
        /// Falls back to the Right sound when the file is missing.
        /// </summary>
        public static void PlayDifficulty(YARG.Core.Difficulty difficulty)
        {
            string name = difficulty switch
            {
                YARG.Core.Difficulty.Easy => DifficultyNames[0],
                YARG.Core.Difficulty.Medium => DifficultyNames[1],
                YARG.Core.Difficulty.Hard => DifficultyNames[2],
                _ => DifficultyNames[3],
            };
            if (PlayFile("UI", name) <= 0)
            {
                Play(CareerSound.Right);
            }
        }

        /// <summary>"Ah man", or "ah man again" when the band has failed this song before.</summary>
        public static void PlayFail(string songHash)
        {
            PlayFile("failing", CareerSoundNames.PickFail(CareerSession.Save?.Story?.History, songHash, Voice));
        }

        /// <summary>"Five stars and a new high score!" Returns its length in seconds, or 0 when it didn't play.</summary>
        public static double PlayFiveStarHighScore()
        {
            double length = PlayFile("winning", FiveStarHighScore + "_" + Voice);
            return length > 0 ? length : PlayFile("winning", FiveStarHighScore);
        }

        /// <summary>
        /// The venue's win sound for this star count, if there is one. Returns its length in seconds, or 0 when
        /// nothing played.
        /// </summary>
        public static double PlayWin(int tierIndex, int stars)
        {
            try
            {
                var dir = Path.Combine(Root, "winning");
                if (!Directory.Exists(dir))
                {
                    return 0;
                }
                var names = new List<string>();
                foreach (var file in Directory.GetFiles(dir))
                {
                    if (IsSound(file))
                    {
                        names.Add(Path.GetFileNameWithoutExtension(file));
                    }
                }
                var pick = CareerSoundNames.PickWin(names, tierIndex, stars, WinRandom, Voice);
                return pick != null ? PlayFile("winning", pick) : 0;
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning("Career: win sound skipped: {0}", e.Message);
                return 0;
            }
        }

        private static readonly System.Random WinRandom = new();

        private static readonly MissSoundPicker MissPicker = new(new System.Random());
        private static List<string> _missTakes;

        /// <summary>The take names (no extension) in missing/, listed once.</summary>
        private static List<string> MissTakes()
        {
            if (_missTakes != null)
            {
                return _missTakes;
            }
            _missTakes = new List<string>();
            try
            {
                var dir = Path.Combine(Root, "missing");
                if (Directory.Exists(dir))
                {
                    foreach (var file in Directory.GetFiles(dir))
                    {
                        string name = Path.GetFileNameWithoutExtension(file);
                        if (IsSound(file) && (MissSoundPicker.IsMissTake(name, MissKind.Guitar)
                            || MissSoundPicker.IsMissTake(name, MissKind.Drums)))
                        {
                            _missTakes.Add(name);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning("Career: miss sounds skipped: {0}", e.Message);
            }
            return _missTakes;
        }

        /// <summary>
        /// The GH-style miss clank (or drum clack) in a career gig. True when career handled the miss (a take
        /// played, or the 0.1 s throttle swallowed it), so the caller skips YARG's stock sound. False outside a
        /// career gig or when there are no takes for this kind: YARG's own behaviour then stands.
        /// </summary>
        public static bool PlayMiss(MissKind kind)
        {
            try
            {
                if (!CareerSession.Active)
                {
                    return false;
                }
                var takes = MissTakes();
                if (!MissPicker.HasTakes(kind, takes))
                {
                    return false;
                }
                var pick = MissPicker.Pick(kind, takes, Time.realtimeSinceStartupAsDouble);
                if (pick != null)
                {
                    PlayFile("missing", pick, MissVolume);
                }
                return true;
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning("Career: miss sound skipped: {0}", e.Message);
                return false;
            }
        }

        /// <summary>The miss clank's share of the SFX volume: it fires often and sat far above the song.</summary>
        private const float MissVolume = 0.3f;

        /// <summary>Plays a file from the start; returns its length in seconds, or 0 when it didn't play.</summary>
        private static double PlayFile(string folder, string name, float gain = 1f)
        {
            try
            {
                var mixer = Get(folder, name);
                if (mixer == null)
                {
                    return 0;
                }
                mixer.SetVolume(SettingsManager.Settings.SfxVolume.Value * gain);
                mixer.SetPosition(0);
                mixer.Play();
                return mixer.Length;
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning<string, string>("Career: sound {0} skipped: {1}", name, e.Message);
                return 0;
            }
        }

        private static StemMixer Get(string folder, string name)
        {
            string key = folder + "/" + name;
            if (Loaded.TryGetValue(key, out var mixer))
            {
                return mixer;
            }
            if (Missing.Contains(key))
            {
                return null;
            }

            try
            {
                string path = Find(Path.Combine(Root, folder), name);
                if (path != null)
                {
                    mixer = GlobalAudioHandler.LoadCustomFile(path, 1f, SettingsManager.Settings.SfxVolume.Value);
                }
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning<string, string>("Career: could not load sound {0}: {1}", key, e.Message);
                mixer = null;
            }

            if (mixer == null)
            {
                YargLogger.LogFormatWarning("Career: sound {0} not found or unreadable; it will stay silent", key);
                Missing.Add(key);
                return null;
            }
            Loaded[key] = mixer;
            return mixer;
        }

        private static string Find(string dir, string name)
        {
            foreach (var ext in Extensions)
            {
                string path = Path.Combine(dir, name + ext);
                if (File.Exists(path))
                {
                    return path;
                }
            }
            return null;
        }

        private static bool IsSound(string file)
        {
            string ext = Path.GetExtension(file);
            foreach (var e in Extensions)
            {
                if (string.Equals(ext, e, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
