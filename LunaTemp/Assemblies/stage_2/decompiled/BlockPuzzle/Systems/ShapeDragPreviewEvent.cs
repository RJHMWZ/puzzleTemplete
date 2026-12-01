using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Views;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ShapeDragPreviewEvent : IEvent
	{
		public Shape Shape { get; set; }

		public Chessboard Chessboard { get; set; }

		public Vector2Int GridPosition { get; set; }

		public bool IsValidPlacement { get; set; }

		public ShapeView ShapeView { get; set; }

		public ShapeDragPreviewEvent(Shape shape, Chessboard chessboard, Vector2Int gridPosition, bool isValidPlacement, ShapeView shapeView = null)
		{
			Shape = shape;
			Chessboard = chessboard;
			GridPosition = gridPosition;
			IsValidPlacement = isValidPlacement;
			ShapeView = shapeView;
		}
	}
}
