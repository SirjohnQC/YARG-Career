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
    }

    /// <summary>
    /// Plays the owner's career sounds from StreamingAssets/career/sounds/{UI,failing,winning} through YARG's
    /// audio engine at the SFX volume. Each file loads once and restarts on every play, so a held key never
    /// stacks it. A missing or unreadable file is skipped with one warning; nothing here ever throws.
    /// </summary>
    public static class CareerSounds
    {
        private const string Voice = "male"; // female lines ship for a later band/character creator

        private static readonly string[] Extensions = { ".wav", ".mp3", ".ogg", ".opus", ".flac" };

        private static readonly Dictionary<CareerSound, string> UiNames = new()
        {
            { CareerSound.Up, "guitar_strings_going_up" },
            { CareerSound.Down, "guitar_strings_going_down" },
            { CareerSound.Left, "guitar_noise_music_left" },
            { CareerSound.Right, "guitar_noise_music_right" },
            { CareerSound.Select, "select" },
            { CareerSound.SelectGig, "selecting_gig" },
            { CareerSound.PageTurn, "page_turn" },
        };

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
        }

        public static void Play(CareerSound sound)
        {
            PlayFile("UI", UiNames[sound]);
        }

        /// <summary>"Ah man", or "ah man again" when the band has failed this song before.</summary>
        public static void PlayFail(string songHash)
        {
            PlayFile("failing", CareerSoundNames.PickFail(CareerSession.Save?.Story?.History, songHash, Voice));
        }

        /// <summary>The venue's win sound for this star count, if there is one.</summary>
        public static void PlayWin(int tierIndex, int stars)
        {
            try
            {
                var dir = Path.Combine(Root, "winning");
                if (!Directory.Exists(dir))
                {
                    return;
                }
                var names = new List<string>();
                foreach (var file in Directory.GetFiles(dir))
                {
                    if (IsSound(file))
                    {
                        names.Add(Path.GetFileNameWithoutExtension(file));
                    }
                }
                var pick = CareerSoundNames.PickWin(names, tierIndex, stars);
                if (pick != null)
                {
                    PlayFile("winning", pick);
                }
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning("Career: win sound skipped: {0}", e.Message);
            }
        }

        private static void PlayFile(string folder, string name)
        {
            try
            {
                var mixer = Get(folder, name);
                if (mixer == null)
                {
                    return;
                }
                mixer.SetVolume(SettingsManager.Settings.SfxVolume.Value);
                mixer.SetPosition(0);
                mixer.Play();
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning<string, string>("Career: sound {0} skipped: {1}", name, e.Message);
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
