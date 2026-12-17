using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using YARG.Career.Model;

namespace YARG.Career.Progression
{
    // Not "NoteStyle": that name is taken by StoryNotes.
    public enum GigNoteStyle
    {
        MyProfile,
        RockBand,
        GuitarHero,
    }

    /// <summary>Per-career gig look (note style + lane camera) as built-in preset Guids on the save.</summary>
    public static class GigLook
    {
        public static readonly IReadOnlyList<string> StyleLabels = new[] { "My profile", "Rock Band", "Guitar Hero" };

        public static readonly IReadOnlyList<string> CameraLabels = new[]
        {
            "My profile", "Default", "High FOV", "The Band 1", "The Band 2", "The Band 3", "The Band 4",
            "Hero 2", "Hero 3", "Hero Traveling the World", "Hero Live", "Clone", "Circular",
        };

        private const string RockBandTheme = "Rectangular";
        private const string GuitarHeroTheme = "Circular (Beta)";
        private const string RockBandColors = "Default";
        private const string GuitarHeroColors = "Circular";
        private const string RockBandCamera = "The Band 3";
        private const string GuitarHeroCamera = "Hero 3";

        /// <summary>Same as YARG's BasePreset default Guid: MD5 of the UTF-8 name.</summary>
        public static Guid PresetId(string builtInName)
        {
            using var md5 = MD5.Create();
            return new Guid(md5.ComputeHash(Encoding.UTF8.GetBytes(builtInName)));
        }

        public static GigNoteStyle StyleOf(CareerSave s)
        {
            if (s.LookTheme == PresetId(RockBandTheme)) return GigNoteStyle.RockBand;
            if (s.LookTheme == PresetId(GuitarHeroTheme)) return GigNoteStyle.GuitarHero;
            return GigNoteStyle.MyProfile;
        }

        public static void SetStyle(CareerSave s, GigNoteStyle style)
        {
            switch (style)
            {
                case GigNoteStyle.RockBand:
                    s.LookTheme = PresetId(RockBandTheme);
                    s.LookColors = PresetId(RockBandColors);
                    s.LookCamera = PresetId(RockBandCamera);
                    break;
                case GigNoteStyle.GuitarHero:
                    s.LookTheme = PresetId(GuitarHeroTheme);
                    s.LookColors = PresetId(GuitarHeroColors);
                    s.LookCamera = PresetId(GuitarHeroCamera);
                    break;
                default:
                    s.LookTheme = Guid.Empty;
                    s.LookColors = Guid.Empty;
                    s.LookCamera = Guid.Empty;
                    break;
            }
        }

        public static int CameraIndex(CareerSave s)
        {
            if (s.LookCamera == Guid.Empty) return 0;
            for (int i = 1; i < CameraLabels.Count; i++)
            {
                if (PresetId(CameraLabels[i]) == s.LookCamera) return i;
            }
            return 0;
        }

        public static void SetCamera(CareerSave s, int index)
        {
            s.LookCamera = index <= 0 || index >= CameraLabels.Count ? Guid.Empty : PresetId(CameraLabels[index]);
        }
    }
}
