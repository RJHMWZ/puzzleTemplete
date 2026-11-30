using UnityEngine;
using DG.Tweening;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 相机震动反馈播放器
    /// 触发配置的事件时，执行屏幕震动效果。
    /// </summary>
    public class CameraShakeFeedbackPlayer : FeedbackPlayer
    {
        [Header("震动设置")]
        [Tooltip("震动持续时间（秒）")]
        [SerializeField] private float shakeDuration = 0.3f;
        
        [Tooltip("震动强度（Vector3）")]
        [SerializeField] private Vector3 shakeStrength = new Vector3(0.2f, 0.2f, 0f);
        
        [Tooltip("震动频率（Vibrato）")]
        [SerializeField] private int shakeVibrato = 10;
        
        [Tooltip("随机性（Randomness）")]
        [SerializeField] private float shakeRandomness = 90f;

        [Tooltip("是否在震动结束时平滑淡出")]
        [SerializeField] private bool fadeOut = true;

        [Tooltip("当连续消除时是否叠加震动")]
        [SerializeField] private bool accumulateShake = false;

        private Camera mainCamera;
        private Vector3 originalLocalPosition;
        private Tween currentShakeTween;
        private bool isOriginalPosCached = false;

        private void Awake()
        {
            // 确保通过代码挂载时有默认的触发事件
            if (triggerEvent == GameEventType.None)
            {
                triggerEvent = GameEventType.MatchCleared;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
        }

        public override void Play(FeedbackContext context)
        {
            if (context == null) return;
            
            // 如果触发事件类型不匹配，基类 CanPlay 已经过滤了，这里双重保险
            if (context.EventType != triggerEvent) return;

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null) return;
            }

            // 缓存初始位置（只在第一次或者未震动时缓存）
            if (!isOriginalPosCached)
            {
                originalLocalPosition = mainCamera.transform.localPosition;
                isOriginalPosCached = true;
            }

            // 如果当前有震动动画正在播放
            if (currentShakeTween != null && currentShakeTween.IsActive())
            {
                if (!accumulateShake)
                {
                    // 杀掉当前动画，恢复位置后重新开始
                    currentShakeTween.Kill();
                    mainCamera.transform.localPosition = originalLocalPosition;
                }
                else
                {
                    // 叠加效果的话可以让 DOTween 自己处理或使用 DOComplete
                    // 简单处理：重新触发，可能会改变强度
                    currentShakeTween.Complete();
                }
            }

            // 开启新的震动
            currentShakeTween = mainCamera.transform
                .DOShakePosition(shakeDuration, shakeStrength, shakeVibrato, shakeRandomness, fadeOut: fadeOut)
                .OnComplete(() =>
                {
                    // 确保震动结束后恢复位置
                    mainCamera.transform.localPosition = originalLocalPosition;
                    isOriginalPosCached = false;
                });
        }

        private void OnDestroy()
        {
            if (currentShakeTween != null && currentShakeTween.IsActive())
            {
                currentShakeTween.Kill();
            }
            if (mainCamera != null && isOriginalPosCached)
            {
                mainCamera.transform.localPosition = originalLocalPosition;
            }
        }
    }
}
