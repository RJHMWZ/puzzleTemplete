using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class ShapeRemovedEvent : IEvent
	{
		public Shape Shape { get; set; }

		public Chessboard SourceChessboard { get; set; }

		public ShapeRemovedEvent(Shape shape, Chessboard sourceChessboard)
		{
			Shape = shape;
			SourceChessboard = sourceChessboard;
		}
	}
}
