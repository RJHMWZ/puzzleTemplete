using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "ColorMatchRule", menuName = "BlockPuzzle/Rules/ColorMatchRule")]
	public class ColorMatchRuleConfig : ScriptableObject, IMatchRule
	{
		[Header("分数设置")]
		[Tooltip("每个匹配方块的基础分数")]
		public int ScorePerBlock = 10;

		[Header("消除条件")]
		[Tooltip("触发消除所需的最小方块数量")]
		public int MinBlockCount = 2;

		public List<MatchResult> FindMatches(Chessboard chessboard)
		{
			List<MatchResult> results = new List<MatchResult>();
			if (chessboard?.Config == null)
			{
				return results;
			}
			List<Vector2Int> blockPositions = new List<Vector2Int>();
			BlockTypeData firstType = null;
			bool allSameColor = true;
			for (int x = 0; x < chessboard.Config.Width; x++)
			{
				for (int y = 0; y < chessboard.Config.Height; y++)
				{
					Cell cell = chessboard.Cells[x, y];
					if (cell.State != CellState.Unavailable && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
					{
						Block block = cell.CurrentBlock.Value;
						blockPositions.Add(new Vector2Int(x, y));
						if (firstType == null)
						{
							firstType = block.Type;
						}
						else if (!IsSameType(block.Type, firstType))
						{
							allSameColor = false;
						}
					}
				}
			}
			if (blockPositions.Count >= MinBlockCount && allSameColor)
			{
				string typeId = firstType?.TypeId ?? "Unknown";
				MatchResult result = MatchResult.Get(this, blockPositions.Count * ScorePerBlock, "AllSameColor_" + typeId);
				foreach (Vector2Int pos in blockPositions)
				{
					result.AddPosition(pos);
				}
				results.Add(result);
			}
			return results;
		}

		private bool IsSameType(BlockTypeData type1, BlockTypeData type2)
		{
			if (type1 == null && type2 == null)
			{
				return true;
			}
			if (type1 == null || type2 == null)
			{
				return false;
			}
			if (!string.IsNullOrEmpty(type1.TypeId) && !string.IsNullOrEmpty(type2.TypeId))
			{
				return type1.TypeId == type2.TypeId;
			}
			return type1 == type2;
		}
	}
}
