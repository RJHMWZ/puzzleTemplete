using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class ShapeView : MonoBehaviour
	{
		[Header("视觉设置")]
		[SerializeField]
		private float blockSpacing = 2f;

		[SerializeField]
		private float previewAlpha = 0.7f;

		[SerializeField]
		private bool useInvalidPlacementFeedback = false;

		[SerializeField]
		private Color invalidPlacementColor = new Color(1f, 0.3f, 0.3f, 1f);

		[SerializeField]
		[Range(0f, 1f)]
		private float invalidPlacementAlphaMultiplier = 1f;

		[Header("调试设置")]
		[SerializeField]
		private bool showDebugGizmos = true;

		[SerializeField]
		private Color gizmosValidColor = Color.green;

		[SerializeField]
		private Color gizmosInvalidColor = Color.red;

		[SerializeField]
		private float gizmosBoundsExpand = 0.1f;

		[SerializeField]
		private float boundsExpandX = 0f;

		[SerializeField]
		private float boundsExpandY = 0f;

		private Shape shape;

		private GridConfig gridConfig;

		private float cellSize;

		private bool isDragging;

		private bool isValidPlacement;

		private List<SpriteRenderer> blockRenderers = new List<SpriteRenderer>();

		private List<SpriteRenderer> blockBackgroundRenderers = new List<SpriteRenderer>();

		private List<Sprite> originalBlockSprites = new List<Sprite>();

		private bool hasReferenceImageOverlay;

		private Transform blocksContainer;

		private BlockViewPool blockViewPool;

		private bool isBeingDestroyed = false;

		public Shape Shape => shape;

		public bool IsDragging => isDragging;

		public bool IsValidPlacement => isValidPlacement;

		public bool HasReferenceImageOverlay => hasReferenceImageOverlay;

		private void Awake()
		{
			EnsureContainerExists();
		}

		public void Initialize(Shape shapeData, float size, GridConfig config = null, BlockViewPool pool = null)
		{
			shape = shapeData;
			gridConfig = config;
			cellSize = size;
			blockViewPool = pool;
			isDragging = false;
			isValidPlacement = true;
			EnsureContainerExists();
			CreateBlockRenderers();
			UpdateView();
		}

		private void EnsureContainerExists()
		{
			if (blocksContainer == null)
			{
				GameObject container = new GameObject("BlocksContainer");
				container.transform.SetParent(base.transform);
				container.transform.localPosition = Vector3.zero;
				blocksContainer = container.transform;
			}
		}

		private void CreateBlockRenderers()
		{
			ClearBlockRenderers();
			if (shape == null || shape.Blocks == null)
			{
				return;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			for (int i = 0; i < offsets.Length && i < shape.Blocks.Length; i++)
			{
				Block block = shape.Blocks[i];
				SpriteRenderer bgRenderer = null;
				if (block.IsValid && block.Type != null && block.Type.HasBackground)
				{
					bgRenderer = CreateBlockRenderer(360);
					bgRenderer.transform.SetParent(blocksContainer);
					Vector3 bgLocalPos = GetBlockLocalPosition(offsets[i]);
					bgLocalPos.z = 0.01f;
					bgRenderer.transform.localPosition = bgLocalPos;
					bgRenderer.sprite = block.Type.BackgroundSprite;
					ApplyBlockRendererScale(bgRenderer, bgRenderer.sprite);
					Color bgColor = Color.white;
					bgColor.a = 1f;
					bgRenderer.color = bgColor;
				}
				blockBackgroundRenderers.Add(bgRenderer);
				SpriteRenderer renderer = CreateBlockRenderer();
				renderer.transform.SetParent(blocksContainer);
				Vector3 localPos = GetBlockLocalPosition(offsets[i]);
				renderer.transform.localPosition = localPos;
				if (block.IsValid && block.Type != null)
				{
					if (block.Type.Sprite != null)
					{
						renderer.sprite = block.Type.Sprite;
						ApplyBlockRendererScale(renderer, renderer.sprite);
						Color color2 = Color.white;
						color2.a = 1f;
						renderer.color = color2;
					}
					else
					{
						renderer.sprite = CreateSquareSprite();
						ApplyBlockRendererScale(renderer, renderer.sprite);
						Color color = block.Type.Color;
						color.a = 1f;
						renderer.color = color;
					}
				}
				else
				{
					renderer.sprite = CreateSquareSprite();
					ApplyBlockRendererScale(renderer, renderer.sprite);
				}
				blockRenderers.Add(renderer);
			}
		}

		private SpriteRenderer CreateBlockRenderer(int sortingOrder = 361)
		{
			SpriteRenderer renderer;
			if (blockViewPool != null)
			{
				renderer = blockViewPool.Get();
				GameObject blockObj = renderer.gameObject;
			}
			else
			{
				GameObject blockObj = new GameObject("BlockRenderer");
				renderer = blockObj.AddComponent<SpriteRenderer>();
				renderer.sprite = CreateSquareSprite();
			}
			ApplyBlockRendererScale(renderer, renderer.sprite);
			renderer.sortingOrder = sortingOrder;
			return renderer;
		}

		private Vector2 GetResolvedBlockPixelSize()
		{
			float cellPixelSize = cellSize * 100f;
			if (gridConfig != null)
			{
				return gridConfig.GetResolvedBlockPixelSize(cellPixelSize);
			}
			float fallback = cellPixelSize * 0.9f;
			return new Vector2(fallback, fallback);
		}

		private void ApplyBlockRendererScale(SpriteRenderer renderer, Sprite sprite)
		{
			if (!(renderer == null))
			{
				SpriteUtils.ApplyPixelSize(renderer.transform, sprite, GetResolvedBlockPixelSize(), CreateSquareSprite());
			}
		}

		private void ClearBlockRenderers()
		{
			foreach (SpriteRenderer renderer in blockRenderers)
			{
				if (renderer == null)
				{
					continue;
				}
				renderer.color = Color.clear;
				renderer.enabled = false;
				if (blockViewPool != null && !IsBeingDestroyed() && renderer.gameObject != null)
				{
					try
					{
						blockViewPool.Return(renderer);
					}
					catch (Exception e2)
					{
						Debug.LogWarning("ShapeView: Failed to return renderer to pool: " + e2.Message);
						if (renderer.gameObject != null)
						{
							UnityEngine.Object.Destroy(renderer.gameObject);
						}
					}
				}
				else if (renderer.gameObject != null)
				{
					UnityEngine.Object.Destroy(renderer.gameObject);
				}
			}
			blockRenderers.Clear();
			foreach (SpriteRenderer renderer2 in blockBackgroundRenderers)
			{
				if (renderer2 == null)
				{
					continue;
				}
				renderer2.color = Color.clear;
				renderer2.enabled = false;
				if (blockViewPool != null && !IsBeingDestroyed() && renderer2.gameObject != null)
				{
					try
					{
						blockViewPool.Return(renderer2);
					}
					catch (Exception e)
					{
						Debug.LogWarning("ShapeView: Failed to return bg renderer to pool: " + e.Message);
						if (renderer2.gameObject != null)
						{
							UnityEngine.Object.Destroy(renderer2.gameObject);
						}
					}
				}
				else if (renderer2.gameObject != null)
				{
					UnityEngine.Object.Destroy(renderer2.gameObject);
				}
			}
			blockBackgroundRenderers.Clear();
		}

		private bool IsBeingDestroyed()
		{
			return isBeingDestroyed || this == null || base.gameObject == null;
		}

		private Vector3 GetBlockLocalPosition(Vector2Int offset)
		{
			float spacing = blockSpacing / 100f;
			float step = cellSize + spacing;
			return new Vector3((float)offset.x * step, (float)offset.y * step, 0f);
		}

		public void UpdateView()
		{
			if (shape == null)
			{
				return;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			for (int i = 0; i < blockRenderers.Count && i < offsets.Length; i++)
			{
				blockRenderers[i].transform.localPosition = GetBlockLocalPosition(offsets[i]);
				if (i < blockBackgroundRenderers.Count && blockBackgroundRenderers[i] != null)
				{
					Vector3 bgLocalPos = GetBlockLocalPosition(offsets[i]);
					bgLocalPos.z = 0.01f;
					blockBackgroundRenderers[i].transform.localPosition = bgLocalPos;
				}
				UpdateBlockColor(i);
			}
		}

		private void UpdateBlockColor(int index)
		{
			if (index >= blockRenderers.Count || index >= shape.Blocks.Length)
			{
				return;
			}
			Block block = shape.Blocks[index];
			Color color = ((block.IsValid && block.Type?.Sprite != null) ? Color.white : ((!block.IsValid || block.Type == null) ? Color.white : block.Type.Color));
			float currentAlpha = blockRenderers[index].color.a;
			currentAlpha = ((currentAlpha > 0f) ? currentAlpha : 1f);
			if (!isValidPlacement && useInvalidPlacementFeedback)
			{
				color = invalidPlacementColor;
				color.a = Mathf.Clamp01(currentAlpha * invalidPlacementAlphaMultiplier);
			}
			else
			{
				color.a = currentAlpha;
			}
			blockRenderers[index].color = color;
			if (index < blockBackgroundRenderers.Count && blockBackgroundRenderers[index] != null)
			{
				float bgAlpha = blockBackgroundRenderers[index].color.a;
				bgAlpha = ((bgAlpha > 0f) ? bgAlpha : 1f);
				Color bgColor;
				if (!isValidPlacement && useInvalidPlacementFeedback)
				{
					bgColor = invalidPlacementColor;
					bgColor.a = Mathf.Clamp01(bgAlpha * invalidPlacementAlphaMultiplier);
				}
				else
				{
					bgColor = Color.white;
					bgColor.a = bgAlpha;
				}
				blockBackgroundRenderers[index].color = bgColor;
			}
		}

		public void StartDrag()
		{
			isDragging = true;
			SetAlpha(1f);
		}

		public void EndDrag()
		{
			isDragging = false;
			SetAlpha(1f);
		}

		public void SetPosition(Vector3 worldPosition)
		{
			base.transform.position = worldPosition;
		}

		public void SetValidPlacement(bool valid)
		{
			if (isValidPlacement != valid)
			{
				isValidPlacement = valid;
				UpdateAllBlockColors();
			}
		}

		private void UpdateAllBlockColors()
		{
			for (int i = 0; i < blockRenderers.Count; i++)
			{
				UpdateBlockColor(i);
			}
		}

		private void SetAlpha(float alpha)
		{
			foreach (SpriteRenderer renderer2 in blockRenderers)
			{
				Color color2 = renderer2.color;
				color2.a = alpha;
				renderer2.color = color2;
			}
			foreach (SpriteRenderer renderer in blockBackgroundRenderers)
			{
				if (renderer != null)
				{
					Color color = renderer.color;
					color.a = alpha;
					renderer.color = color;
				}
			}
		}

		public void Rotate(int degrees)
		{
			if (shape != null)
			{
				shape.Rotate(degrees);
				UpdateView();
			}
		}

		public void SetCellSize(float size)
		{
			cellSize = size;
			foreach (SpriteRenderer renderer2 in blockRenderers)
			{
				ApplyBlockRendererScale(renderer2, renderer2.sprite);
			}
			foreach (SpriteRenderer renderer in blockBackgroundRenderers)
			{
				if (renderer != null)
				{
					ApplyBlockRendererScale(renderer, renderer.sprite);
				}
			}
			UpdateView();
		}

		public void SetBlockSpacing(float spacing)
		{
			blockSpacing = spacing;
			UpdateView();
		}

		public Vector2Int[] GetOccupiedOffsets()
		{
			if (shape == null)
			{
				return new Vector2Int[0];
			}
			return shape.GetRotatedOffsets();
		}

		public void Reset()
		{
			shape = null;
			gridConfig = null;
			isDragging = false;
			isValidPlacement = true;
			hasReferenceImageOverlay = false;
			originalBlockSprites.Clear();
			ClearBlockRenderers();
		}

		private Sprite CreateSquareSprite()
		{
			return SpriteUtils.GetSquareSprite();
		}

		public Vector2 GetBoundsExpand()
		{
			return new Vector2(boundsExpandX, boundsExpandY);
		}

		public List<SpriteRenderer> GetBlockRenderers()
		{
			return blockRenderers;
		}

		public void MarkReferenceImageOverlay()
		{
			if (hasReferenceImageOverlay)
			{
				return;
			}
			originalBlockSprites.Clear();
			foreach (SpriteRenderer renderer in blockRenderers)
			{
				originalBlockSprites.Add((renderer != null) ? renderer.sprite : null);
			}
			hasReferenceImageOverlay = true;
		}

		public void RestoreOriginalSprites()
		{
			if (!hasReferenceImageOverlay)
			{
				return;
			}
			for (int i = 0; i < blockRenderers.Count && i < originalBlockSprites.Count; i++)
			{
				if (blockRenderers[i] != null && originalBlockSprites[i] != null)
				{
					blockRenderers[i].sprite = originalBlockSprites[i];
					ApplyBlockRendererScale(blockRenderers[i], originalBlockSprites[i]);
				}
			}
			hasReferenceImageOverlay = false;
			originalBlockSprites.Clear();
			UpdateAllBlockColors();
		}

		public void SetActive(bool active)
		{
			base.gameObject.SetActive(active);
		}

		private void OnDestroy()
		{
			isBeingDestroyed = true;
			foreach (SpriteRenderer renderer2 in blockRenderers)
			{
				if (renderer2 != null && renderer2.gameObject != null)
				{
					UnityEngine.Object.Destroy(renderer2.gameObject);
				}
			}
			blockRenderers.Clear();
			foreach (SpriteRenderer renderer in blockBackgroundRenderers)
			{
				if (renderer != null && renderer.gameObject != null)
				{
					UnityEngine.Object.Destroy(renderer.gameObject);
				}
			}
			blockBackgroundRenderers.Clear();
		}
	}
}
