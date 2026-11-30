using Manager;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 游戏统计数据
    /// </summary>
    public class GameStatistics
    {
        /// <summary>
        /// 总分数
        /// </summary>
        public int TotalScore { get; private set; }

        /// <summary>
        /// 放置的方块总数
        /// </summary>
        public int TotalBlocksPlaced { get; private set; }

        /// <summary>
        /// 消除的行数
        /// </summary>
        public int LinesCleared { get; private set; }

        /// <summary>
        /// 连击数
        /// </summary>
        public int ComboCount { get; private set; }

        /// <summary>
        /// 最大连击数
        /// </summary>
        public int MaxCombo { get; private set; }

        /// <summary>
        /// 增加分数（支持负数扣分）
        /// </summary>
        public void AddScore(int score)
        {
            TotalScore += score;
            // 确保分数不会变成负数
            if (TotalScore < 0)
            {
                TotalScore = 0;
            }
        }

        /// <summary>
        /// 增加放置方块计数
        /// </summary>
        public void AddBlocksPlaced(int count)
        {
            if (count > 0)
            {
                TotalBlocksPlaced += count;
            }
        }

        /// <summary>
        /// 增加消除行数
        /// </summary>
        public void AddLinesCleared(int count)
        {
            if (count > 0)
            {
                LinesCleared += count;
            }
        }

        /// <summary>
        /// 增加连击
        /// </summary>
        public void IncrementCombo()
        {
            ComboCount++;
            if (ComboCount > MaxCombo)
            {
                MaxCombo = ComboCount;
            }
        }

        /// <summary>
        /// 重置连击
        /// </summary>
        public void ResetCombo()
        {
            ComboCount = 0;
        }

        /// <summary>
        /// 重置所有统计
        /// </summary>
        public void Reset()
        {
            // 优先使用ConfigManager配置的分数初始值，否则默认为0
            TotalScore = ConfigManager.Instance.Score != 0
                ? (int)ConfigManager.Instance.Score
                : 0;
            TotalBlocksPlaced = 0;
            LinesCleared = 0;
            ComboCount = 0;
            MaxCombo = 0;
        }
    }
}
