using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 放置奖励行列消除规则配置
    /// 特点：
    /// - 初始分数 75 分
    /// - 放置成功 +20 分
    /// - 消除成功 +5 分（每个消除的方块）
    /// - 放置失败 -3 分
    /// 
    /// 使用方法：
    /// 1. 在 Unity 中创建此 ScriptableObject (Create -> BlockPuzzle/Rules/PlacementBonusLineMatchRule)
    /// 2. 将其添加到 GridConfig 的 MatchRuleConfigs 数组中
    /// 3. 在 SceneInitializer 或 GameSession 初始化后调用 InitializeScoring() 方法
    /// </summary>
    [CreateAssetMenu(fileName = "PlacementBonusLineMatchRule", menuName = "BlockPuzzle/Rules/PlacementBonusLineMatchRule")]
    public class PlacementBonusLineMatchRuleConfig : ScriptableObject, IMatchRule
    {
        [Header("基础设置")]
        [Tooltip("检查行")]
        public bool CheckRows = true;
        
        [Tooltip("检查列")]
        public bool CheckColumns = true;
        
        [Header("分数计算")]
        [Tooltip("初始分数")]
        public int InitialScore = 75;
        
        [Tooltip("放置成功奖励分数")]
        public int PlacementSuccessBonus = 20;
        
        [Tooltip("每消除一个方块的分数")]
        public int ScorePerBlockCleared = 5;
        
        [Tooltip("放置失败扣除分数")]
        public int PlacementFailurePenalty = 3;
        
        [Header("连消奖励（同时消除多行/列）")]
        [Tooltip("是否启用连消奖励")]
        public bool EnableMultiLineBonus = true;
        
        [Tooltip("连消奖励模式")]
        public MultiLineBonusMode BonusMode = MultiLineBonusMode.Multiplier;
        
        [Tooltip("倍率模式：每多消一行增加的倍率")]
        [Range(0f, 2f)]
        public float MultiplierPerLine = 0.5f;

        // 运行时规则实例
        private PlacementBonusLineMatchRule runtimeRule;
        
        // 事件订阅状态
        private IEventBus subscribedEventBus;
        private ScoreManager subscribedScoreManager;

        /// <summary>
        /// 获取运行时规则
        /// </summary>
        private PlacementBonusLineMatchRule GetRule()
        {
            if (runtimeRule == null)
            {
                runtimeRule = new PlacementBonusLineMatchRule
                {
                    CheckRows = CheckRows,
                    CheckColumns = CheckColumns,
                    ScorePerBlockCleared = ScorePerBlockCleared,
                    EnableMultiLineBonus = EnableMultiLineBonus,
                    BonusMode = BonusMode,
                    MultiplierPerLine = MultiplierPerLine
                };
            }
            return runtimeRule;
        }

        public List<MatchResult> FindMatches(Chessboard chessboard)
        {
            // 同步配置
            var rule = GetRule();
            rule.CheckRows = CheckRows;
            rule.CheckColumns = CheckColumns;
            rule.ScorePerBlockCleared = ScorePerBlockCleared;
            rule.EnableMultiLineBonus = EnableMultiLineBonus;
            rule.BonusMode = BonusMode;
            rule.MultiplierPerLine = MultiplierPerLine;
            
            return rule.FindMatches(chessboard);
        }

        /// <summary>
        /// 初始化计分系统（需要在游戏开始时调用）
        /// 会自动添加初始分数并订阅放置事件
        /// </summary>
        public void InitializeScoring(IEventBus eventBus, ScoreManager scoreManager)
        {
            if (eventBus == null || scoreManager == null) return;
            
            // 避免重复订阅
            if (subscribedEventBus == eventBus && subscribedScoreManager == scoreManager) return;
            
            // 清理旧订阅
            CleanupScoring();
            
            subscribedEventBus = eventBus;
            subscribedScoreManager = scoreManager;
            
            // 订阅事件
            eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
            eventBus.Subscribe<ShapeDropCancelledEvent>(OnPlacementFailed);
            
            // 添加初始分数
            scoreManager.Submit(InitialScore, ScoreSource.Bonus, false);
            
            Debug.Log($"[PlacementBonusLineMatchRule] 初始化完成，初始分数: {InitialScore}");
        }
        
        private void OnShapePlaced(ShapePlacedEvent e)
        {
            if (subscribedScoreManager == null) return;
            subscribedScoreManager.Submit(PlacementSuccessBonus, ScoreSource.Bonus, false);
            Debug.Log($"[PlacementBonusLineMatchRule] 放置成功 +{PlacementSuccessBonus}");
        }
        
        private void OnPlacementFailed(ShapeDropCancelledEvent e)
        {
            if (subscribedScoreManager == null) return;
            
            // 只有放置失败才扣分，游戏结束等情况不扣分
            if (e.Reason == "PlacementFailed" || e.Reason == "InvalidPosition")
            {
                subscribedScoreManager.Deduct(PlacementFailurePenalty, ScoreSource.Bonus);
                Debug.Log($"[PlacementBonusLineMatchRule] 放置失败 -{PlacementFailurePenalty}");
            }
        }
        
        /// <summary>
        /// 清理计分系统订阅
        /// </summary>
        public void CleanupScoring()
        {
            if (subscribedEventBus != null)
            {
                subscribedEventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
                subscribedEventBus.Unsubscribe<ShapeDropCancelledEvent>(OnPlacementFailed);
            }
            subscribedEventBus = null;
            subscribedScoreManager = null;
        }

        private void OnValidate()
        {
            runtimeRule = null;
        }
        
        private void OnDisable()
        {
            CleanupScoring();
        }
    }
    
    /// <summary>
    /// 放置奖励行列消除规则（运行时逻辑）
    /// </summary>
    public class PlacementBonusLineMatchRule : IMatchRule
    {
        public bool CheckRows { get; set; } = true;
        public bool CheckColumns { get; set; } = true;
        public int ScorePerBlockCleared { get; set; } = 5;
        public bool EnableMultiLineBonus { get; set; } = true;
        public MultiLineBonusMode BonusMode { get; set; } = MultiLineBonusMode.Multiplier;
        public float MultiplierPerLine { get; set; } = 0.5f;
        
        private readonly List<MatchResult> cachedResults = new List<MatchResult>(20);
        private int currentMatchCount;

        public List<MatchResult> FindMatches(Chessboard chessboard)
        {
            cachedResults.Clear();
            currentMatchCount = 0;

            if (chessboard == null || chessboard.Config == null)
                return cachedResults;

            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;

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

        private int CalculateLineScore(int blockCount, int totalLines)
        {
            // 基础分数 = 消除方块数 × 每方块分数
            int baseScore = blockCount * ScorePerBlockCleared;

            if (!EnableMultiLineBonus || totalLines <= 1)
                return baseScore;

            return BonusMode switch
            {
                MultiLineBonusMode.Multiplier => 
                    Mathf.RoundToInt(baseScore * (1f + (totalLines - 1) * MultiplierPerLine)),
                _ => baseScore
            };
        }
    }
}
