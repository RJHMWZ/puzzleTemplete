using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class ShapeTemplate
	{
		public string TemplateId;

		public string TemplateName;

		public Vector2Int[] Offsets;

		public Vector2Int Pivot;

		public Vector2Int GetSize()
		{
			if (Offsets == null || Offsets.Length == 0)
			{
				return Vector2Int.zero;
			}
			int maxX = 0;
			int maxY = 0;
			Vector2Int[] offsets = Offsets;
			for (int i = 0; i < offsets.Length; i++)
			{
				Vector2Int offset = offsets[i];
				maxX = Mathf.Max(maxX, offset.x + 1);
				maxY = Mathf.Max(maxY, offset.y + 1);
			}
			return new Vector2Int(maxX, maxY);
		}
	}
}
