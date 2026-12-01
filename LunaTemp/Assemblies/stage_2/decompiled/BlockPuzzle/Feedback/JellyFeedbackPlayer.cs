using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using DG.Tweening;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class JellyFeedbackPlayer : FeedbackPlayer
	{
		[Header("果冻效果配置")]
		[SerializeField]
		private JellyEffectConfig config;

		[Header("Luna/WebGL 性能优化")]
		[Tooltip("最大同时播放的果冻动画数量（0=不限制）")]
		[SerializeField]
		private int maxConcurrentAnimations = 15;

		[Tooltip("大量方块时跳过动画的阈值")]
		[SerializeField]
		private int skipAnimationThreshold = 50;

		private List<Tween> activeTweens = new List<Tween>(32);

		private int currentAnimationCount = 0;

		public override void Play(FeedbackContext context)
		{
			if (config == null || context.GridView == null)
			{
				return;
			}
			if (context.EventType == GameEventType.ShapePlaced && context.Shape != null)
			{
				if (config.EnableOnPlace)
				{
					StartCoroutine(PlayOnPlacedShapeDelayed(context));
				}
			}
			else if (context.EventType == GameEventType.GridInitialized && config.EnableOnInitialize)
			{
				StartCoroutine(PlayOnAllBlocksDelayed(context));
			}
		}

		private IEnumerator PlayOnPlacedShapeDelayed(FeedbackContext context)
		{
			yield return null;
			PlayOnPlacedShape(context);
		}

		private IEnumerator PlayOnAllBlocksDelayed(FeedbackContext context)
		{
			yield return null;
			PlayOnAllBlocks(context);
		}

		private void PlayOnPlacedShape(FeedbackContext context)
		{
			GridView gridView = context.GridView;
			Shape shape = context.Shape;
			Vector2Int basePos = context.GridPosition;
			if (gridView == null || shape == null)
			{
				return;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			List<CellView> cellViews = new List<CellView>();
			Vector2Int[] array = offsets;
			foreach (Vector2Int offset in array)
			{
				CellView cellView = gridView.GetCellView(basePos + offset);
				if (cellView != null)
				{
					cellViews.Add(cellView);
				}
			}
			PlayJellyOnCells(cellViews, false);
		}

		private void PlayOnAllBlocks(FeedbackContext context)
		{
			GridView gridView = context.GridView;
			Chessboard chessboard = context.Chessboard;
			if (gridView == null || chessboard == null)
			{
				return;
			}
			List<CellView> cellsWithBlocks = new List<CellView>();
			for (int x = 0; x < chessboard.Config.Width; x++)
			{
				for (int y = 0; y < chessboard.Config.Height; y++)
				{
					Cell cell = chessboard.GetCell(new Vector2Int(x, y));
					if (cell != null && cell.CurrentBlock?.IsValid == true)
					{
						CellView cellView = gridView.GetCellView(new Vector2Int(x, y));
						if (cellView != null)
						{
							cellsWithBlocks.Add(cellView);
						}
					}
				}
			}
			PlayJellyOnCells(cellsWithBlocks, true);
		}

		private void PlayJellyOnCells(List<CellView> cells, bool useInitializeSettings)
		{
			if (cells == null || config == null || cells.Count > skipAnimationThreshold)
			{
				return;
			}
			int animationsToPlay = ((maxConcurrentAnimations > 0) ? Mathf.Min(cells.Count, maxConcurrentAnimations) : cells.Count);
			for (int i = 0; i < animationsToPlay; i++)
			{
				SpriteRenderer blockRenderer = cells[i]?.GetBlockRenderer();
				if (!(blockRenderer == null) && blockRenderer.enabled)
				{
					float delay = ((!useInitializeSettings) ? ((float)i * config.DelayBetweenBlocks) : (config.InitializeSyncAll ? config.InitializeStartDelay : (config.InitializeStartDelay + (float)i * config.InitializeDelayBetweenBlocks)));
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
		}

		private void PlayJellyEffect(Transform target, float delay, bool useInitializeSettings)
		{
			if (!(target == null) && !(config == null))
			{
				Vector3 originalScale = target.localScale;
				Sequence seq = DOTween.Sequence();
				if (delay > 0f)
				{
					seq.AppendInterval(delay);
				}
				seq.Append(target.DOScale(originalScale * config.ScaleUp, config.ScaleUpDuration).SetEase(config.ScaleUpEase));
				seq.Append(target.DOScale(originalScale * config.ScaleDown, config.ScaleDownDuration).SetEase(config.ScaleDownEase));
				seq.Append(target.DOScale(originalScale * config.ScaleBounce, config.ScaleBounceDuration).SetEase(config.ScaleBounceEase));
				seq.Append(target.DOScale(originalScale * config.ScaleFinal, config.ScaleFinalDuration).SetEase(config.ScaleFinalEase));
				activeTweens.Add(seq);
			}
		}

		private void PlayJellyWithInitializeSettings(Transform target, float delay)
		{
			if (!(target == null) && !(config == null))
			{
				Vector3 originalScale = target.localScale;
				target.localScale = originalScale * config.InitializeStartScale;
				Sequence seq = DOTween.Sequence();
				if (delay > 0f)
				{
					seq.AppendInterval(delay);
				}
				seq.Append(target.DOScale(originalScale * config.InitializeScaleUp, config.InitializeScaleUpDuration).SetEase(config.InitializeScaleUpEase));
				seq.Append(target.DOScale(originalScale * config.InitializeScaleDown, config.InitializeScaleDownDuration).SetEase(config.InitializeScaleDownEase));
				seq.Append(target.DOScale(originalScale * config.InitializeScaleBounce, config.InitializeScaleBounceDuration).SetEase(config.InitializeScaleBounceEase));
				seq.Append(target.DOScale(originalScale * config.InitializeScaleFinal, config.InitializeScaleFinalDuration).SetEase(config.InitializeScaleFinalEase));
				activeTweens.Add(seq);
			}
		}

		public void StopAllAnimations()
		{
			foreach (Tween tween in activeTweens)
			{
				if (tween != null && tween.IsActive())
				{
					tween.Kill();
				}
			}
			activeTweens.Clear();
		}

		private void OnDestroy()
		{
			StopAllAnimations();
		}
	}
}
