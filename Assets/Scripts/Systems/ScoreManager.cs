using UnityEngine;
using UnityEngine.SceneManagement;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 分数管理器 - 统一管理分数的累加、倍率和事件发布
    /// 各种规则（消除、特殊方块等）通过此管理器提交分数
    /// </summary>
    public class ScoreManager
    {
        private readonly IEventBus eventBus;
        private readonly GameStatistics statistics;
        
        private int comboCount;
        private int consecutiveSingleLineCount; // 连续单行消除次数
        private float comboMultiplier = 1f;
        private float globalMultiplier = 1f;
        private BlockPuzzle.Configs.ComboRuleType comboRuleType;
        private bool isStrictContinuous = true;
        
        public ScoreManager(IEventBus eventBus, GameStatistics statistics)
        {
            this.eventBus = eventBus;
            this.statistics = statistics;
            
            // 1014 只加载不带视觉依赖的规则配置；1004 仍使用原 ComboConfig。
            string comboConfigPath = SceneManager.GetActiveScene().name == "1014"
                ? "Config/Effect/ChallengeComboConfig"
                : "Config/Effect/ComboConfig";
            var comboConfig = Resources.Load<BlockPuzzle.Configs.ComboConfig>(comboConfigPath);
            if (comboConfig != null)
            {
                comboRuleType = comboConfig.RuleType;
                isStrictContinuous = comboConfig.StrictContinuous;
            }
            else
            {
                comboRuleType = BlockPuzzle.Configs.ComboRuleType.TotalContinuousLine;
                isStrictContinuous = true;
            }
        }
        
        /// <summary>
        /// 当前是否处于连击状态
        /// </summary>
        public bool IsCombo 
        {
            get 
            {
                if (comboRuleType == BlockPuzzle.Configs.ComboRuleType.ContinuousSingleLine)
                    return comboCount >= 1;
                else
                    return comboCount >= 2;
            }
        }
        
        /// <summary>
        /// 当前连击数
        /// </summary>
        public int ComboCount => comboCount;
        
        /// <summary>
        /// 当前连击倍率
        /// </summary>
        public float ComboMultiplier => comboMultiplier;
        
        /// <summary>
        /// 全局倍率（可用于道具、活动等临时加成）
        /// </summary>
        public float GlobalMultiplier
        {
            get => globalMultiplier;
            set => globalMultiplier = Mathf.Max(0f, value);
        }
        
        /// <summary>
        /// 提交分数（通用入口）
        /// </summary>
        /// <param name="baseScore">基础分数</param>
        /// <param name="source">分数来源</param>
        /// <param name="applyCombo">是否应用连击倍率</param>
        /// <param name="position">显示位置（用于飘字）</param>
        public int Submit(int baseScore, ScoreSource source, bool applyCombo = true, Vector3? position = null)
        {
            if (baseScore == 0) return 0;
            
            // 处理负分数（扣分）
            if (baseScore < 0)
            {
                return Deduct(-baseScore, source, position);
            }
            
            // 计算最终分数
            float multiplier = globalMultiplier;
            if (applyCombo)
            {
                multiplier *= comboMultiplier;
            }
            
            int finalScore = Mathf.RoundToInt(baseScore * multiplier);
            
            // 更新统计
            int oldScore = statistics.TotalScore;
            statistics.AddScore(finalScore);
            
            // 发布事件
            eventBus?.Publish(new ScoreChangedEvent
            {
                CurrentScore = statistics.TotalScore,
                PreviousScore = oldScore,
                Delta = finalScore,
                BaseScore = baseScore,
                Multiplier = multiplier,
                Source = source,
                Position = position ?? Vector3.zero
            });
            
            return finalScore;
        }
        
        /// <summary>
        /// 扣除分数
        /// </summary>
        /// <param name="amount">扣除的分数（正数）</param>
        /// <param name="source">分数来源</param>
        /// <param name="position">显示位置（用于飘字）</param>
        public int Deduct(int amount, ScoreSource source, Vector3? position = null)
        {
            if (amount <= 0) return 0;
            
            int oldScore = statistics.TotalScore;
            statistics.AddScore(-amount);
            
            eventBus?.Publish(new ScoreChangedEvent
            {
                CurrentScore = statistics.TotalScore,
                PreviousScore = oldScore,
                Delta = -amount,
                BaseScore = -amount,
                Multiplier = 1f,
                Source = source,
                Position = position ?? Vector3.zero
            });
            
            return -amount;
        }
        
        /// <summary>
        /// 记录一次消除（增加连击）
        /// </summary>
        /// <param name="lineCount">消除行数</param>
        public void RecordClear(int lineCount = 1)
        {
            bool comboTriggered = false;

            if (comboRuleType == BlockPuzzle.Configs.ComboRuleType.ContinuousSingleLine)
            {
                if (lineCount == 1)
                {
                    consecutiveSingleLineCount++;
                    if (consecutiveSingleLineCount >= 2)
                    {
                        comboCount = consecutiveSingleLineCount - 1; // 连续2次为1
                        comboTriggered = true;
                    }
                }
                else
                {
                    // 跨多行消除，重置连击计数
                    Debug.Log($"[ComboSystem] 多行消除(lineCount: {lineCount})中断了连续单行连击，重置Combo。");
                    ResetCombo();
                    return;
                }
            }
            else // TotalContinuousLine
            {
                comboCount += lineCount;
                if (comboCount >= 2) // >=2才算连击
                {
                    comboTriggered = true;
                }
            }
            
            statistics.IncrementCombo();
            
            // 连击倍率：每次连击增加 10%，最高 3 倍
            comboMultiplier = comboCount > 0 ? Mathf.Min(1f + (comboCount - 1) * 0.1f, 3f) : 1f;
            
            Debug.Log($"[ComboSystem] RecordClear() -> lineCount: {lineCount}, RuleType: {comboRuleType}, currentComboCount: {comboCount}, consecutiveSingleLineCount: {consecutiveSingleLineCount}, triggered: {comboTriggered}");

            if (comboTriggered)
            {
                eventBus?.Publish(new ComboChangedEvent
                {
                    ComboCount = comboCount,
                    Multiplier = comboMultiplier
                });
            }
        }
        
        /// <summary>
        /// 记录一次未触发消除的操作（空放）
        /// </summary>
        public void RecordEmptyPlacement()
        {
            if (isStrictContinuous)
            {
                Debug.Log("[ComboSystem] 严格连续模式：本次放置未触发消除，重置 Combo。");
                ResetCombo();
            }
            else
            {
                Debug.Log("[ComboSystem] 非严格连续模式：本次放置未触发消除，Combo 保持。");
            }
        }
        
        /// <summary>
        /// 重置连击
        /// </summary>
        public void ResetCombo()
        {
            if (comboCount > 0 || consecutiveSingleLineCount > 0)
            {
                Debug.Log($"[ComboSystem] ResetCombo() -> 连击中断。之前的 ComboCount: {comboCount}, ConsecutiveSingleLineCount: {consecutiveSingleLineCount}");
                comboCount = 0;
                consecutiveSingleLineCount = 0;
                comboMultiplier = 1f;
                statistics.ResetCombo();
                
                eventBus?.Publish(new ComboChangedEvent
                {
                    ComboCount = 0,
                    Multiplier = 1f
                });
            }
        }
        
        /// <summary>
        /// 重置所有状态
        /// </summary>
        public void Reset()
        {
            comboCount = 0;
            consecutiveSingleLineCount = 0;
            comboMultiplier = 1f;
            globalMultiplier = 1f;
        }
    }
    
    /// <summary>
    /// 分数来源
    /// </summary>
    public enum ScoreSource
    {
        LineClear,      // 行/列消除
        BlockDestroy,   // 方块销毁
        Combo,          // 连击奖励
        GridClear,      // 全消奖励
        Special,        // 特殊方块
        Bonus           // 其他奖励
    }
    
    /// <summary>
    /// 分数变化事件
    /// </summary>
    public class ScoreChangedEvent : IEvent
    {
        public int CurrentScore;
        public int PreviousScore;
        public int Delta;
        public int BaseScore;
        public float Multiplier;
        public ScoreSource Source;
        public Vector3 Position;
    }
    
    /// <summary>
    /// 连击变化事件
    /// </summary>
    public class ComboChangedEvent : IEvent
    {
        public int ComboCount;
        public float Multiplier;
    }
}
