using System.IO;
using System.Collections.Generic;
using UnityEngine;
using YARG.Helpers;
using YARG.Settings;
using YARG.Core.Song;
using YARG.Core.Venue;
using YARG.Core.IO;
using YARG.Core.Logging;
using YARG.Career; // CAREER:

namespace YARG.Venue
{
    public enum VenueSource
    {
        Global,
        Song,
    }

    public static class VenueLoader
    {
        private static readonly string _venueFolder = Path.Combine(PathHelper.PersistentDataPath, "venue");
        private static readonly string _defaultVenue = Path.Combine(Application.streamingAssetsPath, "venue", "default.yarground");
        public static string VenueFolder
        {
            get
            {
                if (!Directory.Exists(_venueFolder))
                {
                    Directory.CreateDirectory(_venueFolder);
                }
                return _venueFolder;
            }
        }

#nullable enable
        public static BackgroundResult? GetVenue(SongEntry song, out VenueSource source)
        {
            BackgroundResult? result = null;
#nullable disable
            source = VenueSource.Song;

            // CAREER: per-tier venue override
            var careerVenue = TryLoadCareerVenue();
            if (careerVenue != null)
            {
                source = VenueSource.Global;
                return careerVenue;
            }

            if (!SettingsManager.Settings.DisablePerSongBackgrounds.Value)
            {
                result = song.LoadBackground();
            }

            if (!SettingsManager.Settings.DisableGlobalBackgrounds.Value && result == null)
            {
                source = VenueSource.Global;
                result = GetVenuePathFromGlobal();
            }

            if (!SettingsManager.Settings.DisableDefaultBackground.Value && result == null)
            {
                result = LoadDefaultVenue();
            }

            return result;
        }

#nullable enable
        // CAREER: returns the active career tier's venue, or null to fall through
        private static string? CareerPath()
#nullable disable
        {
            if (!CareerSession.Active || CareerRuntime.Tiers == null)
            {
                return null;
            }

            int tier = CareerSession.TierIndex;
            if (tier < 0 || tier >= CareerRuntime.Tiers.Count)
            {
                return null;
            }

            string venueFile = CareerRuntime.Tiers[tier].VenueFile;
            if (string.IsNullOrEmpty(venueFile))
            {
                return null;
            }

            string path = Path.Combine(VenueFolder, venueFile);
            return path;
        }

        public static bool UseBuiltInGarage()
        {
            string path = CareerPath();
            return Path.GetFileName(path) == "career_garage.yarground" && !File.Exists(path);
        }

#nullable enable
        private static BackgroundResult? TryLoadCareerVenue()
#nullable disable
        {
            string path = CareerPath();
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return new BackgroundResult(BackgroundType.Yarground, File.OpenRead(path));
            }
            catch (System.Exception e)
            {
                YargLogger.LogException(e, $"Career: could not open venue `{path}`");
                return null;
            }
        }

#nullable enable
        private static BackgroundResult? GetVenuePathFromGlobal()
#nullable disable
        {
            string[] validExtensions =
            {
                "*.yarground", "*.mp4", "*.mov", "*.webm", "*.png", "*.jpg", "*.jpeg"
            };

            string venueFolder = VenueFolder;
            string launcherVenueFolder = PathHelper.VenuePath;
            var filePaths = new List<string>();
            foreach (var ext in validExtensions)
            {
                filePaths.AddRange(Directory.EnumerateFiles(venueFolder, ext, PathHelper.SafeSearchOptions));
            }

            if (launcherVenueFolder != null && Directory.Exists(launcherVenueFolder))
            {
                // We limit ourselves to yarground here because that's all that will be downloaded by the launcher
                filePaths.AddRange(Directory.EnumerateFiles(launcherVenueFolder, "*.yarground", PathHelper.SafeSearchOptions));
            }

            while (filePaths.Count > 0)
            {
                int index = Random.Range(0, filePaths.Count);
                var file = filePaths[index];
                switch (Path.GetExtension(file))
                {
                    case ".png":
                    case ".jpg":
                    case ".jpeg":
                        var image = YARGImage.Load(file);
                        if (image != null)
                        {
                            return new BackgroundResult(image);
                        }
                        break;
                    case ".mp4":
                    case ".mov":
                    case ".webm":
                        return new BackgroundResult(BackgroundType.Video, File.OpenRead(file));
                    case ".yarground":
                        return new BackgroundResult(BackgroundType.Yarground, File.OpenRead(file));
                    default:
                        filePaths.RemoveAt(index);
                        break;
                }
            }
            return null;
        }

#nullable enable
        private static BackgroundResult? LoadDefaultVenue()
#nullable disable
        {
            if (!File.Exists(_defaultVenue))
            {
                YargLogger.LogWarning("Default venue not found. Build error?");
                return null;
            }

            return new BackgroundResult(BackgroundType.Yarground, File.OpenRead(_defaultVenue));
        }
    }
}