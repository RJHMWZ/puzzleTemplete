using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 同色消除规则配置
    /// 当棋盘中所有方块都是同一颜色时触发消除
    /// </summary>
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
            var results = new List<MatchResult>();

            if (chessboard?.Config == null)
                return results;

            var blockPositions = new List<Vector2Int>();
            BlockTypeData firstType = null;
            bool allSameColor = true;

            for (int x = 0; x < chessboard.Config.Width; x++)
            {
                for (int y = 0; y < chessboard.Config.Height; y++)
                {
                    Cell cell = chessboard.Cells[x, y];
                    
                    if (cell.State == CellState.Unavailable)
                        continue;

                    if (!cell.CurrentBlock.HasValue || !cell.CurrentBlock.Value.IsValid)
                        continue;

                    var block = cell.CurrentBlock.Value;
                    blockPositions.Add(new Vector2Int(x, y));

                    if (firstType == null)
                        firstType = block.Type;
                    else if (!IsSameType(block.Type, firstType))
                        allSameColor = false;
                }
            }

            if (blockPositions.Count >= MinBlockCount && allSameColor)
            {
                string typeId = firstType?.TypeId ?? "Unknown";
                var result = MatchResult.Get(this, blockPositions.Count * ScorePerBlock, $"AllSameColor_{typeId}");
                foreach (var pos in blockPositions)
                    result.AddPosition(pos);
                results.Add(result);
            }

            return results;
        }

        private bool IsSameType(BlockTypeData type1, BlockTypeData type2)
        {
            if (type1 == null && type2 == null) return true;
            if (type1 == null || type2 == null) return false;
            
            if (!string.IsNullOrEmpty(type1.TypeId) && !string.IsNullOrEmpty(type2.TypeId))
                return type1.TypeId == type2.TypeId;

            return type1 == type2;
        }
    }
}
