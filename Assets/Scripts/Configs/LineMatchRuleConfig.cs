using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 行/列消除规则配置（ScriptableObject）
    /// 可在 Unity 编辑器中配置
    /// </summary>
    [CreateAssetMenu(fileName = "LineMatchRule", menuName = "BlockPuzzle/Rules/LineMatchRule")]
    public class LineMatchRuleConfig : ScriptableObject, IMatchRule
    {
        [Header("基础设置")]
        [Tooltip("检查行")]
        public bool CheckRows = true;
        
        [Tooltip("检查列")]
        public bool CheckColumns = true;
        
        [Header("分数计算")]
        [Tooltip("每行/列的基础分数")]
        public int ScorePerLine = 100;
        
        [Tooltip("每放置一个方块的分数（放置时计算）")]
        public int ScorePerBlockPlaced = 1;
        
        [Tooltip("触发消除时是否跳过放置方块加分")]
        public bool SkipPlaceScoreOnMatch = false;
        
        [Tooltip("每消除一个方块的额外分数（消除时计算，0=不计算）")]
        public int ScorePerBlockCleared = 0;
        
        [Header("连消奖励（同时消除多行/列）")]
        [Tooltip("是否启用连消奖励")]
        public bool EnableMultiLineBonus = true;
        
        [Tooltip("连消奖励模式")]
        public MultiLineBonusMode BonusMode = MultiLineBonusMode.Multiplier;
        
        [Tooltip("倍率模式：每多消一行增加的倍率\n例：0.5 表示 2行=1.5x，3行=2x")]
        [Range(0f, 2f)]
        public float MultiplierPerLine = 0.5f;
        
        [Tooltip("固定模式：每多消一行增加的固定分数")]
        public int FixedBonusPerLine = 50;
        
        [Tooltip("指数模式：分数 = 基础分 × (底数 ^ 行数)\n例：1.5 表示 2行=1.5x，3行=2.25x")]
        [Range(1f, 3f)]
        public float ExponentialBase = 1.5f;

        // 运行时规则实例
        private LineMatchRule runtimeRule;

        /// <summary>
        /// 获取运行时规则
        /// </summary>
        private LineMatchRule GetRule()
        {
            if (runtimeRule == null)
            {
                runtimeRule = new LineMatchRule
                {
                    CheckRows = CheckRows,
                    CheckColumns = CheckColumns,
                    ScorePerLine = ScorePerLine,
                    ScorePerBlockCleared = ScorePerBlockCleared,
                    EnableMultiLineBonus = EnableMultiLineBonus,
                    BonusMode = BonusMode,
                    MultiplierPerLine = MultiplierPerLine,
                    FixedBonusPerLine = FixedBonusPerLine,
                    ExponentialBase = ExponentialBase
                };
            }
            return runtimeRule;
        }

        public List<MatchResult> FindMatches(Chessboard chessboard)
        {
            // 同步配置（编辑器中可能修改）
            var rule = GetRule();
            rule.CheckRows = CheckRows;
            rule.CheckColumns = CheckColumns;
            rule.ScorePerLine = ScorePerLine;
            rule.ScorePerBlockCleared = ScorePerBlockCleared;
            rule.EnableMultiLineBonus = EnableMultiLineBonus;
            rule.BonusMode = BonusMode;
            rule.MultiplierPerLine = MultiplierPerLine;
            rule.FixedBonusPerLine = FixedBonusPerLine;
            rule.ExponentialBase = ExponentialBase;
            
            return rule.FindMatches(chessboard);
        }

        private void OnValidate()
        {
            // 编辑器中修改时重置运行时规则
            runtimeRule = null;
        }
    }
}
