using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class GridClearedEvent : IEvent
	{
		public Chessboard Chessboard { get; set; }

		public int ChessboardIndex { get; set; }

		public GridClearedEvent(Chessboard chessboard, int chessboardIndex)
		{
			Chessboard = chessboard;
			ChessboardIndex = chessboardIndex;
		}
	}
}
