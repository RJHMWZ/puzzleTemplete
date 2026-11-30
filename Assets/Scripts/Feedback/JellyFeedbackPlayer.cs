using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;
using BlockPuzzle.Core;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 果冻效果播放器 - 在方块放置或初始化时播放弹性动画
    /// Luna/WebGL 优化：限制同时播放的动画数量
    /// </summary>
    public class JellyFeedbackPlayer : FeedbackPlayer
    {
        [Header("果冻效果配置")]
        [SerializeField] private JellyEffectConfig config;
        
        [Header("Luna/WebGL 性能优化")]
        [Tooltip("最大同时播放的果冻动画数量（0=不限制）")]
        [SerializeField] private int maxConcurrentAnimations = 15;
        
        [Tooltip("大量方块时跳过动画的阈值")]
        [SerializeField] private int skipAnimationThreshold = 50;
        
        private List<Tween> activeTweens = new List<Tween>(32);
        private int currentAnimationCount = 0;
        
        public override void Play(FeedbackContext context)
        {
            if (config == null || context.GridView == null) return;
            
            if (context.EventType == GameEventType.ShapePlaced && context.Shape != null)
            {
                if (config.EnableOnPlace)
                {
                    StartCoroutine(PlayOnPlacedShapeDelayed(context));
                }
            }
            else if (context.EventType == GameEventType.GridInitialized)
            {
                if (config.EnableOnInitialize)
                {
                    StartCoroutine(PlayOnAllBlocksDelayed(context));
                }
            }
        }
        
        private IEnumerator PlayOnPlacedShapeDelayed(FeedbackContext context)
        {
            yield return null; // 等待一帧让视图更新
            PlayOnPlacedShape(context);
        }
        
        private IEnumerator PlayOnAllBlocksDelayed(FeedbackContext context)
        {
            yield return null; // 等待一帧让视图更新
            PlayOnAllBlocks(context);
        }
        
        private void PlayOnPlacedShape(FeedbackContext context)
        {
            var gridView = context.GridView;
            var shape = context.Shape;
            var basePos = context.GridPosition;
            
            if (gridView == null || shape == null) return;
            
            var offsets = shape.GetRotatedOffsets();
            var cellViews = new List<CellView>();
            
            foreach (var offset in offsets)
            {
                var cellView = gridView.GetCellView(basePos + offset);
                if (cellView != null) cellViews.Add(cellView);
            }
            
            PlayJellyOnCells(cellViews, false);
        }

        
        private void PlayOnAllBlocks(FeedbackContext context)
        {
            var gridView = context.GridView;
            var chessboard = context.Chessboard;
            
            if (gridView == null || chessboard == null) return;
            
            var cellsWithBlocks = new List<CellView>();
            
            for (int x = 0; x < chessboard.Config.Width; x++)
            {
                for (int y = 0; y < chessboard.Config.Height; y++)
                {
                    var cell = chessboard.GetCell(new Vector2Int(x, y));
                    if (cell?.CurrentBlock?.IsValid == true)
                    {
                        var cellView = gridView.GetCellView(new Vector2Int(x, y));
                        if (cellView != null) cellsWithBlocks.Add(cellView);
                    }
                }
            }
            
            PlayJellyOnCells(cellsWithBlocks, true);
        }
        
        private void PlayJellyOnCells(List<CellView> cells, bool useInitializeSettings)
        {
            if (cells == null || config == null) return;
            
            // Luna/WebGL 优化：大量方块时跳过动画
            if (cells.Count > skipAnimationThreshold)
            {
                return;
            }
            
            // 限制同时播放的动画数量
            int animationsToPlay = maxConcurrentAnimations > 0 
                ? Mathf.Min(cells.Count, maxConcurrentAnimations) 
                : cells.Count;
            
            for (int i = 0; i < animationsToPlay; i++)
            {
                var blockRenderer = cells[i]?.GetBlockRenderer();
                if (blockRenderer == null || !blockRenderer.enabled) continue;
                
                float delay;
                if (useInitializeSettings)
                {
                    delay = config.InitializeSyncAll 
                        ? config.InitializeStartDelay 
                        : config.InitializeStartDelay + i * config.InitializeDelayBetweenBlocks;
                }
                else
                {
                    delay = i * config.DelayBetweenBlocks;
                }
                
                if (useInitializeSettings && config.UseCustomInitializeAnimation)
                {
                    PlayJellyWithInitializeSettings(blockRenderer.transform, delay);
                }
                else
                {
                    PlayJellyEffect(blockRenderer.transform, delay, useInitializeSettings);
                }
            }
        }
        
        private void PlayJellyEffect(Transform target, float delay, bool useInitializeSettings)
        {
            if (target == null || config == null) return;
            
            Vector3 originalScale = target.localScale;
            var seq = DOTween.Sequence();
            
            if (delay > 0f) seq.AppendInterval(delay);
            
            seq.Append(target.DOScale(originalScale * config.ScaleUp, config.ScaleUpDuration).SetEase(config.ScaleUpEase));
            seq.Append(target.DOScale(originalScale * config.ScaleDown, config.ScaleDownDuration).SetEase(config.ScaleDownEase));
            seq.Append(target.DOScale(originalScale * config.ScaleBounce, config.ScaleBounceDuration).SetEase(config.ScaleBounceEase));
            seq.Append(target.DOScale(originalScale * config.ScaleFinal, config.ScaleFinalDuration).SetEase(config.ScaleFinalEase));
            
            activeTweens.Add(seq);
        }
        
        private void PlayJellyWithInitializeSettings(Transform target, float delay)
        {
            if (target == null || config == null) return;
            
            Vector3 originalScale = target.localScale;
            target.localScale = originalScale * config.InitializeStartScale;
            
            var seq = DOTween.Sequence();
            if (delay > 0f) seq.AppendInterval(delay);
            
            seq.Append(target.DOScale(originalScale * config.InitializeScaleUp, config.InitializeScaleUpDuration).SetEase(config.InitializeScaleUpEase));
            seq.Append(target.DOScale(originalScale * config.InitializeScaleDown, config.InitializeScaleDownDuration).SetEase(config.InitializeScaleDownEase));
            seq.Append(target.DOScale(originalScale * config.InitializeScaleBounce, config.InitializeScaleBounceDuration).SetEase(config.InitializeScaleBounceEase));
            seq.Append(target.DOScale(originalScale * config.InitializeScaleFinal, config.InitializeScaleFinalDuration).SetEase(config.InitializeScaleFinalEase));
            
            activeTweens.Add(seq);
        }
        
        public void StopAllAnimations()
        {
            foreach (var tween in activeTweens)
            {
                if (tween?.IsActive() == true) tween.Kill();
            }
            activeTweens.Clear();
        }
        
        private void OnDestroy()
        {
            StopAllAnimations();
        }
    }
}
