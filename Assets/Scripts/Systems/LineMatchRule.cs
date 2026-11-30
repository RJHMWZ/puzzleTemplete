using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 满行/满列消除规则
    /// 支持连消奖励、方块数量奖励等多种分数计算方式
    /// </summary>
    public class LineMatchRule : IMatchRule
    {
        // 基础设置
        public bool CheckRows { get; set; } = true;
        public bool CheckColumns { get; set; } = true;
        
        // 分数计算
        public int ScorePerLine { get; set; } = 100;
        public int ScorePerBlockCleared { get; set; } = 0;
        
        // 连消奖励
        public bool EnableMultiLineBonus { get; set; } = true;
        public MultiLineBonusMode BonusMode { get; set; } = MultiLineBonusMode.Multiplier;
        public float MultiplierPerLine { get; set; } = 0.5f;
        public int FixedBonusPerLine { get; set; } = 50;
        public float ExponentialBase { get; set; } = 1.5f;
        
        // 缓存
        private readonly List<MatchResult> cachedResults = new List<MatchResult>(20);
        private int currentMatchCount;

        public LineMatchRule() { }

        public LineMatchRule(bool checkRows, bool checkColumns, int scorePerLine = 100)
        {
            CheckRows = checkRows;
            CheckColumns = checkColumns;
            ScorePerLine = scorePerLine;
        }

        public List<MatchResult> FindMatches(Chessboard chessboard)
        {
            cachedResults.Clear();
            currentMatchCount = 0;

            if (chessboard == null || chessboard.Config == null)
                return cachedResults;

            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;

            // 先统计总共消除多少行/列
            var rowMatches = new List<int>();
            var colMatches = new List<int>();

            if (CheckRows)
            {
                for (int y = 0; y < height; y++)
                {
                    if (chessboard.IsRowFull(y))
                        rowMatches.Add(y);
                }
            }

            if (CheckColumns)
            {
                for (int x = 0; x < width; x++)
                {
                    if (chessboard.IsColumnFull(x))
                        colMatches.Add(x);
                }
            }

            currentMatchCount = rowMatches.Count + colMatches.Count;

            // 创建匹配结果
            foreach (int y in rowMatches)
            {
                int score = CalculateLineScore(width, currentMatchCount);
                var result = MatchResult.Get(this, score, $"Row_{y}");
                result.AddRow(y, width);
                cachedResults.Add(result);
            }

            foreach (int x in colMatches)
            {
                int score = CalculateLineScore(height, currentMatchCount);
                var result = MatchResult.Get(this, score, $"Column_{x}");
                result.AddColumn(x, height);
                cachedResults.Add(result);
            }

            return cachedResults;
        }

        /// <summary>
        /// 计算单行/列的分数
        /// </summary>
        private int CalculateLineScore(int blockCount, int totalLines)
        {
            // 基础分数
            int baseScore = ScorePerLine + blockCount * ScorePerBlockCleared;

            // 连消奖励
            if (!EnableMultiLineBonus || totalLines <= 1)
                return baseScore;

            return BonusMode switch
            {
                MultiLineBonusMode.Multiplier => 
                    Mathf.RoundToInt(baseScore * (1f + (totalLines - 1) * MultiplierPerLine)),
                
                MultiLineBonusMode.Fixed => 
                    baseScore + (totalLines - 1) * FixedBonusPerLine,
                
                MultiLineBonusMode.Exponential => 
                    Mathf.RoundToInt(baseScore * Mathf.Pow(ExponentialBase, totalLines - 1)),
                
                _ => baseScore
            };
        }
    }

    /// <summary>
    /// 连消奖励模式
    /// </summary>
    public enum MultiLineBonusMode
    {
        /// <summary>
        /// 倍率模式：分数 × (1 + 额外行数 × 倍率)
        /// </summary>
        Multiplier,
        
        /// <summary>
        /// 固定模式：分数 + 额外行数 × 固定值
        /// </summary>
        Fixed,
        
        /// <summary>
        /// 指数模式：分数 × (底数 ^ 行数)
        /// </summary>
        Exponential
    }
}
