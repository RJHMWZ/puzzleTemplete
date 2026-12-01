using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class StepCountChangedEvent : IEvent
	{
		public int CurrentSteps { get; set; }

		public int MaxSteps { get; set; }

		public StepCountChangedEvent(int currentSteps, int maxSteps)
		{
			CurrentSteps = currentSteps;
			MaxSteps = maxSteps;
		}
	}
}
