using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
	[RequireComponent(typeof(CanvasRenderer))]
	public sealed class ClearHintGraphic : MaskableGraphic
	{
		private sealed class Particle
		{
			public Vector2 Start;

			public Vector2 Velocity;

			public float Born;

			public float Lifetime;

			public float Size;

			public float Alpha;

			public float Rotation;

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
			if (key == next)
			{
				return;
			}
			key = next;
			edges = BoardOutlineGeometry.Edges(lines.Cells);
			loops = BoardOutlineGeometry.Loops(edges);
			started = Time.unscaledTime;
			particles.Clear();
			if (edges.Count > 0)
			{
				for (int i = 0; i < 36; i++)
				{
					Particle p = new Particle();
					ResetParticle(p, started - UnityEngine.Random.value * 0.76f);
					particles.Add(p);
				}
			}
			base.gameObject.SetActive(edges.Count > 0);
			SetVerticesDirty();
		}

		public void Clear()
		{
			key = null;
			edges.Clear();
			loops.Clear();
			particles.Clear();
			base.gameObject.SetActive(false);
		}

		private void ResetParticle(Particle p, float born)
		{
			BoardOutlineGeometry.Edge edge = edges[UnityEngine.Random.Range(0, edges.Count)];
			Vector2 delta = edge.To - edge.From;
			Vector2 tangent = delta.normalized;
			float speed = UnityEngine.Random.Range(14f, 42f);
			p.Start = edge.From + delta * UnityEngine.Random.value + tangent * UnityEngine.Random.Range(-2f, 2f) + edge.Normal * 2f;
			p.Velocity = edge.Normal * speed + tangent * (UnityEngine.Random.Range(-0.5f, 0.5f) * speed * 0.45f);
			p.Born = born;
			p.Lifetime = 0.76f * UnityEngine.Random.Range(0.65f, 1.2f);
			p.Size = UnityEngine.Random.Range(2f, 5f);
			p.Alpha = UnityEngine.Random.Range(0.38f, 0.9f);
			p.Rotation = UnityEngine.Random.value * 360f;
			Color[] colors = new Color[3]
			{
				Color.white,
				new Color(1f, 0.82f, 0.92f),
				new Color(1f, 0.714f, 0.867f)
			};
			p.Color = colors[UnityEngine.Random.Range(0, colors.Length)];
		}

		private void Update()
		{
			if (edges.Count == 0)
			{
				return;
			}
			foreach (Particle p in particles)
			{
				if (Time.unscaledTime - p.Born >= p.Lifetime)
				{
					ResetParticle(p, Time.unscaledTime);
				}
			}
			SetVerticesDirty();
		}

		protected override void OnPopulateMesh(VertexHelper mesh)
		{
			mesh.Clear();
			float elapsed = Time.unscaledTime - started;
			float breath = 0.675f + 0.325f * Mathf.Cos(elapsed * 3.14159265f / 0.7f);
			float phase = Mathf.Repeat(elapsed, 0.85f) / 0.85f;
			float outset = 18f * (1f - (1f - phase) * (1f - phase));
			float pulse = 0.72f * (1f - phase) * (1f - phase) * breath;
			foreach (List<Vector2> loop in loops)
			{
				List<Vector2> main = BoardOutlineGeometry.Rounded(BoardOutlineGeometry.Offset(loop, 2f), 8.5f, 4.5f);
				OutlineMesh.Stroke(mesh, main, 4f, new Color(1f, 0.82f, 0.92f, breath));
				OutlineMesh.Stroke(mesh, main, 2f, new Color(1f, 1f, 1f, breath));
				List<Vector2> halo = BoardOutlineGeometry.Rounded(BoardOutlineGeometry.Offset(loop, outset), 6.5f + outset, Mathf.Max(6.5f - outset, 0f));
				OutlineMesh.Stroke(mesh, halo, 6f, new Color(1f, 0.82f, 0.92f, pulse));
				OutlineMesh.Stroke(mesh, halo, 2f, new Color(1f, 1f, 1f, pulse));
			}
			foreach (Particle p in particles)
			{
				float t = Mathf.Clamp01((Time.unscaledTime - p.Born) / p.Lifetime);
				Color color = p.Color;
				color.a = p.Alpha * (1f - t) * (1f - t) * breath;
				OutlineMesh.Square(mesh, p.Start + p.Velocity * t, p.Size * (0.8f + 0.7f * t), (p.Rotation + 130f * t) * (3.14159265f / 180f), color);
			}
		}
	}
}
