using UnityEngine;
using DG.Tweening;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 果冻效果配置 - 独立的 ScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = "JellyEffectConfig", menuName = "BlockPuzzle/Effects/JellyEffect")]
    public class JellyEffectConfig : ScriptableObject
    {
        [Header("启用控制")]
        [Tooltip("放置时是否播放果冻效果")]
        public bool EnableOnPlace = true;
        
        [Tooltip("初始化时是否播放果冻效果")]
        public bool EnableOnInitialize = true;

        [Header("放置时动画 - 阶段1：放大")]
        public float ScaleUp = 1.2f;
        public float ScaleUpDuration = 0.15f;
        public Ease ScaleUpEase = Ease.OutQuad;

        [Header("放置时动画 - 阶段2：缩小")]
        public float ScaleDown = 0.9f;
        public float ScaleDownDuration = 0.1f;
        public Ease ScaleDownEase = Ease.InQuad;

        [Header("放置时动画 - 阶段3：微弹")]
        public float ScaleBounce = 1.05f;
        public float ScaleBounceDuration = 0.08f;
        public Ease ScaleBounceEase = Ease.OutQuad;

        [Header("放置时动画 - 阶段4：恢复")]
        public float ScaleFinal = 1f;
        public float ScaleFinalDuration = 0.07f;
        public Ease ScaleFinalEase = Ease.InOutQuad;

        [Header("放置时延迟")]
        public float DelayBetweenBlocks = 0.02f;
        
        [Header("初始化动画")]
        [Tooltip("是否使用独立的初始化动画参数")]
        public bool UseCustomInitializeAnimation = false;
        
        public float InitializeStartScale = 0.3f;
        public float InitializeScaleUp = 1.2f;
        public float InitializeScaleUpDuration = 0.2f;
        public Ease InitializeScaleUpEase = Ease.OutBack;

        public float InitializeScaleDown = 0.9f;
        public float InitializeScaleDownDuration = 0.1f;
        public Ease InitializeScaleDownEase = Ease.InQuad;

        public float InitializeScaleBounce = 1.05f;
        public float InitializeScaleBounceDuration = 0.08f;
        public Ease InitializeScaleBounceEase = Ease.OutQuad;

        public float InitializeScaleFinal = 1f;
        public float InitializeScaleFinalDuration = 0.07f;
        public Ease InitializeScaleFinalEase = Ease.InOutQuad;
        
        [Header("初始化延迟")]
        public float InitializeStartDelay = 0f;
        public bool InitializeSyncAll = true;
        public float InitializeDelayBetweenBlocks = 0.05f;
    }
}
