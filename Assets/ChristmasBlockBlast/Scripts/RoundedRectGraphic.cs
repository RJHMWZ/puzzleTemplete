using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
    // Native equivalent of the reference DrawRoundRectCmd, not a replacement bitmap.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoundedRectGraphic : MaskableGraphic
    {
        public float Radius = 18;
        public float BorderWidth = 2;
        public Color BorderColor = new Color(.365f, .251f, .216f);
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect rect = rectTransform.rect;
            const int segments = 12, count = (segments + 1) * 4;
            float radius = Mathf.Min(Radius, Mathf.Min(rect.width, rect.height) / 2);
            mesh.AddVert(rect.center, color, Vector2.zero);
            var points = new Vector2[count]; int index = 0;
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 center = new Vector2(corner < 2 ? rect.xMax - radius : rect.xMin + radius, corner == 0 || corner == 3 ? rect.yMax - radius : rect.yMin + radius);
                for (int step = 0; step <= segments; step++)
                {
                    float angle = (90 - corner * 90 - step * 90f / segments) * Mathf.Deg2Rad;
                    points[index++] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
            }
            for (int i = 0; i < count; i++) mesh.AddVert(points[i], color, Vector2.zero);
            for (int i = 0; i < count; i++) mesh.AddTriangle(0, 1 + i, 1 + (i + 1) % count);
            if (BorderWidth <= 0) return;
            int offset = mesh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                Vector2 point = points[i]; Vector2 inward = (rect.center - point).normalized * BorderWidth;
                mesh.AddVert(point, BorderColor, Vector2.zero); mesh.AddVert(point + inward, BorderColor, Vector2.zero);
            }
            for (int i = 0; i < count; i++)
            {
                int a = offset + 2 * i, b = offset + 2 * ((i + 1) % count);
                mesh.AddTriangle(a, b, a + 1); mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
    }
}
