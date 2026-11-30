namespace BlockPuzzle.Core
{
    /// <summary>
    /// 游戏常量 - 集中管理魔法数字
    /// </summary>
    public static class Constants
    {
        // 视觉相关
        public const float DEFAULT_CELL_SIZE = 50f;
        public const float BLOCK_SCALE_RATIO = 0.9f;           // 方块相对于格子的缩放比例
        public const float PREVIEW_ALPHA = 0.5f;               // 预览透明度
        public const float PIXELS_PER_UNIT = 100f;             // 像素到世界单位的转换
        
        // 交互相关
        public const float INTERACTION_COOLDOWN = 0.03f;        // 交互冷却时间（秒）
        public const float DRAG_THRESHOLD = 5f;                // 拖动阈值（像素）
        public const float DOUBLE_TAP_TIME = 0.03f;             // 双击判定时间（秒）
        public const float DRAG_OFFSET_Y = 300f;                // 拖动时Y轴偏移（像素）
        
        // 消除相关
        public const float COMBO_TIMEOUT = 2f;                 // 连击超时时间（秒）
        public const int DEFAULT_SCORE_PER_LINE = 100;         // 每行/列消除基础分数
        
        // 对象池相关
        public const int MATCH_RESULT_POOL_SIZE = 64;          // MatchResult 对象池大小
        public const int DEFAULT_ARRAY_CAPACITY = 32;          // 默认数组容量
        
        // 形状ID
        public const int INVALID_SHAPE_ID = 0;                 // 无效形状ID（单独方块）
        public const int FIRST_SHAPE_ID = 1;                   // 第一个有效形状ID
        
        // Luna/WebGL 性能限制
        public const int MAX_CONCURRENT_ANIMATIONS = 50;       // 最大同时播放的动画数量
        public const int MAX_CONCURRENT_EFFECTS = 30;          // 最大同时播放的特效数量
        public const int MAX_DIRTY_UPDATES_PER_FRAME = 200;    // 每帧最大脏格子更新数量
        public const int SIMPLIFIED_MODE_THRESHOLD = 80;       // 触发简化模式的方块数量阈值
    }
}
