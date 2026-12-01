using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.ReferenceImage
{
	public class ReferenceImageLoadedEvent : IEvent
	{
		public int GridWidth { get; set; }

		public int GridHeight { get; set; }

		public ReferenceImageLoadedEvent(int gridWidth, int gridHeight)
		{
			GridWidth = gridWidth;
			GridHeight = gridHeight;
		}
	}
}
