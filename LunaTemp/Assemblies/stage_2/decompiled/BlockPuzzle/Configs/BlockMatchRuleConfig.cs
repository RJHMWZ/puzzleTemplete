using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "BlockMatchRule", menuName = "BlockPuzzle/Rules/BlockMatchRule")]
	public class BlockMatchRuleConfig : ScriptableObject, IMatchRule
	{
		[Header("区块设置")]
		[Tooltip("子区块宽度")]
		public int BlockWidth = 3;

		[Tooltip("子区块高度")]
		public int BlockHeight = 3;

		[Header("分数设置")]
		[Tooltip("每个区块的基础分数")]
		public int ScorePerBlock = 100;

		[Tooltip("每消除一个方块的额外分数")]
		public int ScorePerCell = 0;

		[Header("连消奖励")]
		[Tooltip("是否启用多区块连消奖励")]
		public bool EnableMultiBlockBonus = true;

		[Tooltip("每多消一个区块增加的倍率")]
		[Range(0f, 2f)]
		public float MultiplierPerBlock = 0.5f;

		private readonly List<MatchResult> cachedResults = new List<MatchResult>(9);

		public List<MatchResult> FindMatches(Chessboard chessboard)
		{
			cachedResults.Clear();
			if (chessboard?.Config == null)
			{
				return cachedResults;
			}
			int gridWidth = chessboard.Config.Width;
			int gridHeight = chessboard.Config.Height;
			int blocksX = gridWidth / BlockWidth;
			int blocksY = gridHeight / BlockHeight;
			List<Vector2Int> fullBlocks = new List<Vector2Int>();
			for (int bx = 0; bx < blocksX; bx++)
			{
				for (int by = 0; by < blocksY; by++)
				{
					if (IsBlockFull(chessboard, bx, by))
					{
						fullBlocks.Add(new Vector2Int(bx, by));
					}
				}
			}
			int totalFullBlocks = fullBlocks.Count;
			foreach (Vector2Int blockPos in fullBlocks)
			{
				int score = CalculateBlockScore(totalFullBlocks);
				MatchResult result = MatchResult.Get(this, score, $"Block_{blockPos.x}_{blockPos.y}");
				int startX = blockPos.x * BlockWidth;
				int startY = blockPos.y * BlockHeight;
				for (int x = startX; x < startX + BlockWidth; x++)
				{
					for (int y = startY; y < startY + BlockHeight; y++)
					{
						result.AddPosition(new Vector2Int(x, y));
					}
				}
				cachedResults.Add(result);
			}
			return cachedResults;
		}

		private bool IsBlockFull(Chessboard chessboard, int blockX, int blockY)
		{
			int startX = blockX * BlockWidth;
			int startY = blockY * BlockHeight;
			for (int x = startX; x < startX + BlockWidth; x++)
			{
				for (int y = startY; y < startY + BlockHeight; y++)
				{
					if (!chessboard.IsValidPosition(new Vector2Int(x, y)))
					{
						return false;
					}
					Cell cell = chessboard.Cells[x, y];
					if (cell.State != CellState.Unavailable && (!cell.CurrentBlock.HasValue || !cell.CurrentBlock.Value.IsValid))
					{
						return false;
					}
				}
			}
			return true;
		}

		private int CalculateBlockScore(int totalBlocks)
		{
			int cellCount = BlockWidth * BlockHeight;
			int baseScore = ScorePerBlock + cellCount * ScorePerCell;
			if (!EnableMultiBlockBonus || totalBlocks <= 1)
			{
				return baseScore;
			}
			return Mathf.RoundToInt((float)baseScore * (1f + (float)(totalBlocks - 1) * MultiplierPerBlock));
		}
	}
}
