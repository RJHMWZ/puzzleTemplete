using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class LinesClearedEvent : IEvent
	{
		public int LineCount { get; set; }

		public int TotalBlocksCleared { get; set; }

		public int TotalScore { get; set; }

		public Chessboard Chessboard { get; set; }

		public List<int> ClearedRows { get; set; }

		public List<int> ClearedColumns { get; set; }

		public Vector2Int PlacedPosition { get; set; }

		public bool HasPlacedPosition { get; set; }

		public List<Vector2Int> ClearedPositions { get; set; }

		public string SourceShapeMainBlockTypeId { get; set; }

		public LinesClearedEvent(int lineCount, int totalBlocksCleared, int totalScore, Chessboard chessboard)
		{
			LineCount = lineCount;
			TotalBlocksCleared = totalBlocksCleared;
			TotalScore = totalScore;
			Chessboard = chessboard;
			ClearedRows = new List<int>();
			ClearedColumns = new List<int>();
			PlacedPosition = Vector2Int.zero;
			HasPlacedPosition = false;
			ClearedPositions = new List<Vector2Int>();
		}

		public LinesClearedEvent(int lineCount, int totalBlocksCleared, int totalScore, Chessboard chessboard, List<int> clearedRows, List<int> clearedColumns, string sourceShapeMainBlockTypeId = null)
		{
			LineCount = lineCount;
			TotalBlocksCleared = totalBlocksCleared;
			TotalScore = totalScore;
			Chessboard = chessboard;
			ClearedRows = clearedRows ?? new List<int>();
			ClearedColumns = clearedColumns ?? new List<int>();
			SourceShapeMainBlockTypeId = sourceShapeMainBlockTypeId;
			PlacedPosition = Vector2Int.zero;
			HasPlacedPosition = false;
			ClearedPositions = new List<Vector2Int>();
		}

		public LinesClearedEvent(int lineCount, int totalBlocksCleared, int totalScore, Chessboard chessboard, List<int> clearedRows, List<int> clearedColumns, Vector2Int placedPosition, bool hasPlacedPosition, List<Vector2Int> clearedPositions = null, string sourceShapeMainBlockTypeId = null)
		{
			LineCount = lineCount;
			TotalBlocksCleared = totalBlocksCleared;
			TotalScore = totalScore;
			Chessboard = chessboard;
			ClearedRows = clearedRows ?? new List<int>();
			ClearedColumns = clearedColumns ?? new List<int>();
			PlacedPosition = placedPosition;
			HasPlacedPosition = hasPlacedPosition;
			ClearedPositions = clearedPositions ?? new List<Vector2Int>();
			SourceShapeMainBlockTypeId = sourceShapeMainBlockTypeId;
		}
	}
}
