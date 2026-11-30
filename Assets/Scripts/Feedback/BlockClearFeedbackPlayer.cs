using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using BlockPuzzle.Views;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 方块消除特效播放器
    /// 方块消失时播放旋转缩小动画
    /// </summary>
    public class BlockClearFeedbackPlayer : FeedbackPlayer
    {
        [Header("动画设置")]
        [Tooltip("动画持续时间")]
        [SerializeField] private float duration = 0.3f;
        
        [Tooltip("旋转角度（正值为顺时针）")]
        [SerializeField] private float rotationAngle = 90f;
        
        [Tooltip("最终缩放（0=完全消失）")]
        [SerializeField] private float endScale = 0f;
        
        [Tooltip("旋转缓动类型")]
        [SerializeField] private Ease rotationEase = Ease.InQuad;
        
        [Tooltip("缩放缓动类型")]
        [SerializeField] private Ease scaleEase = Ease.InQuad;
        
        [Header("特效设置")]
        [Tooltip("副本的排序层级偏移")]
        [SerializeField] private int sortingOrderOffset = 10;
        
        // 活动的动画
        private List<Tween> activeTweens = new List<Tween>();
        private List<GameObject> activeEffects = new List<GameObject>();
        
        // 缓存的方形精灵
        private Sprite cachedSquareSprite;
        
        public override void Play(FeedbackContext context)
        {
            if (context == null) return;
            
            var gridView = context.GridView;
            if (gridView == null) return;
            
            // 从 context 获取方块类型信息（事件中携带的数据，不依赖视图状态）
            var blockType = context.BlockType;
            
            // 计算方块的世界位置
            Vector3 worldPos = gridView.transform.TransformPoint(
                gridView.GetCellWorldPosition(context.GridPosition)
            );
            
            // 获取格子大小
            float cellSize = gridView.CellSize;
            
            // 创建特效对象并播放动画
            CreateAndPlayEffect(worldPos, cellSize, blockType);
        }
        
        /// <summary>
        /// 创建特效对象并播放动画
        /// </summary>
        private void CreateAndPlayEffect(Vector3 position, float cellSize, BlockTypeData blockType)
        {
            // 创建特效对象，作为该组件的子物体
            var effectObj = new GameObject("BlockClearEffect");
            effectObj.transform.SetParent(transform);
            effectObj.transform.position = position;
            
            // 设置缩放（方块大小通常是格子的 90%）
            float scale = cellSize * 0.9f;
            effectObj.transform.localScale = new Vector3(scale, scale, 1f);
            
            var renderer = effectObj.AddComponent<SpriteRenderer>();
            
            // 设置精灵和颜色
            if (blockType != null)
            {
                if (blockType.Sprite != null)
                {
                    renderer.sprite = blockType.Sprite;
                    renderer.color = Color.white;
                }
                else
                {
                    renderer.sprite = GetSquareSprite();
                    renderer.color = blockType.Color;
                }
            }
            else
            {
                renderer.sprite = GetSquareSprite();
                renderer.color = Color.white;
            }
            
            // WebGL/Luna does not use the Editor's Z-depth tie breaker reliably.
            // Keep clear copies above board blocks even when the serialized legacy
            // offset is still the old value (10).
            renderer.sortingOrder = Mathf.Max(
                GameplaySortingOrders.DestroyEffect,
                sortingOrderOffset);
            
            activeEffects.Add(effectObj);
            
            // 播放动画
            PlayAnimation(effectObj.transform, renderer, () =>
            {
                activeEffects.Remove(effectObj);
                if (effectObj != null) Destroy(effectObj);
            });
        }
        
        private Sprite GetSquareSprite()
        {
            if (cachedSquareSprite == null)
            {
                cachedSquareSprite = SpriteUtils.GetSquareSprite();
            }
            return cachedSquareSprite;
        }
        
        /// <summary>
        /// 播放旋转缩小动画
        /// </summary>
        private void PlayAnimation(Transform target, SpriteRenderer renderer, System.Action onComplete)
        {
            if (target == null) return;
            
            Vector3 originalScale = target.localScale;
            
            // 创建动画序列
            var seq = DOTween.Sequence();
            
            // 旋转动画（顺时针为负Z轴旋转）
            seq.Join(
                target.DORotate(new Vector3(0, 0, -rotationAngle), duration, RotateMode.LocalAxisAdd)
                    .SetEase(rotationEase)
            );
            
            // 缩放动画
            seq.Join(
                target.DOScale(originalScale * endScale, duration)
                    .SetEase(scaleEase)
            );
            
            // 可选：淡出效果
            if (renderer != null)
            {
                seq.Join(
                    renderer.DOFade(0f, duration)
                        .SetEase(scaleEase)
                );
            }
            
            // 完成回调
            seq.OnComplete(() =>
            {
                activeTweens.Remove(seq);
                onComplete?.Invoke();
            });
            
            activeTweens.Add(seq);
        }
        
        /// <summary>
        /// 停止所有动画
        /// </summary>
        public void StopAll()
        {
            foreach (var tween in activeTweens)
            {
                if (tween?.IsActive() == true) tween.Kill();
            }
            activeTweens.Clear();
            
            foreach (var effect in activeEffects)
            {
                if (effect != null) Destroy(effect);
            }
            activeEffects.Clear();
        }
        
        private void OnDestroy()
        {
            StopAll();
        }
    }
}
