using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class BeforeLayoutChangeEvent : IEvent
	{
		public Chessboard Chessboard { get; set; }

		public int ChessboardIndex { get; set; }

		public BeforeLayoutChangeEvent(Chessboard chessboard, int chessboardIndex)
		{
			Chessboard = chessboard;
			ChessboardIndex = chessboardIndex;
		}
	}
}
