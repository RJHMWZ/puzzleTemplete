using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ChristmasBlockBlast
{
	public static class BoardOutlineGeometry
	{
		[IsReadOnly]
		public struct Edge
		{
			public readonly Vector2 From;

			public readonly Vector2 To;

			public readonly Vector2 Normal;

			public Edge(Vector2 from, Vector2 to, Vector2 normal)
			{
				From = from;
				To = to;
				Normal = normal;
			}
		}

		public static float Boundary(int index, bool horizontal)
		{
			float offset = (horizontal ? 16 : 15);
			if (index <= 0)
			{
				return offset;
			}
			if (index >= 8)
			{
				return offset + 549.5f + 79f;
			}
			return offset + (float)index * 78.5f + 0.25f;
		}

		public static List<Edge> Edges(ISet<CellPosition> mask, bool tutorial = false)
		{
			List<Edge> result = new List<Edge>();
			foreach (CellPosition c2 in from c in mask
				orderby c.Y, c.X
				select c)
			{
				float left = (tutorial ? (16f + (float)c2.X * 78.5f) : Boundary(c2.X, true));
				float top = (tutorial ? (15f + (float)c2.Y * 78.5f) : Boundary(c2.Y, false));
				float right = (tutorial ? (left + 78.5f) : Boundary(c2.X + 1, true));
				float bottom = (tutorial ? (top + 78.5f) : Boundary(c2.Y + 1, false));
				if (!mask.Contains(new CellPosition(c2.X, c2.Y - 1)))
				{
					result.Add(new Edge(new Vector2(left, top), new Vector2(right, top), Vector2.down));
				}
				if (!mask.Contains(new CellPosition(c2.X + 1, c2.Y)))
				{
					result.Add(new Edge(new Vector2(right, top), new Vector2(right, bottom), Vector2.right));
				}
				if (!mask.Contains(new CellPosition(c2.X, c2.Y + 1)))
				{
					result.Add(new Edge(new Vector2(right, bottom), new Vector2(left, bottom), Vector2.up));
				}
				if (!mask.Contains(new CellPosition(c2.X - 1, c2.Y)))
				{
					result.Add(new Edge(new Vector2(left, bottom), new Vector2(left, top), Vector2.left));
				}
			}
			return result;
		}

		public static List<List<Vector2>> Loops(IReadOnlyList<Edge> edges)
		{
			List<List<Vector2>> result = new List<List<Vector2>>();
			bool[] used = new bool[edges.Count];
			for (int first = 0; first < edges.Count; first++)
			{
				if (used[first])
				{
					continue;
				}
				List<Vector2> path = new List<Vector2>();
				int index = first;
				for (int guard = 0; guard <= edges.Count; guard++)
				{
					if (used[index])
					{
						break;
					}
					Edge edge = edges[index];
					used[index] = true;
					path.Add(edge.From);
					int next = -1;
					for (int i = 0; i < edges.Count; i++)
					{
						if (!used[i] && (edges[i].From - edge.To).sqrMagnitude < 0.0001f)
						{
							next = i;
							break;
						}
					}
					if (next < 0)
					{
						if ((edge.To - path[0]).sqrMagnitude < 0.0001f && path.Count >= 3)
						{
							result.Add(path);
						}
						break;
					}
					index = next;
				}
			}
			return result;
		}

		public static List<Vector2> Offset(IReadOnlyList<Vector2> path, float amount)
		{
			List<Vector2> result = new List<Vector2>(path.Count);
			for (int i = 0; i < path.Count; i++)
			{
				Vector2 previous = path[(i + path.Count - 1) % path.Count];
				Vector2 point = path[i];
				Vector2 next = path[(i + 1) % path.Count];
				Vector2 incoming = point - previous;
				Vector2 outgoing = next - point;
				Vector2 a = point + new Vector2(incoming.y, 0f - incoming.x).normalized * amount;
				Vector2 b = point + new Vector2(outgoing.y, 0f - outgoing.x).normalized * amount;
				float cross = Cross(incoming, outgoing);
				if (Mathf.Abs(cross) < 0.0001f)
				{
					result.Add(a);
				}
				else
				{
					result.Add(a + incoming * (Cross(b - a, outgoing) / cross));
				}
			}
			return result;
		}

		public static List<Vector2> Rounded(IReadOnlyList<Vector2> path, float convexRadius, float concaveRadius, bool tutorial = false)
		{
			List<Vector2> result = new List<Vector2>();
			for (int i = 0; i < path.Count; i++)
			{
				Vector2 point = path[i];
				Vector2 incoming = point - path[(i + path.Count - 1) % path.Count];
				Vector2 outgoing = path[(i + 1) % path.Count] - point;
				float inLength = incoming.magnitude;
				float outLength = outgoing.magnitude;
				if (inLength < 0.01f || outLength < 0.01f)
				{
					continue;
				}
				incoming /= inLength;
				outgoing /= outLength;
				float cross = Cross(incoming, outgoing);
				if (Mathf.Abs(cross) < 0.0001f)
				{
					result.Add(point);
					continue;
				}
				float radius = Mathf.Min((cross > 0f) ? convexRadius : concaveRadius, inLength * (tutorial ? 0.45f : 0.5f), outLength * (tutorial ? 0.45f : 0.5f));
				if (radius < 0.01f)
				{
					result.Add(point);
					continue;
				}
				Vector2 start = point - incoming * radius;
				Vector2 end = point + outgoing * radius;
				if (tutorial)
				{
					result.Add(start);
					for (int k = 1; k <= 5; k++)
					{
						float t = (float)k / 5f;
						float q = 1f - t;
						result.Add(q * q * start + 2f * q * t * point + t * t * end);
					}
					continue;
				}
				Vector2 center = start + outgoing * radius;
				float startAngle = Mathf.Atan2(start.y - center.y, start.x - center.x);
				float angle = Mathf.DeltaAngle(startAngle * 57.29578f, Mathf.Atan2(end.y - center.y, end.x - center.x) * 57.29578f) * (MathF.PI / 180f);
				for (int j = 0; j <= 8; j++)
				{
					float a = startAngle + angle * (float)j / 8f;
					result.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
				}
			}
			return result;
		}

		private static float Cross(Vector2 a, Vector2 b)
		{
			return a.x * b.y - a.y * b.x;
		}
	}
}
