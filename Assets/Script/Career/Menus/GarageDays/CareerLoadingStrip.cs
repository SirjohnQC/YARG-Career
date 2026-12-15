using System;
using TMPro;
using UnityEngine;
using YARG.Career.Progression;
using YARG.Core.Logging;

namespace YARG.Career.Menus
{
    /// <summary>
    /// A Garage Days paper strip under YARG's loading text while a career gig loads: the venue's taped
    /// Polaroid, the venue, tier and song, and an ENCORE stamp. It lives on YARG's persistent loading screen,
    /// which LoadingContext shows and hides, so during a career gig it is up exactly as long as the loading screen is.
    /// </summary>
    public sealed class CareerLoadingStrip : MonoBehaviour
    {
        // The loading screen is a 16:9 rect; YARG's phrase sits at y -190 from its centre, and the sub
        // phrase below it is empty during a gig load. The strip takes that space.
        private const float StripY = -385f;
        private static readonly Vector2 StripSize = new Vector2(1000, 270);

        private GameObject _strip;

        /// <summary>Adds the strip component to YARG's loading screen, once.</summary>
        public static void Attach()
        {
            var screen = LoadingScreen.Instance;
            if (screen == null)
            {
                return;
            }
            if (screen.GetComponent<CareerLoadingStrip>() == null)
            {
                screen.gameObject.AddComponent<CareerLoadingStrip>();
            }
        }

        private void OnEnable()
        {
            if (!CareerSession.Active)
            {
                return;
            }

            try
            {
                Build();
            }
            catch (Exception e)
            {
                YargLogger.LogFormatWarning("Career loading strip could not be drawn: {0}", e.Message);
                Clear();
            }
        }

        private void OnDisable()
        {
            Clear();
        }

        private void Clear()
        {
            if (_strip != null)
            {
                Destroy(_strip);
                _strip = null;
            }
        }

        private void Build()
        {
            Clear();

            var save = CareerSession.Save;
            int tier = CareerSession.TierIndex;
            var song = CareerSession.Song;
            string venue = save.Tiers != null && tier >= 0 && tier < save.Tiers.Count ? save.Tiers[tier].Name : null;
            var bill = GigBill.For(venue, tier, song.Title, song.Artist, CareerSession.IsEncore);

            var root = CareerMenus.NewRect("CareerLoadingStrip", transform);
            _strip = root.gameObject;
            root.SetAsLastSibling();
            CareerMenus.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StripSize.x / 2, StripY - StripSize.y / 2),
                new Vector2(StripSize.x / 2, StripY + StripSize.y / 2));

            var paper = GarageDays.PaperSheet(root, -1f);
            GarageDays.Stretch(paper);

            // Polaroid on the left, rising a little above the paper, taped down.
            var polaroid = GarageDays.Polaroid(root, GarageDays.VenuePhoto(tier, save.Seed), bill.Venue);
            polaroid.anchorMin = polaroid.anchorMax = new Vector2(0, 0.5f);
            // Built at the dialog Polaroid's size (its insets are fixed pixels) and scaled down as a whole.
            polaroid.sizeDelta = new Vector2(360, 430);
            polaroid.localScale = Vector3.one * 0.62f;
            polaroid.anchoredPosition = new Vector2(150, 18);
            polaroid.localRotation = Quaternion.Euler(0, 0, 4f);
            var tape = GarageDays.Tape(polaroid, -8f);
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1);
            tape.anchoredPosition = new Vector2(0, -6);

            // Text column on the right.
            var column = CareerMenus.NewRect("Bill", root);
            // On an encore the column stops short of the ENCORE stamp in the bottom-right corner.
            GarageDays.Stretch(column, 300, 30, bill.Encore ? 290 : 60, 34);

            var tonight = GarageDays.Text("Tonight", column, GarageDays.TitleFont, 60, GarageDays.Ink);
            tonight.text = bill.Tonight;
            tonight.fontStyle = FontStyles.Italic | FontStyles.UpperCase;
            tonight.enableAutoSizing = true;
            tonight.fontSizeMin = 30;
            tonight.fontSizeMax = 60;
            CareerMenus.Place(tonight.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -74), Vector2.zero);

            var tierText = GarageDays.Text("Tier", column, GarageDays.HandFont, 36, GarageDays.Red);
            tierText.text = bill.Tier;
            CareerMenus.Place(tierText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -130), new Vector2(0, -80));

            var songText = GarageDays.Text("Song", column, GarageDays.TypeFont, 36, GarageDays.DarkText);
            songText.text = bill.Song;
            songText.enableAutoSizing = true;
            songText.fontSizeMin = 22;
            songText.fontSizeMax = 36;
            CareerMenus.Place(songText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -190), new Vector2(0, -136));

            if (bill.Encore)
            {
                var stamp = GarageDays.Stamp(root, "ENCORE", -8f);
                var stampRect = (RectTransform) stamp.transform.parent;
                stampRect.anchorMin = stampRect.anchorMax = new Vector2(1, 0);
                stampRect.sizeDelta = new Vector2(220, 64);
                stampRect.anchoredPosition = new Vector2(-150, 50);
            }
        }
    }
}
