using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ShapePlacedEvent : IEvent
	{
		public Shape Shape { get; set; }

		public Chessboard TargetChessboard { get; set; }

		public Vector2Int Position { get; set; }

		public ShapePlacedEvent(Shape shape, Chessboard targetChessboard, Vector2Int position)
		{
			Shape = shape;
			TargetChessboard = targetChessboard;
			Position = position;
		}
	}
}
