using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Core.Engine;
using YARG.Core.Engine.Guitar;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Localization;
using YARG.Player;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The Garage Days "gig report" laid over YARG's score screen after a passed career gig: the song, score,
    /// stars, a FIRST PLAY / NEW BEST stamp, the fame it earned, the main stats, the fame meter and the venue's
    /// Polaroid. Display only: the result is already recorded, and YARG's screen and Continue work underneath.
    /// See docs/superpowers/specs/2026-12-15-career-fame-page-gig-report-design.md.
    /// </summary>
    public class GigReport : MonoBehaviour
    {
        // Above the score screen's canvases (0), below YARG's persistent UI (help bar, dialogs: 100+).
        private const int SortingOrder = 50;

        private GameObject _root;

        /// <summary>
        /// Shows the report for the career player's result. Returns null (and logs) outside a career gig or if it
        /// can't be drawn; never throws, so YARG's score screen is never blocked.
        /// </summary>
        public static GigReport Show(Transform parent, SongEntry song, YargPlayer player, BaseStats stats)
        {
            if (!CareerSession.Active || player == null || stats == null)
            {
                YargLogger.LogDebug("Career: no gig report (not a recorded career pass)");
                return null;
            }

            GameObject go = null;
            try
            {
                go = new GameObject("CareerGigReport", typeof(RectTransform));
                if (parent != null)
                {
                    // Lives and unloads with the score screen's scene.
                    SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
                    go.layer = parent.gameObject.layer;
                }
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;
                var scaler = go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                // No raycaster: clicks pass through to YARG's screen.

                var report = go.AddComponent<GigReport>();
                report.Build(song, player, stats);
                return report;
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: gig report failed; showing YARG's score screen");
                if (go != null)
                {
                    Destroy(go);
                }
                return null;
            }
        }

        /// <summary>Hidden while YARG's advanced stats are shown.</summary>
        public void SetVisible(bool visible)
        {
            if (_root != null)
            {
                _root.SetActive(visible);
            }
        }

        public static void Hide(GigReport report)
        {
            if (report != null)
            {
                Destroy(report.gameObject);
            }
        }

        private void Build(SongEntry song, YargPlayer player, BaseStats stats)
        {
            var save = CareerSession.Save;
            int tierIndex = CareerSession.TierIndex;
            bool encore = CareerSession.IsEncore;
            var tierSong = FindSong(save, tierIndex, CareerSession.Song, encore);
            var summary = GigFame.Summarize(save, tierSong, CareerSession.FameBefore, CareerSession.BestBefore,
                CareerSession.LastOutcome);

            var rootRect = CareerMenus.NewRect("Root", transform);
            GarageDays.Stretch(rootRect);
            _root = rootRect.gameObject;

            // Dim YARG's screen so the sheet reads as laid on top of it; the help bar stays above.
            var dim = CareerMenus.NewImage("Dim", rootRect, new Color(GarageDays.Charcoal.r, GarageDays.Charcoal.g,
                GarageDays.Charcoal.b, 0.86f));
            dim.raycastTarget = false;
            GarageDays.Stretch(dim.rectTransform);

            var sheet = GarageDays.PaperSheet(rootRect, -0.8f);
            GarageDays.At(sheet, 110, 120, 1100, 860);

            // Song title strip and the "artist · instrument · difficulty" line.
            var title = GarageDays.TitleBanner(sheet, song != null ? song.Name : tierSong?.Title ?? "");
            title.enableAutoSizing = true;
            title.fontSizeMin = 40;
            title.fontSizeMax = 76;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            GarageDays.At((RectTransform) title.transform.parent, -24, 30, 860, 104);

            string artist = song != null ? song.Artist : tierSong?.Artist ?? "";
            var sub = Line(sheet, "Sub", 26, $"{artist}  ·  {player.Profile.CurrentInstrument.ToLocalizedName()}  ·  " +
                $"{player.Profile.CurrentDifficulty.ToLocalizedName()}", 50, 150, 1000, 40);
            sub.overflowMode = TextOverflowModes.Ellipsis;

            // Score, stars and exact stars on the left; the fame stamp on the right.
            var score = GarageDays.Hand(sheet, stats.TotalScore.ToString("N0"), 76, GarageDays.DarkText);
            score.alignment = TextAlignmentOptions.MidlineLeft;
            GarageDays.At(score.rectTransform, 50, 200, 520, 100);
            var stars = GarageDays.Stars(sheet, Mathf.Clamp((int) stats.Stars, 0, 5), 5, 44);
            stars.anchorMin = stars.anchorMax = new Vector2(0, 1);
            stars.pivot = new Vector2(0, 1);
            stars.anchoredPosition = new Vector2(54, -305);
            Line(sheet, "Exact", 24, $"{stats.Stars:0.00} stars", 54, 360, 400, 34);

            BuildFame(sheet, summary);
            BuildStats(sheet, stats);

            if (summary.ShowsFame && summary.GoalTier >= 0)
            {
                var meter = FameMeter.Build(sheet, GarageDays.DarkText, 1000);
                GarageDays.At(meter.Root, 50, 750, 1000, 74);
                meter.Show(save, summary.FameAfter, summary.GoalTier, summary.GoalReached);
            }

            // The venue's Polaroid, stamped cleared.
            int photoTier = Mathf.Clamp(tierIndex, 0, save.Tiers.Count - 1);
            var photo = GarageDays.Polaroid(rootRect, GarageDays.VenuePhoto(photoTier, save.Seed),
                save.Tiers[photoTier].Name);
            GarageDays.At(photo, 1300, 170, 500, 600);
            photo.localRotation = Quaternion.Euler(0, 0, 3f);
            var cleared = GarageDays.Stamp(rootRect, encore ? "ENCORE CLEARED" : "CLEARED", -8f);
            GarageDays.At((RectTransform) cleared.transform.parent, 1330, 800, 440, 110);
        }

        /// <summary>"+N FAME" in marker (or the quiet "no new fame" line) and the FIRST PLAY / NEW BEST stamp.</summary>
        private static void BuildFame(RectTransform sheet, GigFameSummary summary)
        {
            if (summary.ShowsFame && summary.Gain > 0)
            {
                var gain = GarageDays.Hand(sheet, $"+{summary.Gain} FAME", 96, GarageDays.Red);
                gain.alignment = TextAlignmentOptions.Center;
                gain.textWrappingMode = TextWrappingModes.NoWrap;
                gain.overflowMode = TextOverflowModes.Overflow;
                GarageDays.At(gain.rectTransform, 600, 190, 460, 120);
            }
            else if (summary.ShowsFame)
            {
                var none = Line(sheet, "NoFame", 26, $"no new fame — best is {summary.BestAfter:0.00}★", 600, 230, 460, 40);
                none.alignment = TextAlignmentOptions.Center;
            }

            string label = summary.Stamp switch
            {
                GigStamp.FirstPlay => "FIRST PLAY",
                GigStamp.NewBest => "NEW BEST",
                _ => null,
            };
            if (label != null)
            {
                var stamp = GarageDays.Stamp(sheet, label, -6f);
                GarageDays.At((RectTransform) stamp.transform.parent, 700, 320, 260, 70);
            }
        }

        /// <summary>Notes, max streak, Star Power phrases, and (guitar) overstrums · ghost inputs.</summary>
        private static void BuildStats(RectTransform sheet, BaseStats stats)
        {
            int pct = stats.TotalNotes > 0 ? Mathf.FloorToInt(100f * stats.NotesHit / stats.TotalNotes) : 100;
            string red = ColorUtility.ToHtmlStringRGB(GarageDays.Red);
            var rows = new System.Collections.Generic.List<(string, string)>
            {
                ("Notes", $"{stats.NotesHit} / {stats.TotalNotes}   <color=#{red}>{pct}%</color>"),
                ("Max streak", $"{stats.MaxCombo}"),
                ("Star Power phrases", $"{stats.StarPowerPhrasesHit} / {stats.TotalStarPowerPhrases}"),
            };
            if (stats is GuitarStats guitar)
            {
                rows.Add(("Overstrums · ghost inputs", $"{guitar.Overstrums} · {guitar.GhostInputs}"));
            }

            float y = 430;
            foreach (var (name, value) in rows)
            {
                Line(sheet, "Stat", 30, name, 54, y, 600, 46);
                var v = Line(sheet, "Value", 30, value, 560, y, 490, 46);
                v.alignment = TextAlignmentOptions.MidlineRight;
                y += 70;
            }
        }

        private static TextMeshProUGUI Line(RectTransform parent, string name, float size, string text, float x, float y,
            float width, float height)
        {
            var t = GarageDays.Text(name, parent, GarageDays.TypeFont, size, GarageDays.DarkText);
            t.text = text;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            GarageDays.At(t.rectTransform, x, y, width, height);
            return t;
        }

        /// <summary>The save's own copy of the song just played (the session may hold an older reference).</summary>
        private static TierSong FindSong(CareerSave save, int tierIndex, TierSong played, bool encore)
        {
            if (played == null || tierIndex < 0 || tierIndex >= save.Tiers.Count)
            {
                return played;
            }
            var tier = save.Tiers[tierIndex];
            if (encore)
            {
                return tier.Encore ?? played;
            }
            return tier.Songs.Find(s => s.SongHash == played.SongHash) ?? played;
        }
    }
}
