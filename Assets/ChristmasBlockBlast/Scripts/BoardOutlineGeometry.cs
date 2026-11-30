using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ChristmasBlockBlast
{
    // Port of reference ce.createOutlineEdges/Loops/OffsetLoop/RoundedLoop and
    // se.buildRoundedPath. Geometry uses the HTML's top-left, positive-down space.
    public static class BoardOutlineGeometry
    {
        public readonly struct Edge
        {
            public readonly Vector2 From, To, Normal;
            public Edge(Vector2 from, Vector2 to, Vector2 normal) { From = from; To = to; Normal = normal; }
        }
        public static float Boundary(int index, bool horizontal)
        {
            float offset = horizontal ? 16 : 15;
            if (index <= 0) return offset;
            if (index >= 8) return offset + 7 * 78.5f + 79;
            return offset + index * 78.5f + .25f;
        }
        public static List<Edge> Edges(ISet<CellPosition> mask, bool tutorial = false)
        {
            var result = new List<Edge>();
            foreach (var c in mask.OrderBy(c => c.Y).ThenBy(c => c.X))
            {
                float left = tutorial ? 16 + c.X * 78.5f : Boundary(c.X, true);
                float top = tutorial ? 15 + c.Y * 78.5f : Boundary(c.Y, false);
                float right = tutorial ? left + 78.5f : Boundary(c.X + 1, true);
                float bottom = tutorial ? top + 78.5f : Boundary(c.Y + 1, false);
                if (!mask.Contains(new CellPosition(c.X, c.Y - 1))) result.Add(new Edge(new Vector2(left, top), new Vector2(right, top), Vector2.down));
                if (!mask.Contains(new CellPosition(c.X + 1, c.Y))) result.Add(new Edge(new Vector2(right, top), new Vector2(right, bottom), Vector2.right));
                if (!mask.Contains(new CellPosition(c.X, c.Y + 1))) result.Add(new Edge(new Vector2(right, bottom), new Vector2(left, bottom), Vector2.up));
                if (!mask.Contains(new CellPosition(c.X - 1, c.Y))) result.Add(new Edge(new Vector2(left, bottom), new Vector2(left, top), Vector2.left));
            }
            return result;
        }
        public static List<List<Vector2>> Loops(IReadOnlyList<Edge> edges)
        {
            var result = new List<List<Vector2>>(); var used = new bool[edges.Count];
            for (int first = 0; first < edges.Count; first++)
            {
                if (used[first]) continue;
                var path = new List<Vector2>(); int index = first;
                for (int guard = 0; guard <= edges.Count; guard++)
                {
                    if (used[index]) break;
                    var edge = edges[index]; used[index] = true; path.Add(edge.From);
                    int next = -1;
                    for (int i = 0; i < edges.Count; i++) if (!used[i] && (edges[i].From - edge.To).sqrMagnitude < .0001f) { next = i; break; }
                    if (next < 0)
                    {
                        if ((edge.To - path[0]).sqrMagnitude < .0001f && path.Count >= 3) result.Add(path);
                        break;
                    }
                    index = next;
                }
            }
            return result;
        }
        public static List<Vector2> Offset(IReadOnlyList<Vector2> path, float amount)
        {
            var result = new List<Vector2>(path.Count);
            for (int i = 0; i < path.Count; i++)
            {
                var previous = path[(i + path.Count - 1) % path.Count]; var point = path[i]; var next = path[(i + 1) % path.Count];
                var incoming = point - previous; var outgoing = next - point;
                var a = point + new Vector2(incoming.y, -incoming.x).normalized * amount;
                var b = point + new Vector2(outgoing.y, -outgoing.x).normalized * amount;
                float cross = Cross(incoming, outgoing);
                if (Mathf.Abs(cross) < .0001f) result.Add(a);
                else result.Add(a + incoming * (Cross(b - a, outgoing) / cross));
            }
            return result;
        }
        public static List<Vector2> Rounded(IReadOnlyList<Vector2> path, float convexRadius, float concaveRadius, bool tutorial = false)
        {
            var result = new List<Vector2>();
            for (int i = 0; i < path.Count; i++)
            {
                var point = path[i]; var incoming = point - path[(i + path.Count - 1) % path.Count]; var outgoing = path[(i + 1) % path.Count] - point;
                float inLength = incoming.magnitude, outLength = outgoing.magnitude;
                if (inLength < .01f || outLength < .01f) continue;
                incoming /= inLength; outgoing /= outLength;
                float cross = Cross(incoming, outgoing);
                if (Mathf.Abs(cross) < .0001f) { result.Add(point); continue; }
                float radius = Mathf.Min(cross > 0 ? convexRadius : concaveRadius, inLength * (tutorial ? .45f : .5f), outLength * (tutorial ? .45f : .5f));
                if (radius < .01f) { result.Add(point); continue; }
                var start = point - incoming * radius; var end = point + outgoing * radius;
                if (tutorial)
                {
                    result.Add(start);
                    for (int j = 1; j <= 5; j++) { float t = j / 5f, q = 1 - t; result.Add(q * q * start + 2 * q * t * point + t * t * end); }
                }
                else
                {
                    var center = start + outgoing * radius;
                    float startAngle = Mathf.Atan2(start.y - center.y, start.x - center.x);
                    float angle = Mathf.DeltaAngle(startAngle * Mathf.Rad2Deg, Mathf.Atan2(end.y - center.y, end.x - center.x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    for (int j = 0; j <= 8; j++) { float a = startAngle + angle * j / 8; result.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius); }
                }
            }
            return result;
        }
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
