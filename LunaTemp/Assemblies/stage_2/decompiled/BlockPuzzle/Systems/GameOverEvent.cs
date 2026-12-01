using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class GameOverEvent : IEvent
	{
		public GameOverReason Reason { get; set; }

		public int FinalScore { get; set; }

		public int TotalBlocksPlaced { get; set; }

		public bool IsPlayableAutoEnd { get; set; }

		public GameOverEvent(GameOverReason reason, int finalScore = 0, int totalBlocksPlaced = 0, bool isPlayableAutoEnd = false)
		{
			Reason = reason;
			FinalScore = finalScore;
			TotalBlocksPlaced = totalBlocksPlaced;
			IsPlayableAutoEnd = isPlayableAutoEnd;
		}
	}
}
