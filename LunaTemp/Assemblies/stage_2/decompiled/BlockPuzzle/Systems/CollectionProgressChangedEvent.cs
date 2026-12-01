using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class CollectionProgressChangedEvent : IEvent
	{
		public string BlockTypeId { get; set; }

		public int CurrentCount { get; set; }

		public int RequiredCount { get; set; }

		public bool IsGoalCompleted { get; set; }

		public bool IsAllGoalsCompleted { get; set; }
	}
}
