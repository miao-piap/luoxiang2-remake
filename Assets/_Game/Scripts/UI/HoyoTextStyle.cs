using UnityEngine;
using UnityEngine.UI;

namespace Luo2.UI
{
    /// <summary>
    /// Zero-allocation vertical metallic/pearl vertex color gradient for uGUI Text (HoYoverse typography feel).
    /// Applies cleanly per glyph quad (or per whole block) so multi-line text keeps consistent top-to-bottom sheen.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public sealed class HoyoTextStyle : BaseMeshEffect
    {
        public Color topColor = Color.white;
        public Color bottomColor = new Color(0.90f, 0.84f, 0.70f, 1f);
        public bool perGlyphGradient = true;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0)
                return;

            int count = vh.currentVertCount;
            UIVertex v0 = default, v1 = default, v2 = default, v3 = default;

            if (perGlyphGradient && count % 4 == 0)
            {
                for (int i = 0; i < count; i += 4)
                {
                    vh.PopulateUIVertex(ref v0, i);
                    vh.PopulateUIVertex(ref v1, i + 1);
                    vh.PopulateUIVertex(ref v2, i + 2);
                    vh.PopulateUIVertex(ref v3, i + 3);

                    float minY = Mathf.Min(Mathf.Min(v0.position.y, v1.position.y), Mathf.Min(v2.position.y, v3.position.y));
                    float maxY = Mathf.Max(Mathf.Max(v0.position.y, v1.position.y), Mathf.Max(v2.position.y, v3.position.y));
                    float span = Mathf.Max(0.001f, maxY - minY);

                    ApplyQuadVert(vh, i, v0, minY, span);
                    ApplyQuadVert(vh, i + 1, v1, minY, span);
                    ApplyQuadVert(vh, i + 2, v2, minY, span);
                    ApplyQuadVert(vh, i + 3, v3, minY, span);
                }
                return;
            }

            float overallMinY = float.MaxValue;
            float overallMaxY = float.MinValue;
            UIVertex vt = default;
            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref vt, i);
                if (vt.position.y < overallMinY) overallMinY = vt.position.y;
                if (vt.position.y > overallMaxY) overallMaxY = vt.position.y;
            }
            float overallSpan = Mathf.Max(0.001f, overallMaxY - overallMinY);
            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref vt, i);
                ApplyQuadVert(vh, i, vt, overallMinY, overallSpan);
            }
        }

        private void ApplyQuadVert(VertexHelper vh, int index, UIVertex v, float minY, float span)
        {
            float t = Mathf.Clamp01((v.position.y - minY) / span);
            Color grad = Color.Lerp(bottomColor, topColor, t);
            Color32 orig = v.color;
            v.color = new Color32(
                (byte)Mathf.RoundToInt(orig.r * grad.r),
                (byte)Mathf.RoundToInt(orig.g * grad.g),
                (byte)Mathf.RoundToInt(orig.b * grad.b),
                (byte)Mathf.RoundToInt(orig.a * grad.a));
            vh.SetUIVertex(v, index);
        }
    }
}
