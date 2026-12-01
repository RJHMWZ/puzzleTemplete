using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class ShapeDropCancelledEvent : IEvent
	{
		public Shape Shape { get; set; }

		public string Reason { get; set; }

		public ShapeDropCancelledEvent(Shape shape, string reason = null)
		{
			Shape = shape;
			Reason = reason;
		}
	}
}
