using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Persistence;
using YARG.Career.Progression;
using YARG.Core.Game;

namespace YARG.Career.UnitTests.Progression
{
    public class GigLookTests
    {
        [Test] public void PresetId_MatchesYargBuiltIns()
        {
            Assert.That(GigLook.PresetId("Default"), Is.EqualTo(CameraPreset.Default.Id));
            Assert.That(GigLook.PresetId("Circular"), Is.EqualTo(ColorProfile.CircularDefault.Id));
        }

        [Test] public void CameraLabels_AllExistInYarg()
        {
            var names = CameraPreset.Defaults.Select(p => p.Name).ToHashSet();
            Assert.That(GigLook.CameraLabels.Skip(1), Is.All.Matches<string>(names.Contains));
            Assert.That(GigLook.CameraLabels.Count, Is.EqualTo(13));
        }

        [Test] public void SetStyle_RockBand()
        {
            var s = new CareerSave(); GigLook.SetStyle(s, GigNoteStyle.RockBand);
            Assert.That(s.LookTheme, Is.EqualTo(GigLook.PresetId("Rectangular")));
            Assert.That(s.LookColors, Is.EqualTo(ColorProfile.Default.Id));
            Assert.That(GigLook.CameraLabels[GigLook.CameraIndex(s)], Is.EqualTo("The Band 3"));
            Assert.That(GigLook.StyleOf(s), Is.EqualTo(GigNoteStyle.RockBand));
        }

        [Test] public void SetStyle_GuitarHero_SetsHero3()
        {
            var s = new CareerSave(); GigLook.SetStyle(s, GigNoteStyle.GuitarHero);
            Assert.That(s.LookTheme, Is.EqualTo(GigLook.PresetId("Circular (Beta)")));
            Assert.That(s.LookColors, Is.EqualTo(ColorProfile.CircularDefault.Id));
            Assert.That(GigLook.CameraLabels[GigLook.CameraIndex(s)], Is.EqualTo("Hero 3"));
            Assert.That(GigLook.StyleOf(s), Is.EqualTo(GigNoteStyle.GuitarHero));
        }

        [Test] public void SetStyle_MyProfile_ClearsAll()
        {
            var s = new CareerSave(); GigLook.SetStyle(s, GigNoteStyle.RockBand); GigLook.SetStyle(s, GigNoteStyle.MyProfile);
            Assert.That(s.LookTheme, Is.EqualTo(Guid.Empty));
            Assert.That(s.LookColors, Is.EqualTo(Guid.Empty));
            Assert.That(s.LookCamera, Is.EqualTo(Guid.Empty));
            Assert.That(GigLook.StyleOf(s), Is.EqualTo(GigNoteStyle.MyProfile));
        }

        [Test] public void SetCamera_ZeroClears_OtherKeepsStyle()
        {
            var s = new CareerSave(); GigLook.SetStyle(s, GigNoteStyle.RockBand);
            int clone = GigLook.CameraLabels.ToList().IndexOf("Clone");
            GigLook.SetCamera(s, clone);
            Assert.That(GigLook.StyleOf(s), Is.EqualTo(GigNoteStyle.RockBand));
            Assert.That(GigLook.CameraLabels[GigLook.CameraIndex(s)], Is.EqualTo("Clone"));
            GigLook.SetCamera(s, 0);
            Assert.That(s.LookCamera, Is.EqualTo(Guid.Empty));
        }

        [Test] public void OldSave_LoadsAsMyProfile()
        {
            var s = JsonConvert.DeserializeObject<CareerSave>("{\"Version\":1,\"Slot\":1,\"BandName\":\"Old\"}");
            Assert.That(GigLook.StyleOf(s), Is.EqualTo(GigNoteStyle.MyProfile));
            Assert.That(GigLook.CameraIndex(s), Is.EqualTo(0));
            Assert.That(s.LookTheme, Is.EqualTo(Guid.Empty));
            Assert.That(s.LookColors, Is.EqualTo(Guid.Empty));
            Assert.That(s.LookCamera, Is.EqualTo(Guid.Empty));
        }

        [Test] public void Look_RoundTripsThroughStore()
        {
            var dir = Path.Combine(Path.GetTempPath(), "career_store_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var store = new CareerStore(dir);
                var s = new CareerSave
                {
                    Slot = 1, ProfileId = Guid.NewGuid(), BandName = "B", Instrument = YARG.Core.Instrument.FiveFretGuitar,
                    Difficulty = YARG.Core.Difficulty.Hard, Seed = 1, CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                };
                s.Tiers.Add(new CareerTier { Name = "Garage", Encore = new TierSong { SongHash = "e" } });
                GigLook.SetStyle(s, GigNoteStyle.GuitarHero);
                store.Save(s);
                var loaded = store.Load(1);
                Assert.That(loaded.LookTheme, Is.EqualTo(s.LookTheme));
                Assert.That(loaded.LookColors, Is.EqualTo(s.LookColors));
                Assert.That(loaded.LookCamera, Is.EqualTo(s.LookCamera));
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
