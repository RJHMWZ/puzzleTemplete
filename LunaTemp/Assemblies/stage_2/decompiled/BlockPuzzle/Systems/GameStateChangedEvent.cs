using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class GameStateChangedEvent : IEvent
	{
		public GameState NewState { get; set; }

		public GameState OldState { get; set; }

		public GameStateChangedEvent(GameState newState, GameState oldState)
		{
			NewState = newState;
			OldState = oldState;
		}
	}
}
