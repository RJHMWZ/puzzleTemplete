using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 区块消除规则配置
    /// 将网格划分为多个子区块，当子区块填满时触发消除
    /// 例如：9x9网格划分为9个3x3区块
    /// </summary>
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

        // 缓存
        private readonly List<MatchResult> cachedResults = new List<MatchResult>(9);

        public List<MatchResult> FindMatches(Chessboard chessboard)
        {
            cachedResults.Clear();

            if (chessboard?.Config == null)
                return cachedResults;

            int gridWidth = chessboard.Config.Width;
            int gridHeight = chessboard.Config.Height;

            // 计算区块数量
            int blocksX = gridWidth / BlockWidth;
            int blocksY = gridHeight / BlockHeight;

            // 先统计有多少个区块满了
            var fullBlocks = new List<Vector2Int>();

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

            // 为每个满的区块创建匹配结果
            foreach (var blockPos in fullBlocks)
            {
                int score = CalculateBlockScore(totalFullBlocks);
                var result = MatchResult.Get(this, score, $"Block_{blockPos.x}_{blockPos.y}");
                
                // 添加区块内所有格子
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

        /// <summary>
        /// 检查指定区块是否填满
        /// </summary>
        private bool IsBlockFull(Chessboard chessboard, int blockX, int blockY)
        {
            int startX = blockX * BlockWidth;
            int startY = blockY * BlockHeight;

            for (int x = startX; x < startX + BlockWidth; x++)
            {
                for (int y = startY; y < startY + BlockHeight; y++)
                {
                    if (!chessboard.IsValidPosition(new Vector2Int(x, y)))
                        return false;

                    Cell cell = chessboard.Cells[x, y];
                    
                    // 跳过不可用格子（视为已填充）
                    if (cell.State == CellState.Unavailable)
                        continue;
                    
                    // 检查是否有方块
                    if (!cell.CurrentBlock.HasValue || !cell.CurrentBlock.Value.IsValid)
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 计算单个区块的分数
        /// </summary>
        private int CalculateBlockScore(int totalBlocks)
        {
            int cellCount = BlockWidth * BlockHeight;
            int baseScore = ScorePerBlock + cellCount * ScorePerCell;

            if (!EnableMultiBlockBonus || totalBlocks <= 1)
                return baseScore;

            // 连消奖励：分数 × (1 + 额外区块数 × 倍率)
            return Mathf.RoundToInt(baseScore * (1f + (totalBlocks - 1) * MultiplierPerBlock));
        }
    }
}
