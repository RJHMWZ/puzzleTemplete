using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using DG.Tweening;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class BlockTransformFeedbackPlayer : FeedbackPlayer
	{
		public enum TransformOrder
		{
			LeftToRightTopToBottom,
			Random,
			CenterOut,
			OutToCenter
		}

		private struct CellInfo
		{
			public Vector2Int Position;

			public int Row;

			public int Col;

			public CellView CellView;
		}

		[Header("变换设置")]
		[Tooltip("目标 Sprite（所有方块将变成这个）")]
		[SerializeField]
		private Sprite targetSprite;

		[Tooltip("变换顺序")]
		[SerializeField]
		private TransformOrder transformOrder = TransformOrder.LeftToRightTopToBottom;

		[Header("目标 GridView")]
		[Tooltip("GridView 序号（-1 表示所有 GridView，0 表示第一个，以此类推）")]
		[SerializeField]
		private int gridViewIndex = 0;

		[Header("时间设置")]
		[Tooltip("每个方块之间的间隔时间")]
		[SerializeField]
		private float intervalPerBlock = 0.05f;

		[Tooltip("同一行内方块的间隔时间")]
		[SerializeField]
		private float intervalInRow = 0.03f;

		[Tooltip("不同行之间的间隔时间")]
		[SerializeField]
		private float intervalBetweenRows = 0.1f;

		[Header("动画设置")]
		[Tooltip("变换动画时长")]
		[SerializeField]
		private float transformDuration = 0.2f;

		[Tooltip("变换时的缩放效果")]
		[SerializeField]
		private float scaleEffect = 1.3f;

		[Tooltip("变换动画曲线")]
		[SerializeField]
		private Ease transformEase = Ease.OutBack;

		[Header("音效")]
		[Tooltip("单个方块变换音效")]
		[SerializeField]
		private AudioClip transformSound;

		[Tooltip("音量")]
		[Range(0f, 1f)]
		[SerializeField]
		private float volume = 0.5f;

		private AudioSource audioSource;

		private Coroutine currentCoroutine;

		private List<Tween> activeTweens = new List<Tween>();

		private void Awake()
		{
		}

		public override bool CanPlay(FeedbackContext context)
		{
			if (!base.CanPlay(context))
			{
				return false;
			}
			if (targetSprite == null)
			{
				return false;
			}
			return true;
		}

		public override void Play(FeedbackContext context)
		{
			StopCurrentAnimation();
			SceneInitializer sceneInit = SceneInitializer.Instance;
			if (sceneInit == null || sceneInit.GridViews == null || sceneInit.GridViews.Count == 0)
			{
				Debug.LogWarning("BlockTransformFeedbackPlayer: 找不到 GridView");
				return;
			}
			List<GridView> gridViews = sceneInit.GridViews;
			if (gridViewIndex < 0)
			{
				foreach (GridView gv in gridViews)
				{
					if (gv != null)
					{
						StartCoroutine(PlayTransformSequence(gv));
					}
				}
				return;
			}
			if (gridViewIndex < gridViews.Count)
			{
				GridView gridView = gridViews[gridViewIndex];
				if (gridView != null)
				{
					currentCoroutine = StartCoroutine(PlayTransformSequence(gridView));
				}
			}
			else
			{
				Debug.LogWarning($"BlockTransformFeedbackPlayer: GridView 序号 {gridViewIndex} 超出范围（共 {gridViews.Count} 个）");
			}
		}

		private IEnumerator PlayTransformSequence(GridView gridView)
		{
			List<CellInfo> cellsWithBlocks = GetCellsWithBlocks(gridView);
			if (cellsWithBlocks.Count == 0)
			{
				yield break;
			}
			List<CellInfo> sortedCells = SortCells(cellsWithBlocks, gridView);
			int lastRow = -1;
			foreach (CellInfo cellInfo in sortedCells)
			{
				float delay;
				if (transformOrder == TransformOrder.LeftToRightTopToBottom)
				{
					delay = ((lastRow == -1 || lastRow == cellInfo.Row) ? intervalInRow : intervalBetweenRows);
					lastRow = cellInfo.Row;
				}
				else
				{
					delay = intervalPerBlock;
				}
				if (delay > 0f)
				{
					yield return new WaitForSeconds(delay);
				}
				PlayBlockTransform(cellInfo.CellView);
			}
		}

		private void PlayBlockTransform(CellView cellView)
		{
			if (cellView == null)
			{
				return;
			}
			SpriteRenderer blockRenderer = cellView.GetBlockRenderer();
			if (!(blockRenderer == null) && blockRenderer.enabled)
			{
				if (transformSound != null)
				{
					SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(transformSound, volume);
				}
				Vector3 originalScale = blockRenderer.transform.localScale;
				Sequence seq = DOTween.Sequence();
				seq.Append(blockRenderer.transform.DOScale(originalScale * 0.5f, transformDuration * 0.3f).SetEase(Ease.InQuad));
				seq.AppendCallback(delegate
				{
					blockRenderer.sprite = targetSprite;
					blockRenderer.color = Color.white;
				});
				seq.Append(blockRenderer.transform.DOScale(originalScale * scaleEffect, transformDuration * 0.4f).SetEase(Ease.OutQuad));
				seq.Append(blockRenderer.transform.DOScale(originalScale, transformDuration * 0.3f).SetEase(transformEase));
				activeTweens.Add(seq);
			}
		}

		private List<CellInfo> GetCellsWithBlocks(GridView gridView)
		{
			List<CellInfo> result = new List<CellInfo>();
			Chessboard chessboard = gridView.Chessboard;
			if (chessboard?.Config == null)
			{
				return result;
			}
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					CellView cellView = gridView.GetCellView(pos);
					if (!(cellView == null))
					{
						SpriteRenderer blockRenderer = cellView.GetBlockRenderer();
						if (blockRenderer != null && blockRenderer.enabled)
						{
							result.Add(new CellInfo
							{
								Position = pos,
								Row = y,
								Col = x,
								CellView = cellView
							});
						}
					}
				}
			}
			return result;
		}

		private List<CellInfo> SortCells(List<CellInfo> cells, GridView gridView)
		{
			switch (transformOrder)
			{
			case TransformOrder.LeftToRightTopToBottom:
				cells.Sort(delegate(CellInfo a, CellInfo b)
				{
					int num = b.Row.CompareTo(a.Row);
					return (num != 0) ? num : a.Col.CompareTo(b.Col);
				});
				break;
			case TransformOrder.Random:
			{
				for (int i = cells.Count - 1; i > 0; i--)
				{
					int j = Random.Range(0, i + 1);
					CellInfo temp = cells[i];
					cells[i] = cells[j];
					cells[j] = temp;
				}
				break;
			}
			case TransformOrder.CenterOut:
			{
				Vector2 center = CalculateCenter(cells);
				cells.Sort(delegate(CellInfo a, CellInfo b)
				{
					float num2 = Vector2.Distance(new Vector2(a.Col, a.Row), center);
					float value = Vector2.Distance(new Vector2(b.Col, b.Row), center);
					return num2.CompareTo(value);
				});
				break;
			}
			case TransformOrder.OutToCenter:
			{
				Vector2 center2 = CalculateCenter(cells);
				cells.Sort(delegate(CellInfo a, CellInfo b)
				{
					float value2 = Vector2.Distance(new Vector2(a.Col, a.Row), center2);
					return Vector2.Distance(new Vector2(b.Col, b.Row), center2).CompareTo(value2);
				});
				break;
			}
			}
			return cells;
		}

		private Vector2 CalculateCenter(List<CellInfo> cells)
		{
			if (cells.Count == 0)
			{
				return Vector2.zero;
			}
			float sumX = 0f;
			float sumY = 0f;
			foreach (CellInfo cell in cells)
			{
				sumX += (float)cell.Col;
				sumY += (float)cell.Row;
			}
			return new Vector2(sumX / (float)cells.Count, sumY / (float)cells.Count);
		}

		private void StopCurrentAnimation()
		{
			if (currentCoroutine != null)
			{
				StopCoroutine(currentCoroutine);
				currentCoroutine = null;
			}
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
			StopCurrentAnimation();
		}
	}
}
