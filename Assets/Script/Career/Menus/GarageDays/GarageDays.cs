using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Career.Progression;
using YARG.Core.Logging;
using YARG.Career.Story;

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
        private static TMP_FontAsset _typeFont;

        /// <summary>Condensed bold italic, for banners, labels and buttons.</summary>
        public static TMP_FontAsset TitleFont => _titleFont ??= LoadFont("BarlowCondensed-ExtraBoldItalic");

        /// <summary>Marker handwriting, for notes and captions.</summary>
        public static TMP_FontAsset HandFont => _handFont ??= LoadFont("PermanentMarker-Regular");

        /// <summary>Typewriter face, for long reads (story beats, messages).</summary>
        public static TMP_FontAsset TypeFont => _typeFont ??= LoadFont("SpecialElite-Regular");

        /// <summary>
        /// The photo for a tier (0-based index), or null if there's none. When versions exist
        /// (Venues/venue_&lt;n&gt;_a, _b, ...) the band's seed picks one, the same every time for that band;
        /// otherwise the plain Venues/venue_&lt;n&gt;.
        /// </summary>
        public static Sprite VenuePhoto(int tierIndex, int seed)
        {
            if (tierIndex < 0)
            {
                return null;
            }
            var versions = VenueVersions(tierIndex + 1);
            int pick = VenueVariants.Pick(seed, tierIndex, versions.Count);
            return pick >= 0 ? versions[pick] : LoadSprite("Venues/venue_" + (tierIndex + 1));
        }

        /// <summary>The manager's face for a mood (Manager/manager_&lt;mood&gt;), or null if it's missing.</summary>
        public static Sprite ManagerPhoto(ManagerMood mood)
        {
            return LoadSprite("Manager/" + ManagerMoods.SpriteName(mood));
        }

        private static Dictionary<int, List<Sprite>> _venueVersions;

        /// <summary>A venue's photo versions (1-based venue), in letter order.</summary>
        private static List<Sprite> VenueVersions(int venue)
        {
            if (_venueVersions == null)
            {
                _venueVersions = new Dictionary<int, List<Sprite>>();
                var found = new List<(int Venue, char Letter, Sprite Sprite)>();
                foreach (var sprite in Resources.LoadAll<Sprite>(Root + "Venues"))
                {
                    if (VenueVariants.TryParse(sprite.name, out int v, out char letter))
                    {
                        found.Add((v, letter, sprite));
                    }
                }
                found.Sort((a, b) => a.Venue != b.Venue ? a.Venue.CompareTo(b.Venue) : a.Letter.CompareTo(b.Letter));
                foreach (var (v, _, sprite) in found)
                {
                    if (!_venueVersions.TryGetValue(v, out var list))
                    {
                        _venueVersions[v] = list = new List<Sprite>();
                    }
                    list.Add(sprite);
                }
            }
            return _venueVersions.TryGetValue(venue, out var versions) ? versions : NoVersions;
        }

        private static readonly List<Sprite> NoVersions = new();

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

            var picture = CareerMenus.NewImage("Photo", root, photo != null ? Color.white : Charcoal);
            picture.sprite = photo;
            picture.preserveAspect = photo != null;
            // Square photo with the classic wide bottom margin.
            CareerMenus.Place(picture.rectTransform, Vector2.zero, Vector2.one, new Vector2(28, 140), new Vector2(-28, -28));
            if (photo == null)
            {
                // No photo yet: an undeveloped frame with the place's name scrawled on it.
                var grain = Img("Grain", picture.transform, "grain", new Color(Paper.r, Paper.g, Paper.b, 0.18f),
                    Color.clear, Image.Type.Tiled);
                Stretch(grain.rectTransform);
                var scrawl = Text("Scrawl", picture.transform, HandFont, 64, new Color(Paper.r, Paper.g, Paper.b, 0.8f));
                scrawl.text = caption;
                scrawl.alignment = TextAlignmentOptions.Center;
                scrawl.textWrappingMode = TextWrappingModes.Normal;
                scrawl.enableAutoSizing = true;
                scrawl.fontSizeMin = 24;
                scrawl.fontSizeMax = 64;
                scrawl.rectTransform.localRotation = Quaternion.Euler(0, 0, -6f);
                Stretch(scrawl.rectTransform, 24, 24, 24, 24);
            }

            var text = Text("Caption", root, HandFont, 40, DarkText);
            text.text = caption;
            text.enableAutoSizing = true;
            text.fontSizeMin = 22;
            text.fontSizeMax = 40;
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

        /// <summary>A map sheet: road-map paper, soft shadow, torn top edge, tape on both top corners.</summary>
        public static RectTransform MapSheet(Transform parent, float tiltDegrees)
        {
            var root = CareerMenus.NewRect("MapSheet", parent);
            root.localRotation = Quaternion.Euler(0, 0, tiltDegrees);

            var shadow = CareerMenus.NewImage("Shadow", root, new Color(0, 0, 0, 0.45f));
            Stretch(shadow.rectTransform, 10, -14, -10, 14);
            var sheet = Img("Sheet", root, "map_paper", Color.white, Paper, Image.Type.Tiled);
            Stretch(sheet.rectTransform);
            var wash = Img("Halftone", root, "halftone", new Color(Brown.r, Brown.g, Brown.b, 0.05f),
                Color.clear, Image.Type.Tiled);
            Stretch(wash.rectTransform);
            var edge = Img("TornEdge", root, "paper_torn_edge", Color.white, Color.clear);
            CareerMenus.Place(edge.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -6), new Vector2(0, 30));

            // Bottom-left, not top-left: a top-left tape would cover the "CAREER MODE" label above the map.
            Corner(Tape(root, 38f), new Vector2(0, 0), new Vector2(40, 10));
            Corner(Tape(root, 36f), new Vector2(1, 1), new Vector2(-40, -10));
            return root;
        }

        private static void Corner(RectTransform rect, Vector2 anchor, Vector2 offset)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
        }

        /// <summary>
        /// A row of <paramref name="max"/> hand-inked stars, the first <paramref name="count"/> filled red,
        /// the rest faint. Each star is <paramref name="size"/> px; the root is sized to fit.
        /// </summary>
        public static RectTransform Stars(Transform parent, int count, int max, float size)
        {
            var root = CareerMenus.NewRect("Stars", parent);
            float step = size * 1.08f;
            root.sizeDelta = new Vector2(Mathf.Max(1, max) * step, size);
            var faint = new Color(Brown.r, Brown.g, Brown.b, 0.35f);
            for (int i = 0; i < max; i++)
            {
                bool lit = i < count;
                var star = Img("Star", root, "star", lit ? Red : faint, lit ? Red : faint);
                var rect = star.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f);
                rect.sizeDelta = new Vector2(size, size);
                rect.anchoredPosition = new Vector2(i * step + size / 2f, 0);
                rect.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? -1 : 1) * 4f);
            }
            return root;
        }

        /// <summary>A sticky note with handwritten text (top-left, wraps, shrinks to fit). Place the root.</summary>
        public static RectTransform StickyNote(Transform parent, float tiltDegrees, out TextMeshProUGUI text)
        {
            var root = CareerMenus.NewRect("StickyNote", parent);
            root.localRotation = Quaternion.Euler(0, 0, tiltDegrees);
            var shadow = CareerMenus.NewImage("Shadow", root, new Color(0, 0, 0, 0.35f));
            Stretch(shadow.rectTransform, 6, -8, -6, 8);
            var note = Img("Note", root, "sticky_note", Color.white, new Color32(0xE3, 0xD3, 0x92, 0xFF));
            Stretch(note.rectTransform);

            text = Text("Text", root, HandFont, 28, DarkText);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18;
            text.fontSizeMax = 30;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.lineSpacing = -10;
            Stretch(text.rectTransform, 26, 22, 26, 26);
            return root;
        }

        /// <summary>
        /// A red rubber stamp (LOCKED, DAMAGED…): condensed text in a rough red frame, slightly faded.
        /// Returns the text; its parent is the stamp, which the caller sizes and places.
        /// </summary>
        public static TextMeshProUGUI Stamp(Transform parent, string label, float tiltDegrees)
        {
            var root = CareerMenus.NewRect("Stamp", parent);
            root.localRotation = Quaternion.Euler(0, 0, tiltDegrees);
            var ink = new Color(Red.r, Red.g, Red.b, 0.85f);
            var frame = Img("Frame", root, "scribble_outline", ink, Color.clear, Image.Type.Sliced);
            Stretch(frame.rectTransform, -6, -6, -6, -6);
            var text = Text("Text", root, TitleFont, 30, ink);
            text.text = label;
            text.fontStyle = FontStyles.Italic | FontStyles.UpperCase;
            text.characterSpacing = 6;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 12;
            text.fontSizeMax = 40;
            Stretch(text.rectTransform, 10, 2, 10, 2);
            return text;
        }

        /// <summary>A handwritten red "you are here" mark: a scribbled ring with an ✕ beside it.</summary>
        public static RectTransform YouAreHere(Transform parent)
        {
            var root = CareerMenus.NewRect("YouAreHere", parent);
            // Text only: the red circle is the selection mark, so a second ring here would read as selected.
            var mark = Hand(root, "x  you are here", 30, Red);
            mark.alignment = TextAlignmentOptions.Left;
            mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(1, 0);
            mark.rectTransform.pivot = new Vector2(0, 0.5f);
            mark.rectTransform.sizeDelta = new Vector2(260, 44);
            mark.rectTransform.anchoredPosition = new Vector2(10, 10);
            mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 8f);
            return root;
        }
    }
}
