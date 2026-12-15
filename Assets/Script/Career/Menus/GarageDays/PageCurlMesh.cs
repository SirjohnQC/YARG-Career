using UnityEngine;
using UnityEngine.UI;
using YARG.Career.Pages;

namespace YARG.Career.Menus
{
    /// <summary>
    /// Rebuilds a full-screen RawImage as vertical strips bent by <see cref="PageCurl"/>, so the page picture
    /// curls off its spine in perspective, shaded along the bend. Set <see cref="Fold"/> and <see cref="Forward"/>.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class PageCurlMesh : BaseMeshEffect
    {
        private const int Columns = 48;

        private float _fold;
        private bool _forward = true;

        /// <summary>The right-most screen x (0..1) the page reaches; where its edge casts a shadow.</summary>
        public float Reach { get; private set; } = 1f;

        /// <summary>The left-most screen x (0..1) the page reaches.</summary>
        public float LeftReach { get; private set; }

        public void Set(float fold, bool forward)
        {
            _fold = fold;
            _forward = forward;
            UpdateReach();
            if (graphic != null)
            {
                graphic.SetVerticesDirty();
            }
        }

        private void UpdateReach()
        {
            float min = float.MaxValue;
            float max = float.MinValue;
            for (int i = 0; i <= Columns; i++)
            {
                float x = PageCurl.At(i / (float) Columns, _fold, _forward).X;
                min = Mathf.Min(min, x);
                max = Mathf.Max(max, x);
            }
            LeftReach = min;
            Reach = max;
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive())
            {
                return;
            }

            var rect = graphic.rectTransform.rect;
            var uv = graphic is RawImage raw ? raw.uvRect : new Rect(0f, 0f, 1f, 1f);
            var tint = (Color32) graphic.color;
            float midY = rect.center.y;
            float half = rect.height * 0.5f;

            vh.Clear();
            var vert = UIVertex.simpleVert;
            for (int i = 0; i <= Columns; i++)
            {
                float u = i / (float) Columns;
                var p = PageCurl.At(u, _fold, _forward);
                float x = rect.xMin + p.X * rect.width;
                byte light = (byte) Mathf.RoundToInt(Mathf.Clamp01(p.Light) * 255f);
                vert.color = new Color32(
                    (byte) (tint.r * light / 255), (byte) (tint.g * light / 255), (byte) (tint.b * light / 255), tint.a);
                float tu = uv.xMin + u * uv.width;

                vert.position = new Vector3(x, midY - half * p.Scale);
                vert.uv0 = new Vector4(tu, uv.yMin);
                vh.AddVert(vert);

                vert.position = new Vector3(x, midY + half * p.Scale);
                vert.uv0 = new Vector4(tu, uv.yMax);
                vh.AddVert(vert);
            }

            // Strips go from the spine outward so the curled lip, nearest the viewer, draws last.
            for (int i = 0; i < Columns; i++)
            {
                int c = _forward ? i : Columns - 1 - i;
                int a = c * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }
}
