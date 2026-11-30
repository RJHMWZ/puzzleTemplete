using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ClearHintGraphic : MaskableGraphic
    {
        private sealed class Particle
        {
            public Vector2 Start, Velocity;
            public float Born, Lifetime, Size, Alpha, Rotation;
            public Color Color;
        }
        private List<BoardOutlineGeometry.Edge> edges = new List<BoardOutlineGeometry.Edge>();
        private List<List<Vector2>> loops = new List<List<Vector2>>();
        private readonly List<Particle> particles = new List<Particle>();
        private string key;
        private float started;
        public int LoopCount => loops.Count;
        public int ParticleCount => particles.Count;
        public void SetLines(LineClearResult lines)
        {
            string next = string.Join(",", lines.Rows) + "|" + string.Join(",", lines.Columns);
            if (key == next) return;
            key = next; edges = BoardOutlineGeometry.Edges(lines.Cells); loops = BoardOutlineGeometry.Loops(edges);
            started = Time.unscaledTime; particles.Clear();
            if (edges.Count > 0) for (int i = 0; i < 36; i++) { var p = new Particle(); ResetParticle(p, started - Random.value * .76f); particles.Add(p); }
            gameObject.SetActive(edges.Count > 0); SetVerticesDirty();
        }
        public void Clear()
        {
            key = null; edges.Clear(); loops.Clear(); particles.Clear(); gameObject.SetActive(false);
        }
        private void ResetParticle(Particle p, float born)
        {
            var edge = edges[Random.Range(0, edges.Count)]; Vector2 delta = edge.To - edge.From, tangent = delta.normalized;
            float speed = Random.Range(14f, 42f);
            p.Start = edge.From + delta * Random.value + tangent * Random.Range(-2f, 2f) + edge.Normal * 2;
            p.Velocity = edge.Normal * speed + tangent * (Random.Range(-.5f, .5f) * speed * .45f);
            p.Born = born; p.Lifetime = .76f * Random.Range(.65f, 1.2f); p.Size = Random.Range(2f, 5f);
            p.Alpha = Random.Range(.38f, .9f); p.Rotation = Random.value * 360;
            Color[] colors = { Color.white, new Color(1, .82f, .92f), new Color(1, .714f, .867f) }; p.Color = colors[Random.Range(0, colors.Length)];
        }
        private void Update()
        {
            if (edges.Count == 0) return;
            foreach (var p in particles) if (Time.unscaledTime - p.Born >= p.Lifetime) ResetParticle(p, Time.unscaledTime);
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); float elapsed = Time.unscaledTime - started;
            float breath = .675f + .325f * Mathf.Cos(elapsed * Mathf.PI / .7f);
            float phase = Mathf.Repeat(elapsed, .85f) / .85f;
            float outset = 18 * (1 - (1 - phase) * (1 - phase)), pulse = .72f * (1 - phase) * (1 - phase) * breath;
            foreach (var loop in loops)
            {
                var main = BoardOutlineGeometry.Rounded(BoardOutlineGeometry.Offset(loop, 2), 8.5f, 4.5f);
                // The source uses a pink 4px glow stroke plus white 2px stroke.
                OutlineMesh.Stroke(mesh, main, 4, new Color(1, .82f, .92f, breath));
                OutlineMesh.Stroke(mesh, main, 2, new Color(1, 1, 1, breath));
                var halo = BoardOutlineGeometry.Rounded(BoardOutlineGeometry.Offset(loop, outset), 6.5f + outset, Mathf.Max(6.5f - outset, 0));
                OutlineMesh.Stroke(mesh, halo, 6, new Color(1, .82f, .92f, pulse));
                OutlineMesh.Stroke(mesh, halo, 2, new Color(1, 1, 1, pulse));
            }
            foreach (var p in particles)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - p.Born) / p.Lifetime); var color = p.Color; color.a = p.Alpha * (1 - t) * (1 - t) * breath;
                OutlineMesh.Square(mesh, p.Start + p.Velocity * t, p.Size * (.8f + .7f * t), (p.Rotation + 130 * t) * Mathf.Deg2Rad, color);
            }
        }
    }
}
