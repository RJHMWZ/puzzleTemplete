using System;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
	[RequireComponent(typeof(CanvasRenderer))]
	public sealed class RoundedRectGraphic : MaskableGraphic
	{
		public float Radius = 18f;

		public float BorderWidth = 2f;

		public Color BorderColor = new Color(0.365f, 0.251f, 0.216f);

		protected override void OnPopulateMesh(VertexHelper mesh)
		{
			mesh.Clear();
			Rect rect = base.rectTransform.rect;
			float radius = Mathf.Min(Radius, Mathf.Min(rect.width, rect.height) / 2f);
			mesh.AddVert(rect.center, color, Vector2.zero);
			Vector2[] points = new Vector2[52];
			int index = 0;
			for (int corner = 0; corner < 4; corner++)
			{
				Vector2 center = new Vector2((corner < 2) ? (rect.xMax - radius) : (rect.xMin + radius), (corner == 0 || corner == 3) ? (rect.yMax - radius) : (rect.yMin + radius));
				for (int step = 0; step <= 12; step++)
				{
					float angle = ((float)(90 - corner * 90) - (float)step * 90f / 12f) * (3.14159265f / 180f);
					points[index++] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
				}
			}
			for (int k = 0; k < 52; k++)
			{
				mesh.AddVert(points[k], color, Vector2.zero);
			}
			for (int l = 0; l < 52; l++)
			{
				mesh.AddTriangle(0, 1 + l, 1 + (l + 1) % 52);
			}
			if (!(BorderWidth <= 0f))
			{
				int offset = mesh.currentVertCount;
				for (int j = 0; j < 52; j++)
				{
					Vector2 point = points[j];
					Vector2 inward = (rect.center - point).normalized * BorderWidth;
					mesh.AddVert(point, BorderColor, Vector2.zero);
					mesh.AddVert(point + inward, BorderColor, Vector2.zero);
				}
				for (int i = 0; i < 52; i++)
				{
					int a = offset + 2 * i;
					int b = offset + 2 * ((i + 1) % 52);
					mesh.AddTriangle(a, b, a + 1);
					mesh.AddTriangle(a + 1, b, b + 1);
				}
			}
		}
	}
}
