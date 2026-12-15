using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The "Garage Days" career theme: palette, assets and factories for its decorative pieces
    /// (paper, tape, Polaroid, banners, labels). Assets live in Resources/Career/GarageDays; when one is
    /// missing the pieces fall back to flat palette colours and YARG's font, so a menu never fails to build.
    /// Decorations never take raycasts.
    /// </summary>
    public static class GarageDays
    {
        public static readonly Color Charcoal = new Color32(0x23, 0x22, 0x1E, 0xFF);
        public static readonly Color Paper = new Color32(0xDC, 0xD3, 0xB8, 0xFF);
        public static readonly Color Red = new Color32(0xA1, 0x3B, 0x30, 0xFF);
        public static readonly Color Brown = new Color32(0x87, 0x73, 0x5B, 0xFF);
        public static readonly Color Olive = new Color32(0x77, 0x7E, 0x6A, 0xFF);
        public static readonly Color DarkText = new Color32(0x29, 0x27, 0x22, 0xFF);
        public static readonly Color Input = new Color32(0xBF, 0xB4, 0x9B, 0xFF);
        public static readonly Color PhotoWhite = new Color32(0xF2, 0xEE, 0xE3, 0xFF);
        public static readonly Color Ink = new Color32(0x14, 0x13, 0x11, 0xFF);

        private const string Root = "Career/GarageDays/";

        private static readonly Dictionary<string, Sprite> Sprites = new();
        private static readonly HashSet<string> Missing = new();
        private static TMP_FontAsset _titleFont;
        private static TMP_FontAsset _handFont;

        /// <summary>Condensed bold italic, for banners, labels and buttons.</summary>
        public static TMP_FontAsset TitleFont => _titleFont ??= LoadFont("BarlowCondensed-ExtraBoldItalic");

        /// <summary>Marker handwriting, for notes and captions.</summary>
        public static TMP_FontAsset HandFont => _handFont ??= LoadFont("PermanentMarker-Regular");

        /// <summary>A sprite from the theme folder, or null (logged once) if it's missing.</summary>
        public static Sprite LoadSprite(string name)
        {
            if (Sprites.TryGetValue(name, out var sprite))
            {
                return sprite;
            }
            sprite = Resources.Load<Sprite>(Root + name);
            if (sprite == null)
            {
                WarnMissing(name);
            }
            Sprites[name] = sprite;
            return sprite;
        }

        /// <summary>A texture from the theme folder (for RawImage tiling), or null if it's missing.</summary>
        public static Texture2D LoadTexture(string name)
        {
            var sprite = LoadSprite(name);
            return sprite != null ? sprite.texture : null;
        }

        private static TMP_FontAsset LoadFont(string file)
        {
            TMP_FontAsset asset = null;
            var font = Resources.Load<Font>(Root + "Fonts/" + file);
            if (font != null)
            {
                asset = TMP_FontAsset.CreateFontAsset(font);
            }
            if (asset == null)
            {
                WarnMissing("Fonts/" + file);
                return CareerMenus.Font;
            }
            asset.name = file;
            if (CareerMenus.Font != null)
            {
                // Glyphs the theme font lacks (accents, symbols) come from YARG's font.
                asset.fallbackFontAssetTable = new List<TMP_FontAsset> { CareerMenus.Font };
            }
            return asset;
        }

        private static void WarnMissing(string name)
        {
            if (Missing.Add(name))
            {
                YargLogger.LogWarning($"Career: Garage Days asset '{name}' not found; using a flat fallback");
            }
        }

        // ---- Generic pieces ----

        /// <summary>An image, tiled when the sprite is a tileable texture. Never a raycast target.</summary>
        public static Image Img(string name, Transform parent, string sprite, Color tint, Color fallback,
            Image.Type type = Image.Type.Simple)
        {
            var image = CareerMenus.NewImage(name, parent, tint);
            var s = sprite != null ? LoadSprite(sprite) : null;
            if (s != null)
            {
                image.sprite = s;
                image.type = type;
            }
            else
            {
                image.color = fallback;
            }
            return image;
        }

        /// <summary>A text in one of the theme fonts. Never a raycast target.</summary>
        public static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, float size, Color color)
        {
            var text = CareerMenus.NewText(name, parent, size);
            if (font != null)
            {
                text.font = font;
            }
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        public static void Stretch(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            CareerMenus.Place(rect, Vector2.zero, Vector2.one, new Vector2(left, bottom), new Vector2(-right, -top));
        }

        /// <summary>Places a rect by its top-left corner and size, in a 1920×1080 parent (y grows downward).</summary>
        public static void At(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x + width / 2f, -(y + height / 2f));
        }

        // ---- Decorations ----

        /// <summary>
        /// A sheet of paper: soft shadow, grain texture, halftone wash and a torn top edge. Place it with
        /// <see cref="At"/>; put interactive content in a separate, unrotated rect on top.
        /// </summary>
        public static RectTransform PaperSheet(Transform parent, float tiltDegrees)
        {
            var root = CareerMenus.NewRect("Paper", parent);
            root.localRotation = Quaternion.Euler(0, 0, tiltDegrees);

            var shadow = CareerMenus.NewImage("Shadow", root, new Color(0, 0, 0, 0.45f));
            Stretch(shadow.rectTransform, 10, -14, -10, 14);

            var sheet = Img("Sheet", root, "paper", Color.white, Paper, Image.Type.Tiled);
            Stretch(sheet.rectTransform);

            var wash = Img("Halftone", root, "halftone", new Color(Brown.r, Brown.g, Brown.b, 0.07f),
                Color.clear, Image.Type.Tiled);
            Stretch(wash.rectTransform);

            var edge = Img("TornEdge", root, "paper_torn_edge", Color.white, Color.clear);
            CareerMenus.Place(edge.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -6), new Vector2(0, 30));
            return root;
        }

        /// <summary>A strip of masking tape, 170×60, centred on its parent position.</summary>
        public static RectTransform Tape(Transform parent, float tiltDegrees)
        {
            var tape = Img("Tape", parent, "tape", Color.white, new Color(0.92f, 0.85f, 0.64f, 0.85f));
            tape.rectTransform.sizeDelta = new Vector2(170, 60);
            tape.rectTransform.localRotation = Quaternion.Euler(0, 0, tiltDegrees);
            return tape.rectTransform;
        }

        /// <summary>An instant photo: white frame, square photo, handwritten caption under it.</summary>
        public static RectTransform Polaroid(Transform parent, Sprite photo, string caption)
        {
            var root = CareerMenus.NewRect("Polaroid", parent);

            var shadow = CareerMenus.NewImage("Shadow", root, new Color(0, 0, 0, 0.5f));
            Stretch(shadow.rectTransform, 12, -16, -12, 16);

            var frame = CareerMenus.NewImage("Frame", root, PhotoWhite);
            Stretch(frame.rectTransform);
            var frameGrain = Img("Grain", frame.transform, "paper", new Color(1, 1, 1, 0.35f), Color.clear, Image.Type.Tiled);
            Stretch(frameGrain.rectTransform);

            var picture = CareerMenus.NewImage("Photo", root, photo != null ? Color.white : Olive);
            picture.sprite = photo;
            picture.preserveAspect = true;
            // Square photo with the classic wide bottom margin.
            CareerMenus.Place(picture.rectTransform, Vector2.zero, Vector2.one, new Vector2(28, 140), new Vector2(-28, -28));

            var text = Text("Caption", root, HandFont, 40, DarkText);
            text.text = caption;
            text.alignment = TextAlignmentOptions.Center;
            CareerMenus.Place(text.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(28, 24), new Vector2(-28, 130));
            return root;
        }

        /// <summary>A rough black banner with big condensed italic text. Returns the text; its parent is the banner.</summary>
        public static TextMeshProUGUI TitleBanner(Transform parent, string title)
        {
            var banner = CareerMenus.NewImage("TitleBanner", parent, Ink);
            var grain = Img("Grain", banner.transform, "grain", new Color(Paper.r, Paper.g, Paper.b, 0.35f),
                Color.clear, Image.Type.Tiled);
            Stretch(grain.rectTransform);

            var text = Text("Title", banner.transform, TitleFont, 84, Paper);
            text.text = title;
            text.fontStyle = FontStyles.Italic;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(text.rectTransform, 28, 0, 20, 0);
            return text;
        }

        /// <summary>Small uppercase label with wide letter spacing.</summary>
        public static TextMeshProUGUI SectionLabel(Transform parent, string label)
        {
            var text = Text("Label", parent, TitleFont, 26, Brown);
            text.text = label;
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = 12;
            text.alignment = TextAlignmentOptions.BottomLeft;
            return text;
        }

        /// <summary>Handwritten text.</summary>
        public static TextMeshProUGUI Hand(Transform parent, string content, float size, Color color)
        {
            var text = Text("Hand", parent, HandFont, size, color);
            text.text = content;
            return text;
        }

        /// <summary>
        /// A hand-inked progress bar: a pencil line with a red fill. Returns the root (hidden by default);
        /// <paramref name="fill"/> is the rect whose anchorMax.x is the progress.
        /// </summary>
        public static RectTransform InkProgress(Transform parent, out RectTransform fill)
        {
            var root = CareerMenus.NewImage("InkProgress", parent, new Color(DarkText.r, DarkText.g, DarkText.b, 0.25f));
            var ink = Img("Fill", root.transform, "underline", Red, Red, Image.Type.Simple);
            fill = ink.rectTransform;
            CareerMenus.Place(fill, Vector2.zero, new Vector2(0, 1), new Vector2(0, -6), new Vector2(0, 6));
            root.gameObject.SetActive(false);
            return root.rectTransform;
        }
    }
}
