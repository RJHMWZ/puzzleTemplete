using System.Collections.Generic;
using BlockPuzzle.Core;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class GridView : MonoBehaviour
	{
		[Header("引用")]
		[SerializeField]
		private Transform cellContainer;

		[SerializeField]
		private SpriteRenderer backgroundRenderer;

		[Header("预制体")]
		[SerializeField]
		private CellView cellViewPrefab;

		[Header("视觉设置")]
		[SerializeField]
		private Color backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f);

		[SerializeField]
		private Color gridLineColor = new Color(0.3f, 0.3f, 0.3f, 1f);

		private Chessboard chessboard;

		private CellView[,] cellViews;

		private bool queueBlockShadowEnabled;

		private Color queueBlockShadowColor;

		private Vector2 queueBlockShadowOffset;

		private float queueBlockShadowScale = 1f;

		private int queueBlockShadowSortingOrder = 1;

		private bool queueRefillAnimationEnabled;

		private float queueRefillStartScale = 0.2f;

		private float queueRefillAnimationDuration = 0.28f;

		private CellViewPool cellViewPool;

		private Vector2 backgroundImageScale = Vector2.one;

		private bool emptyShapeSlotBackgroundHidden;

		public Chessboard Chessboard => chessboard;

		public float CellSize => (chessboard?.ActualCellSize ?? 50f) / 100f;

		public float CellSpacing => (chessboard?.Config?.CellSpacing ?? 2f) / 100f;

		public void ConfigureShapeQueueVisuals(bool shadowEnabled, Color shadowColor, Vector2 shadowOffset, float shadowScale, int shadowSortingOrder, bool refillAnimationEnabled, float refillStartScale, float refillAnimationDuration)
		{
			queueBlockShadowEnabled = shadowEnabled;
			queueBlockShadowColor = shadowColor;
			queueBlockShadowOffset = shadowOffset;
			queueBlockShadowScale = Mathf.Max(0.01f, shadowScale);
			queueBlockShadowSortingOrder = shadowSortingOrder;
			queueRefillAnimationEnabled = refillAnimationEnabled;
			queueRefillStartScale = Mathf.Clamp(refillStartScale, 0.01f, 1f);
			queueRefillAnimationDuration = Mathf.Max(0.01f, refillAnimationDuration);
			if (cellViews == null)
			{
				return;
			}
			CellView[,] array = cellViews;
			int upperBound = array.GetUpperBound(0);
			int upperBound2 = array.GetUpperBound(1);
			for (int i = array.GetLowerBound(0); i <= upperBound; i++)
			{
				for (int j = array.GetLowerBound(1); j <= upperBound2; j++)
				{
					array[i, j]?.ConfigureQueueBlockShadow(queueBlockShadowEnabled, queueBlockShadowColor, queueBlockShadowOffset, queueBlockShadowScale, queueBlockShadowSortingOrder);
				}
			}
		}

		public void Initialize(Chessboard board, CellViewPool pool = null)
		{
			if (cellViews != null)
			{
				CleanupCellViews();
			}
			chessboard = board;
			cellViewPool = pool;
			if (chessboard == null || chessboard.Config == null)
			{
				Debug.LogError("GridView: Cannot initialize with null chessboard or config");
				return;
			}
			EnsureContainerExists();
			CreateCellViews();
			RenderBackground();
			RenderAllCells();
		}

		public void SetEmptyShapeSlotBackgroundHidden(bool hidden)
		{
			emptyShapeSlotBackgroundHidden = hidden;
			if (hidden && backgroundRenderer != null && backgroundRenderer.sprite != null)
			{
				backgroundRenderer.color = Color.clear;
			}
		}

		public void SetBackgroundSprite(Sprite sprite, Vector2 imageScale = default(Vector2))
		{
			if (!(backgroundRenderer == null))
			{
				backgroundRenderer.sortingOrder = 5;
				if (imageScale != default(Vector2) || sprite == null)
				{
					backgroundImageScale = ((imageScale == default(Vector2)) ? Vector2.one : imageScale);
				}
				if (sprite != null)
				{
					emptyShapeSlotBackgroundHidden = false;
					backgroundRenderer.sprite = sprite;
					backgroundRenderer.color = Color.white;
					backgroundRenderer.drawMode = SpriteDrawMode.Simple;
				}
				else
				{
					backgroundRenderer.sprite = CreateSquareSprite();
					backgroundRenderer.color = (emptyShapeSlotBackgroundHidden ? Color.clear : backgroundColor);
					backgroundRenderer.drawMode = SpriteDrawMode.Simple;
				}
				UpdateBackgroundSize();
			}
		}

		public void SetBackgroundColor(Color color)
		{
			backgroundColor = color;
			if (backgroundRenderer != null)
			{
				backgroundRenderer.color = color;
			}
		}

		private void CleanupCellViews()
		{
			if (cellViews == null)
			{
				return;
			}
			int width = cellViews.GetLength(0);
			int height = cellViews.GetLength(1);
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					if (cellViews[x, y] != null)
					{
						if (cellViewPool != null)
						{
							cellViewPool.Return(cellViews[x, y]);
						}
						else
						{
							Object.Destroy(cellViews[x, y].gameObject);
						}
					}
				}
			}
			cellViews = null;
		}

		private void EnsureContainerExists()
		{
			if (cellContainer == null)
			{
				GameObject container = new GameObject("CellContainer");
				container.transform.SetParent(base.transform);
				container.transform.localPosition = Vector3.zero;
				cellContainer = container.transform;
			}
		}

		private void CreateCellViews()
		{
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			cellViews = new CellView[width, height];
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					CellView cellView = CreateCellView();
					cellView.transform.SetParent(cellContainer);
					cellView.transform.localPosition = GetCellWorldPosition(x, y);
					cellView.ConfigureQueueBlockShadow(queueBlockShadowEnabled, queueBlockShadowColor, queueBlockShadowOffset, queueBlockShadowScale, queueBlockShadowSortingOrder);
					cellView.Initialize(chessboard.Cells[x, y], CellSize, chessboard.Config);
					cellViews[x, y] = cellView;
				}
			}
		}

		private CellView CreateCellView()
		{
			if (cellViewPool != null)
			{
				CellView pooled = cellViewPool.Get();
				if (pooled != null)
				{
					return pooled;
				}
			}
			if (cellViewPrefab != null)
			{
				return Object.Instantiate(cellViewPrefab);
			}
			GameObject cellObj = new GameObject("CellView");
			return cellObj.AddComponent<CellView>();
		}

		private void RenderBackground()
		{
			if (backgroundRenderer == null)
			{
				GameObject bgObj = new GameObject("Background");
				bgObj.transform.SetParent(base.transform);
				bgObj.transform.localPosition = new Vector3(0f, 0f, 0.1f);
				backgroundRenderer = bgObj.AddComponent<SpriteRenderer>();
				backgroundRenderer.sprite = CreateSquareSprite();
			}
			else if (backgroundRenderer.sprite == null)
			{
				backgroundRenderer.sprite = CreateSquareSprite();
				backgroundRenderer.drawMode = SpriteDrawMode.Simple;
			}
			backgroundRenderer.color = (emptyShapeSlotBackgroundHidden ? Color.clear : backgroundColor);
			backgroundRenderer.sortingOrder = 5;
			backgroundRenderer.transform.localPosition = new Vector3(0f, 0f, 0.1f);
			UpdateBackgroundSize();
		}

		private void UpdateBackgroundSize()
		{
			if (!(backgroundRenderer == null) && chessboard != null && !(chessboard.Config == null))
			{
				float cellSize = CellSize;
				float spacing = CellSpacing;
				int width = chessboard.Config.Width;
				int height = chessboard.Config.Height;
				float totalWidth = (float)width * cellSize + (float)(width - 1) * spacing + 0.1f;
				float totalHeight = (float)height * cellSize + (float)(height - 1) * spacing + 0.1f;
				if (backgroundRenderer.drawMode == SpriteDrawMode.Sliced || backgroundRenderer.drawMode == SpriteDrawMode.Tiled)
				{
					backgroundRenderer.size = new Vector2(totalWidth, totalHeight);
					backgroundRenderer.transform.localScale = new Vector3(backgroundImageScale.x, backgroundImageScale.y, 1f);
					return;
				}
				Vector2 spriteSize = ((backgroundRenderer.sprite != null) ? ((Vector2)backgroundRenderer.sprite.bounds.size) : Vector2.one);
				float spriteWidth = ((spriteSize.x > Mathf.Epsilon) ? spriteSize.x : 1f);
				float spriteHeight = ((spriteSize.y > Mathf.Epsilon) ? spriteSize.y : 1f);
				backgroundRenderer.transform.localScale = new Vector3(totalWidth / spriteWidth * backgroundImageScale.x, totalHeight / spriteHeight * backgroundImageScale.y, 1f);
			}
		}

		private void RenderAllCells()
		{
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					cellViews[x, y].UpdateView();
				}
			}
		}

		public void UpdateDirtyCells()
		{
			if (chessboard == null || cellViews == null || !chessboard.HasDirtyCells())
			{
				return;
			}
			foreach (Vector2Int pos in chessboard.GetDirtyCells())
			{
				if (IsValidCellPosition(pos))
				{
					cellViews[pos.x, pos.y].UpdateView();
				}
			}
			chessboard.ClearDirtyFlags();
		}

		public void PlayQueueRefillPopEffect()
		{
			if (!queueRefillAnimationEnabled || chessboard == null || cellViews == null)
			{
				return;
			}
			for (int x = 0; x < cellViews.GetLength(0); x++)
			{
				for (int y = 0; y < cellViews.GetLength(1); y++)
				{
					CellView cellView = cellViews[x, y];
					if (cellView?.Cell != null && cellView.Cell.CurrentBlock.HasValue && cellView.Cell.CurrentBlock.Value.IsValid)
					{
						cellView.UpdateView();
						cellView.PlayQueueRefillPopAnimation(queueRefillStartScale, queueRefillAnimationDuration);
					}
				}
			}
		}

		public void RefreshAll()
		{
			if (chessboard == null)
			{
				return;
			}
			if (cellViews == null)
			{
				Initialize(chessboard, cellViewPool);
				return;
			}
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			float cellSize = CellSize;
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					CellView cellView = cellViews[x, y];
					if (cellView != null)
					{
						cellView.transform.localPosition = GetCellWorldPosition(x, y);
						cellView.SetSize(cellSize);
						cellView.UpdateView();
					}
				}
			}
			RenderBackground();
			chessboard.ClearDirtyFlags();
		}

		public Vector3 GetCellWorldPosition(int x, int y)
		{
			float cellSize = CellSize;
			float spacing = CellSpacing;
			float step = cellSize + spacing;
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			float offsetX = (float)(width - 1) * step / 2f;
			float offsetY = (float)(height - 1) * step / 2f;
			float posX = (float)x * step - offsetX;
			float posY = (float)y * step - offsetY;
			return new Vector3(posX, posY, 0f);
		}

		public Vector3 GetCellWorldPosition(Vector2Int gridPos)
		{
			return GetCellWorldPosition(gridPos.x, gridPos.y);
		}

		public Vector2Int WorldToGridPosition(Vector3 worldPos)
		{
			Vector3 localPos = base.transform.InverseTransformPoint(worldPos);
			float cellSize = CellSize;
			float spacing = CellSpacing;
			float step = cellSize + spacing;
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			float offsetX = (float)(width - 1) * step / 2f;
			float offsetY = (float)(height - 1) * step / 2f;
			int x = Mathf.RoundToInt((localPos.x + offsetX) / step);
			int y = Mathf.RoundToInt((localPos.y + offsetY) / step);
			return new Vector2Int(x, y);
		}

		public bool IsValidCellPosition(Vector2Int pos)
		{
			return chessboard != null && chessboard.IsValidPosition(pos) && cellViews != null && pos.x < cellViews.GetLength(0) && pos.y < cellViews.GetLength(1);
		}

		public CellView GetCellView(Vector2Int pos)
		{
			if (!IsValidCellPosition(pos))
			{
				return null;
			}
			return cellViews[pos.x, pos.y];
		}

		public void HighlightCells(IEnumerable<Vector2Int> positions, bool highlight)
		{
			foreach (Vector2Int pos in positions)
			{
				if (IsValidCellPosition(pos))
				{
					cellViews[pos.x, pos.y].SetHighlight(highlight);
				}
			}
		}

		public void ClearAllHighlights()
		{
			if (cellViews == null)
			{
				return;
			}
			int width = cellViews.GetLength(0);
			int height = cellViews.GetLength(1);
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					cellViews[x, y].SetHighlight(false);
				}
			}
		}

		public void ClearAllPreviews()
		{
			if (cellViews == null)
			{
				return;
			}
			int width = cellViews.GetLength(0);
			int height = cellViews.GetLength(1);
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					cellViews[x, y].HidePreview();
				}
			}
		}

		private Sprite CreateSquareSprite()
		{
			return SpriteUtils.GetSquareSprite();
		}

		public void Cleanup()
		{
			if (cellViews == null)
			{
				return;
			}
			int width = cellViews.GetLength(0);
			int height = cellViews.GetLength(1);
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					if (cellViews[x, y] != null)
					{
						if (cellViewPool != null)
						{
							cellViewPool.Return(cellViews[x, y]);
						}
						else
						{
							Object.Destroy(cellViews[x, y].gameObject);
						}
					}
				}
			}
			cellViews = null;
		}

		private void OnDestroy()
		{
			Cleanup();
		}
	}
}
