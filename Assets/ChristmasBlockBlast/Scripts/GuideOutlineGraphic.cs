using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GuideOutlineGraphic : MaskableGraphic
    {
        private readonly List<List<Vector2>> paths = new List<List<Vector2>>();
        public int LoopCount => paths.Count;
        public void SetCells(IEnumerable<CellPosition> cells)
        {
            paths.Clear();
            foreach (var loop in BoardOutlineGeometry.Loops(BoardOutlineGeometry.Edges(new HashSet<CellPosition>(cells), true)))
                paths.Add(BoardOutlineGeometry.Rounded(loop, 14, 14, true));
            SetVerticesDirty();
        }
        private void Update() { if (paths.Count > 0) SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var path in paths)
            {
                float length = OutlineMesh.Length(path); if (length <= 0) continue;
                OutlineMesh.Stroke(mesh, path, 5, Color.black);
                float period = length / Mathf.Max(1, Mathf.RoundToInt(length / 24)); float dash = period / 2;
                float offset = Mathf.Repeat(Time.unscaledTime * 60 + dash, period) - period;
                for (float start = offset; start < length; start += period)
                {
                    float end = start + dash;
                    if (start < 0) { OutlineMesh.Range(mesh, path, length + start, length, 5, Color.white); if (end > 0) OutlineMesh.Range(mesh, path, 0, end, 5, Color.white); }
                    else if (end > length) { OutlineMesh.Range(mesh, path, start, length, 5, Color.white); OutlineMesh.Range(mesh, path, 0, end - length, 5, Color.white); }
                    else OutlineMesh.Range(mesh, path, start, end, 5, Color.white);
                }
            }
        }
    }
}
