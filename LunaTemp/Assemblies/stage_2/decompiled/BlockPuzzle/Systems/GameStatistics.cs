using Manager;

namespace BlockPuzzle.Systems
{
	public class GameStatistics
	{
		public int TotalScore { get; private set; }

		public int TotalBlocksPlaced { get; private set; }

		public int LinesCleared { get; private set; }

		public int ComboCount { get; private set; }

		public int MaxCombo { get; private set; }

		public void AddScore(int score)
		{
			TotalScore += score;
			if (TotalScore < 0)
			{
				TotalScore = 0;
			}
		}

		public void AddBlocksPlaced(int count)
		{
			if (count > 0)
			{
				TotalBlocksPlaced += count;
			}
		}

		public void AddLinesCleared(int count)
		{
			if (count > 0)
			{
				LinesCleared += count;
			}
		}

		public void IncrementCombo()
		{
			ComboCount++;
			if (ComboCount > MaxCombo)
			{
				MaxCombo = ComboCount;
			}
		}

		public void ResetCombo()
		{
			ComboCount = 0;
		}

		public void Reset()
		{
			TotalScore = ((ConfigManager.Instance.Score != 0f) ? ((int)ConfigManager.Instance.Score) : 0);
			TotalBlocksPlaced = 0;
			LinesCleared = 0;
			ComboCount = 0;
			MaxCombo = 0;
		}
	}
}
