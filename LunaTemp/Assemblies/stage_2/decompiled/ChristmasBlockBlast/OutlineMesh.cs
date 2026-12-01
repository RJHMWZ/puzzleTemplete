using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
	internal static class OutlineMesh
	{
		private static Vector3 UI(Vector2 p)
		{
			return new Vector3(p.x, 0f - p.y, 0f);
		}

		public static void Segment(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
		{
			Vector2 delta = to - from;
			if (!(delta.sqrMagnitude < 1E-06f) && !(color.a <= 0.0001f))
			{
				Vector2 normal = new Vector2(0f - delta.y, delta.x).normalized * width / 2f;
				int index = mesh.currentVertCount;
				mesh.AddVert(UI(from - normal), color, Vector2.zero);
				mesh.AddVert(UI(from + normal), color, Vector2.zero);
				mesh.AddVert(UI(to + normal), color, Vector2.zero);
				mesh.AddVert(UI(to - normal), color, Vector2.zero);
				mesh.AddTriangle(index, index + 1, index + 2);
				mesh.AddTriangle(index, index + 2, index + 3);
			}
		}

		public static void Stroke(VertexHelper mesh, IReadOnlyList<Vector2> path, float width, Color color)
		{
			for (int i = 0; i < path.Count; i++)
			{
				Segment(mesh, path[i], path[(i + 1) % path.Count], width, color);
			}
		}

		public static float Length(IReadOnlyList<Vector2> path)
		{
			float length = 0f;
			for (int i = 0; i < path.Count; i++)
			{
				length += Vector2.Distance(path[i], path[(i + 1) % path.Count]);
			}
			return length;
		}

		public static void Range(VertexHelper mesh, IReadOnlyList<Vector2> path, float start, float end, float width, Color color)
		{
			float distance = 0f;
			for (int i = 0; i < path.Count; i++)
			{
				Vector2 a = path[i];
				Vector2 b = path[(i + 1) % path.Count];
				float length = Vector2.Distance(a, b);
				if (length > 0.0001f && distance + length > start && distance < end)
				{
					Segment(mesh, Vector2.Lerp(a, b, Mathf.Clamp01((start - distance) / length)), Vector2.Lerp(a, b, Mathf.Clamp01((end - distance) / length)), width, color);
				}
				distance += length;
			}
		}

		public static void Square(VertexHelper mesh, Vector2 center, float size, float rotation, Color color)
		{
			float c = Mathf.Cos(rotation);
			float s = Mathf.Sin(rotation);
			int index = mesh.currentVertCount;
			Vector2[] corners = new Vector2[4]
			{
				new Vector2(-1f, -1f),
				new Vector2(1f, -1f),
				new Vector2(1f, 1f),
				new Vector2(-1f, 1f)
			};
			Vector2[] array = corners;
			foreach (Vector2 corner in array)
			{
				Vector2 p = corner * size / 2f;
				mesh.AddVert(UI(center + new Vector2(p.x * c - p.y * s, p.x * s + p.y * c)), color, Vector2.zero);
			}
			mesh.AddTriangle(index, index + 1, index + 2);
			mesh.AddTriangle(index, index + 2, index + 3);
		}
	}
}
