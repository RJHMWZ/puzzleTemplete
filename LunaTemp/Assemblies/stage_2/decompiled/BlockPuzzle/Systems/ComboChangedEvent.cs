using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class ComboChangedEvent : IEvent
	{
		public int ComboCount;

		public float Multiplier;
	}
}
