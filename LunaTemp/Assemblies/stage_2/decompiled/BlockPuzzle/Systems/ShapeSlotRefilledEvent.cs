using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class ShapeSlotRefilledEvent : IEvent
	{
		public Chessboard Chessboard { get; set; }

		public int ChessboardIndex { get; set; }

		public Shape NewShape { get; set; }

		public ShapeSlotRefilledEvent(Chessboard chessboard, int chessboardIndex, Shape newShape)
		{
			Chessboard = chessboard;
			ChessboardIndex = chessboardIndex;
			NewShape = newShape;
		}
	}
}
