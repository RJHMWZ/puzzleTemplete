using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	public class PlacementBonusLineMatchRule : IMatchRule
	{
		private readonly List<MatchResult> cachedResults = new List<MatchResult>(20);

		private int currentMatchCount;

		public bool CheckRows { get; set; } = true;


		public bool CheckColumns { get; set; } = true;


		public int ScorePerBlockCleared { get; set; } = 5;


		public bool EnableMultiLineBonus { get; set; } = true;


		public MultiLineBonusMode BonusMode { get; set; } = MultiLineBonusMode.Multiplier;


		public float MultiplierPerLine { get; set; } = 0.5f;


		public List<MatchResult> FindMatches(Chessboard chessboard)
		{
			cachedResults.Clear();
			currentMatchCount = 0;
			if (chessboard == null || chessboard.Config == null)
			{
				return cachedResults;
			}
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			List<int> rowMatches = new List<int>();
			List<int> colMatches = new List<int>();
			if (CheckRows)
			{
				for (int y2 = 0; y2 < height; y2++)
				{
					if (chessboard.IsRowFull(y2))
					{
						rowMatches.Add(y2);
					}
				}
			}
			if (CheckColumns)
			{
				for (int x2 = 0; x2 < width; x2++)
				{
					if (chessboard.IsColumnFull(x2))
					{
						colMatches.Add(x2);
					}
				}
			}
			currentMatchCount = rowMatches.Count + colMatches.Count;
			foreach (int y in rowMatches)
			{
				int score2 = CalculateLineScore(width, currentMatchCount);
				MatchResult result2 = MatchResult.Get(this, score2, $"Row_{y}");
				result2.AddRow(y, width);
				cachedResults.Add(result2);
			}
			foreach (int x in colMatches)
			{
				int score = CalculateLineScore(height, currentMatchCount);
				MatchResult result = MatchResult.Get(this, score, $"Column_{x}");
				result.AddColumn(x, height);
				cachedResults.Add(result);
			}
			return cachedResults;
		}

		private int CalculateLineScore(int blockCount, int totalLines)
		{
			int baseScore = blockCount * ScorePerBlockCleared;
			if (!EnableMultiLineBonus || totalLines <= 1)
			{
				return baseScore;
			}
			MultiLineBonusMode bonusMode = BonusMode;
			if (1 == 0)
			{
			}
			int result = ((bonusMode != 0) ? baseScore : Mathf.RoundToInt((float)baseScore * (1f + (float)(totalLines - 1) * MultiplierPerLine)));
			if (1 == 0)
			{
			}
			return result;
		}
	}
}
