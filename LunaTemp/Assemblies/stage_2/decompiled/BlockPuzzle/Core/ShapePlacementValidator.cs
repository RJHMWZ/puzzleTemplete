using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Core
{
	public class ShapePlacementValidator
	{
		private readonly Chessboard chessboard;

		public ShapePlacementValidator(Chessboard board)
		{
			chessboard = board;
		}

		public bool CanPlaceAnywhere(Shape shape)
		{
			if (!chessboard.Config.AllowPlaceShape || shape == null)
			{
				return false;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			if (offsets == null || offsets.Length == 0)
			{
				return false;
			}
			int minX = 0;
			int maxX = 0;
			int minY = 0;
			int maxY = 0;
			Vector2Int[] array = offsets;
			for (int i = 0; i < array.Length; i++)
			{
				Vector2Int offset = array[i];
				minX = Mathf.Min(minX, offset.x);
				maxX = Mathf.Max(maxX, offset.x);
				minY = Mathf.Min(minY, offset.y);
				maxY = Mathf.Max(maxY, offset.y);
			}
			int startX = -minX;
			int endX = chessboard.Config.Width - 1 - maxX;
			int startY = -minY;
			int endY = chessboard.Config.Height - 1 - maxY;
			for (int x = startX; x <= endX; x++)
			{
				for (int y = startY; y <= endY; y++)
				{
					if (CanPlaceAt(offsets, new Vector2Int(x, y)))
					{
						return true;
					}
				}
			}
			return false;
		}

		public bool CanPlaceAnywhereWithRotation(Shape shape)
		{
			return CanPlaceAnywhere(shape);
		}

		public List<Vector2Int> GetValidPositions(Shape shape)
		{
			List<Vector2Int> validPositions = new List<Vector2Int>();
			if (!chessboard.Config.AllowPlaceShape || shape == null)
			{
				return validPositions;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			if (offsets == null || offsets.Length == 0)
			{
				return validPositions;
			}
			int minX = 0;
			int maxX = 0;
			int minY = 0;
			int maxY = 0;
			Vector2Int[] array = offsets;
			for (int i = 0; i < array.Length; i++)
			{
				Vector2Int offset = array[i];
				minX = Mathf.Min(minX, offset.x);
				maxX = Mathf.Max(maxX, offset.x);
				minY = Mathf.Min(minY, offset.y);
				maxY = Mathf.Max(maxY, offset.y);
			}
			int startX = -minX;
			int endX = chessboard.Config.Width - 1 - maxX;
			int startY = -minY;
			int endY = chessboard.Config.Height - 1 - maxY;
			for (int x = startX; x <= endX; x++)
			{
				for (int y = startY; y <= endY; y++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					if (CanPlaceAt(offsets, pos))
					{
						validPositions.Add(pos);
					}
				}
			}
			return validPositions;
		}

		private bool CanPlaceAt(Vector2Int[] offsets, Vector2Int position)
		{
			foreach (Vector2Int offset in offsets)
			{
				Vector2Int cellPos = position + offset;
				if (!chessboard.IsValidPosition(cellPos))
				{
					return false;
				}
				if (chessboard.IsPlacementReserved(cellPos))
				{
					return false;
				}
				if (!chessboard.Cells[cellPos.x, cellPos.y].CanPlaceBlock)
				{
					return false;
				}
			}
			return true;
		}
	}
}
