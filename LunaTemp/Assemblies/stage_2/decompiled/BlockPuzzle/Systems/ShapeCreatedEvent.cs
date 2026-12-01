using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class ShapeCreatedEvent : IEvent
	{
		public Shape Shape { get; set; }

		public Chessboard SourceChessboard { get; set; }

		public ShapeCreatedEvent(Shape shape, Chessboard sourceChessboard = null)
		{
			Shape = shape;
			SourceChessboard = sourceChessboard;
		}
	}
}
