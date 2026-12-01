using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class MatchClearedEvent : IEvent
	{
		public int MatchCount { get; set; }

		public int TotalBlocksCleared { get; set; }

		public int TotalScore { get; set; }

		public Chessboard Chessboard { get; set; }

		public List<Vector2Int> ClearedPositions { get; set; }

		public string SourceShapeMainBlockTypeId { get; set; }

		public MatchClearedEvent(int matchCount, int totalBlocksCleared, int totalScore, Chessboard chessboard, List<Vector2Int> clearedPositions = null, string sourceShapeMainBlockTypeId = null)
		{
			MatchCount = matchCount;
			TotalBlocksCleared = totalBlocksCleared;
			TotalScore = totalScore;
			Chessboard = chessboard;
			ClearedPositions = clearedPositions ?? new List<Vector2Int>();
			SourceShapeMainBlockTypeId = sourceShapeMainBlockTypeId;
		}
	}
}
