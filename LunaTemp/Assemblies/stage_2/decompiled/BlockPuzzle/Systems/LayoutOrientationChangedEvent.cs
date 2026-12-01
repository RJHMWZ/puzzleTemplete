using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class LayoutOrientationChangedEvent : IEvent
	{
		public ScreenOrientationType NewOrientation { get; set; }

		public ScreenOrientationType OldOrientation { get; set; }

		public LevelConfig LevelConfig { get; set; }

		public LayoutOrientationChangedEvent(ScreenOrientationType newOrientation, ScreenOrientationType oldOrientation, LevelConfig levelConfig)
		{
			NewOrientation = newOrientation;
			OldOrientation = oldOrientation;
			LevelConfig = levelConfig;
		}
	}
}
