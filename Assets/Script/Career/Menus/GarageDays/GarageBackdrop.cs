using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YARG.Career.Menus
{
    /// <summary>
    /// The Garage Days screen background: charcoal with photocopy grain and halftone, YARG branding
    /// top-left and a chapter tag top-right. The grain drifts very slowly. Purely decorative.
    /// </summary>
    public class GarageBackdrop : MonoBehaviour
    {
        private const float DriftPerSecond = 0.008f;

        private RawImage _grain;

        /// <summary>The chapter tag, top-right (tab pages set it and place their counter beside it).</summary>
        public TextMeshProUGUI Chapter { get; private set; }

        public static GarageBackdrop Create(Transform parent, string chapter)
        {
            var rect = CareerMenus.NewRect("Backdrop", parent);
            GarageDays.Stretch(rect);
            rect.SetAsFirstSibling();
            var backdrop = rect.gameObject.AddComponent<GarageBackdrop>();

            var fill = CareerMenus.NewImage("Charcoal", rect, GarageDays.Charcoal);
            GarageDays.Stretch(fill.rectTransform);

            backdrop._grain = Tiled("Grain", rect, "grain", new Color(GarageDays.Paper.r, GarageDays.Paper.g,
                GarageDays.Paper.b, 0.10f), 256);
            Tiled("Halftone", rect, "halftone", new Color(1, 1, 1, 0.025f), 256);

            // Branding.
            var yarg = GarageDays.Text("Brand", rect, GarageDays.TitleFont, 72, GarageDays.Paper);
            yarg.text = "YARG";
            yarg.fontStyle = FontStyles.Italic;
            GarageDays.At(yarg.rectTransform, 60, 22, 400, 80);

            var mode = GarageDays.SectionLabel(rect, "CAREER MODE");
            mode.color = GarageDays.Red;
            mode.alignment = TextAlignmentOptions.TopLeft;
            GarageDays.At(mode.rectTransform, 64, 100, 400, 34);

            // Chapter tag, e.g. "01 / THE BEGINNING" (rich text allowed).
            var tag = GarageDays.Text("Chapter", rect, GarageDays.TitleFont, 40, GarageDays.Paper);
            backdrop.Chapter = tag;
            tag.text = chapter;
            tag.fontStyle = FontStyles.Italic;
            tag.characterSpacing = 6;
            tag.alignment = TextAlignmentOptions.TopRight;
            tag.rectTransform.anchorMin = new Vector2(1, 1);
            tag.rectTransform.anchorMax = new Vector2(1, 1);
            tag.rectTransform.pivot = new Vector2(1, 1);
            tag.rectTransform.sizeDelta = new Vector2(700, 56);
            tag.rectTransform.anchoredPosition = new Vector2(-60, -34);

            var rule = GarageDays.Img("Rule", tag.transform, "underline", GarageDays.Red, GarageDays.Red);
            CareerMenus.Place(rule.rectTransform, new Vector2(0.45f, 0), new Vector2(1, 0), new Vector2(0, -18), new Vector2(0, 0));
            return backdrop;
        }

        private static RawImage Tiled(string name, Transform parent, string texture, Color tint, float tilePixels)
        {
            var rect = CareerMenus.NewRect(name, parent);
            GarageDays.Stretch(rect);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var tex = GarageDays.LoadTexture(texture);
            if (tex == null)
            {
                image.enabled = false;
                return image;
            }
            image.texture = tex;
            image.color = tint;
            image.uvRect = new Rect(0, 0, 1920f / tilePixels, 1080f / tilePixels);
            return image;
        }

        private void Update()
        {
            if (_grain == null || !_grain.enabled)
            {
                return;
            }
            var uv = _grain.uvRect;
            uv.x = (uv.x + DriftPerSecond * Time.unscaledDeltaTime) % 1f;
            uv.y = (uv.y + DriftPerSecond * 0.6f * Time.unscaledDeltaTime) % 1f;
            _grain.uvRect = uv;
        }
    }
}
