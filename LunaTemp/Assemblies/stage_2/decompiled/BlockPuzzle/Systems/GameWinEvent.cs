using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class GameWinEvent : IEvent
	{
		public int FinalScore { get; set; }

		public int TotalBlocksPlaced { get; set; }

		public GameWinEvent(int finalScore = 0, int totalBlocksPlaced = 0)
		{
			FinalScore = finalScore;
			TotalBlocksPlaced = totalBlocksPlaced;
		}
	}
}
