using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ShapePickedUpEvent : IEvent
	{
		public Shape Shape { get; set; }

		public Chessboard SourceChessboard { get; set; }

		public Vector3 WorldPosition { get; set; }

		public bool IsFromBoard { get; set; }

		public ShapePickedUpEvent(Shape shape, Vector3 worldPosition, Chessboard sourceChessboard = null, bool isFromBoard = false)
		{
			Shape = shape;
			WorldPosition = worldPosition;
			SourceChessboard = sourceChessboard;
			IsFromBoard = isFromBoard;
		}
	}
}
