using UnityEngine;
using DG.Tweening;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// FloatingText - 飘字效果组件
    /// 使用 DOTween 实现向上飘动、缩放和淡出动画
    /// 使用 SpriteRenderer 显示图片
    /// </summary>
    public class FloatingText : MonoBehaviour
    {
        [Header("组件引用")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        
        // 动画参数（由 EffectManager 设置）
        private float floatDistance = 0.5f;
        private float duration = 1f;
        private Ease moveEase = Ease.OutQuad;
        private Ease fadeEase = Ease.InQuad;
        private float startScale = 0.5f;
        private float maxScale = 1.2f;
        private float endScale = 1f;
        private float scaleDurationRatio = 0.3f;
        
        // 动画状态
        private Sequence animationSequence;
        private System.Action onComplete;
        private Vector3 startPosition;
        private Vector3 originalScale;
        
        private void Awake()
        {
            // 自动获取组件引用
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
            }
            
            originalScale = transform.localScale;
        }
        
        /// <summary>
        /// 设置动画参数
        /// </summary>
        public void SetAnimationParams(float distance, float animDuration, Ease movementEase, Ease fadeOutEase,
            float scaleStart, float scaleMax, float scaleEnd, float scaleRatio)
        {
            floatDistance = distance;
            duration = animDuration;
            moveEase = movementEase;
            fadeEase = fadeOutEase;
            startScale = scaleStart;
            maxScale = scaleMax;
            endScale = scaleEnd;
            scaleDurationRatio = scaleRatio;
        }

        /// <summary>
        /// 设置显示的精灵图片
        /// </summary>
        public void SetSprite(Sprite sprite)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
            }
        }
        
        /// <summary>
        /// 设置精灵颜色
        /// </summary>
        public void SetColor(Color color)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
            }
        }
        
        /// <summary>
        /// 播放飘字动画
        /// 向上飘动、缩放弹出并逐渐淡出
        /// </summary>
        public void Play(System.Action onAnimationComplete = null)
        {
            onComplete = onAnimationComplete;
            startPosition = transform.position;
            
            // 停止之前的动画
            Stop();
            
            // 重置状态
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }
            
            // 设置初始缩放
            transform.localScale = originalScale * startScale;
            
            // 计算目标位置（向上飘动）
            Vector3 targetPosition = startPosition + new Vector3(0, floatDistance, 0);
            
            // 计算缩放动画时长
            float scaleDuration = duration * scaleDurationRatio;
            float fadeStartTime = duration * 0.5f; // 淡出从一半时间开始
            
            // 创建动画序列
            animationSequence = DOTween.Sequence();
            
            // 缩放动画：startScale → maxScale → endScale
            Sequence scaleSequence = DOTween.Sequence();
            scaleSequence.Append(
                transform.DOScale(originalScale * maxScale, scaleDuration * 0.5f)
                    .SetEase(Ease.OutBack)
            );
            scaleSequence.Append(
                transform.DOScale(originalScale * endScale, scaleDuration * 0.5f)
                    .SetEase(Ease.InOutQuad)
            );
            
            // 向上飘动动画
            Tween moveTween = transform.DOMove(targetPosition, duration)
                .SetEase(moveEase);
            
            // 并行执行缩放和移动
            animationSequence.Join(scaleSequence);
            animationSequence.Join(moveTween);
            
            // 淡出动画（延迟开始）
            if (spriteRenderer != null)
            {
                Tween fadeTween = spriteRenderer.DOFade(0f, duration - fadeStartTime)
                    .SetEase(fadeEase)
                    .SetDelay(fadeStartTime);
                animationSequence.Join(fadeTween);
            }
            
            // 动画完成回调
            animationSequence.OnComplete(() =>
            {
                OnAnimationComplete();
            });
        }

        /// <summary>
        /// 停止动画
        /// </summary>
        public void Stop()
        {
            if (animationSequence != null && animationSequence.IsActive())
            {
                animationSequence.Kill();
                animationSequence = null;
            }
        }
        
        /// <summary>
        /// 动画完成处理
        /// </summary>
        private void OnAnimationComplete()
        {
            animationSequence = null;
            onComplete?.Invoke();
            onComplete = null;
        }
        
        /// <summary>
        /// 重置组件状态（用于对象池复用）
        /// </summary>
        public void Reset()
        {
            Stop();
            
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = null;
                spriteRenderer.color = Color.white;
            }
            
            transform.localPosition = Vector3.zero;
            transform.localScale = originalScale;
        }
        
        /// <summary>
        /// 获取 SpriteRenderer 组件引用
        /// </summary>
        public SpriteRenderer SpriteRendererComponent => spriteRenderer;
        
        private void OnDestroy()
        {
            Stop();
        }
    }
}
