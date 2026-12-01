using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class MatchExecutor
	{
		public delegate bool BlockClearInterceptor(Chessboard chessboard, Vector2Int position, Block block);

		public static BlockClearInterceptor BeforeBlockClear;

		private IEventBus eventBus;

		private List<IMatchRule> defaultRules;

		private readonly List<IMatchRule> cachedRules = new List<IMatchRule>(8);

		private readonly HashSet<Vector2Int> cachedPositionsToClean = new HashSet<Vector2Int>();

		private readonly List<int> cachedClearedRows = new List<int>(10);

		private readonly List<int> cachedClearedColumns = new List<int>(10);

		public MatchExecutor(IEventBus eventBus)
		{
			this.eventBus = eventBus;
			defaultRules = new List<IMatchRule>();
		}

		public void AddDefaultRule(IMatchRule rule)
		{
			if (rule != null && !defaultRules.Contains(rule))
			{
				defaultRules.Add(rule);
			}
		}

		public void ClearDefaultRules()
		{
			defaultRules.Clear();
		}

		public List<MatchResult> FindMatches(Chessboard chessboard)
		{
			List<MatchResult> allMatches = new List<MatchResult>();
			if (chessboard == null)
			{
				return allMatches;
			}
			List<IMatchRule> rules = GetRulesForChessboard(chessboard);
			foreach (IMatchRule rule in rules)
			{
				if (rule != null)
				{
					List<MatchResult> matches = rule.FindMatches(chessboard);
					if (matches != null)
					{
						allMatches.AddRange(matches);
					}
				}
			}
			return allMatches;
		}

		public int ExecuteMatches(Chessboard chessboard, List<MatchResult> matches, string sourceShapeMainBlockTypeId = null)
		{
			if (chessboard == null || matches == null || matches.Count == 0)
			{
				return 0;
			}
			int totalBlocksCleared = 0;
			int totalScore = 0;
			cachedPositionsToClean.Clear();
			cachedClearedRows.Clear();
			cachedClearedColumns.Clear();
			foreach (MatchResult match in matches)
			{
				if (match == null)
				{
					continue;
				}
				eventBus?.Publish(new MatchFoundEvent(match, chessboard));
				totalScore += match.Score;
				if (!string.IsNullOrEmpty(match.MatchType))
				{
					int colIndex;
					if (match.MatchType.StartsWith("Row_"))
					{
						if (int.TryParse(match.MatchType.Substring(4), out var rowIndex) && !cachedClearedRows.Contains(rowIndex))
						{
							cachedClearedRows.Add(rowIndex);
						}
					}
					else if (match.MatchType.StartsWith("Column_") && int.TryParse(match.MatchType.Substring(7), out colIndex) && !cachedClearedColumns.Contains(colIndex))
					{
						cachedClearedColumns.Add(colIndex);
					}
				}
				MatchResult.PositionEnumerator enumerator2 = match.GetPositions().GetEnumerator();
				while (enumerator2.MoveNext())
				{
					Vector2Int pos = enumerator2.Current;
					cachedPositionsToClean.Add(pos);
				}
			}
			foreach (Vector2Int pos2 in cachedPositionsToClean)
			{
				if (chessboard.IsValidPosition(pos2))
				{
					Cell cell = chessboard.Cells[pos2.x, pos2.y];
					Block? block = cell.CurrentBlock;
					if (block.HasValue && block.Value.IsValid && (BeforeBlockClear == null || !BeforeBlockClear(chessboard, pos2, block.Value)))
					{
						eventBus?.Publish(new BlockDestroyedEvent(block.Value, chessboard, pos2));
						chessboard.ClearCell(pos2);
						totalBlocksCleared++;
					}
				}
			}
			if (totalBlocksCleared > 0)
			{
				List<Vector2Int> clearedPositionsList = new List<Vector2Int>(cachedPositionsToClean);
				eventBus?.Publish(new MatchClearedEvent(matches.Count, totalBlocksCleared, totalScore, chessboard, clearedPositionsList, sourceShapeMainBlockTypeId));
				eventBus?.Publish(new LinesClearedEvent(matches.Count, totalBlocksCleared, totalScore, chessboard, cachedClearedRows, cachedClearedColumns, Vector2Int.zero, false, clearedPositionsList, sourceShapeMainBlockTypeId));
			}
			MatchResult.ReturnAll(matches);
			return totalScore;
		}

		private Vector3 CalculateCenterPosition(HashSet<Vector2Int> positions, Chessboard chessboard)
		{
			if (positions == null || positions.Count == 0)
			{
				return Vector3.zero;
			}
			float sumX = 0f;
			float sumY = 0f;
			foreach (Vector2Int pos in positions)
			{
				sumX += (float)pos.x;
				sumY += (float)pos.y;
			}
			float avgX = sumX / (float)positions.Count;
			float avgY = sumY / (float)positions.Count;
			float cellSize = chessboard?.ActualCellSize ?? 50f;
			float spacing = chessboard?.Config?.CellSpacing ?? 2f;
			return new Vector3(avgX * (cellSize + spacing) / 100f, avgY * (cellSize + spacing) / 100f, 0f);
		}

		public bool FindAndExecuteMatches(Chessboard chessboard, string sourceShapeMainBlockTypeId = null)
		{
			List<MatchResult> matches = FindMatches(chessboard);
			if (matches.Count > 0)
			{
				ExecuteMatches(chessboard, matches, sourceShapeMainBlockTypeId);
				return true;
			}
			return false;
		}

		private List<IMatchRule> GetRulesForChessboard(Chessboard chessboard)
		{
			cachedRules.Clear();
			if (chessboard.Config != null && chessboard.Config.MatchRuleConfigs != null)
			{
				ScriptableObject[] matchRuleConfigs = chessboard.Config.MatchRuleConfigs;
				foreach (ScriptableObject ruleConfig in matchRuleConfigs)
				{
					if (ruleConfig is IMatchRule matchRule)
					{
						cachedRules.Add(matchRule);
					}
				}
			}
			if (cachedRules.Count == 0)
			{
				cachedRules.AddRange(defaultRules);
			}
			return cachedRules;
		}
	}
}
