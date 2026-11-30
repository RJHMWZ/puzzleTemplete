using UnityEngine;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// Luna/WebGL 性能配置
    /// 用于调整在 Web 平台上的性能参数
    /// </summary>
    [CreateAssetMenu(fileName = "LunaPerformanceConfig", menuName = "BlockPuzzle/Luna Performance Config")]
    public class LunaPerformanceConfig : ScriptableObject
    {
        [Header("动画限制")]
        [Tooltip("最大同时播放的消除动画数量（0=不限制）")]
        [Range(0, 100)]
        public int MaxConcurrentClearAnimations = 20;
        
        [Tooltip("最大同时播放的粒子特效数量（0=不限制）")]
        [Range(0, 50)]
        public int MaxConcurrentParticleEffects = 15;
        
        [Header("简化模式")]
        [Tooltip("是否启用简化模式（大量方块时自动启用）")]
        public bool EnableSimplifiedMode = true;
        
        [Tooltip("触发简化模式的方块数量阈值")]
        [Range(10, 100)]
        public int SimplifiedModeThreshold = 30;
        
        [Header("更新频率")]
        [Tooltip("消除预览更新间隔（秒）")]
        [Range(0.01f, 0.2f)]
        public float PreviewUpdateInterval = 0.05f;
        
        [Tooltip("每帧最大脏格子更新数量")]
        [Range(10, 200)]
        public int MaxDirtyCellUpdatesPerFrame = 50;
        
        [Header("对象池")]
        [Tooltip("CellView 对象池初始大小")]
        [Range(50, 500)]
        public int CellViewPoolSize = 100;
        
        [Tooltip("特效对象池预热数量")]
        [Range(5, 50)]
        public int EffectPoolWarmupCount = 10;
        
        [Header("交互")]
        [Tooltip("交互冷却时间（秒）")]
        [Range(0.01f, 0.1f)]
        public float InteractionCooldown = 0.03f;
        
        [Tooltip("双击判定时间（秒）")]
        [Range(0.01f, 0.5f)]
        public float DoubleTapTime = 0.03f;
        
        /// <summary>
        /// 获取默认配置
        /// </summary>
        public static LunaPerformanceConfig GetDefault()
        {
            var config = CreateInstance<LunaPerformanceConfig>();
            config.MaxConcurrentClearAnimations = 20;
            config.MaxConcurrentParticleEffects = 15;
            config.EnableSimplifiedMode = true;
            config.SimplifiedModeThreshold = 30;
            config.PreviewUpdateInterval = 0.05f;
            config.MaxDirtyCellUpdatesPerFrame = 50;
            config.CellViewPoolSize = 100;
            config.EffectPoolWarmupCount = 10;
            config.InteractionCooldown = 0.03f;
            config.DoubleTapTime = 0.03f;
            return config;
        }
    }
}
