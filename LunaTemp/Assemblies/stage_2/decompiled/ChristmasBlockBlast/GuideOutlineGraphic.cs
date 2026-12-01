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
			foreach (List<Vector2> loop in BoardOutlineGeometry.Loops(BoardOutlineGeometry.Edges(new HashSet<CellPosition>(cells), true)))
			{
				paths.Add(BoardOutlineGeometry.Rounded(loop, 14f, 14f, true));
			}
			SetVerticesDirty();
		}

		private void Update()
		{
			if (paths.Count > 0)
			{
				SetVerticesDirty();
			}
		}

		protected override void OnPopulateMesh(VertexHelper mesh)
		{
			mesh.Clear();
			foreach (List<Vector2> path in paths)
			{
				float length = OutlineMesh.Length(path);
				if (length <= 0f)
				{
					continue;
				}
				OutlineMesh.Stroke(mesh, path, 5f, Color.black);
				float period = length / (float)Mathf.Max(1, Mathf.RoundToInt(length / 24f));
				float dash = period / 2f;
				float offset = Mathf.Repeat(Time.unscaledTime * 60f + dash, period) - period;
				for (float start = offset; start < length; start += period)
				{
					float end = start + dash;
					if (start < 0f)
					{
						OutlineMesh.Range(mesh, path, length + start, length, 5f, Color.white);
						if (end > 0f)
						{
							OutlineMesh.Range(mesh, path, 0f, end, 5f, Color.white);
						}
					}
					else if (end > length)
					{
						OutlineMesh.Range(mesh, path, start, length, 5f, Color.white);
						OutlineMesh.Range(mesh, path, 0f, end - length, 5f, Color.white);
					}
					else
					{
						OutlineMesh.Range(mesh, path, start, end, 5f, Color.white);
					}
				}
			}
		}
	}
}
