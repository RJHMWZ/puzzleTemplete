using System.Collections;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class CellView : MonoBehaviour
	{
		[Header("视觉设置")]
		[SerializeField]
		private Color emptyColor = new Color(0.4f, 0.4f, 0.4f, 1f);

		[SerializeField]
		private Color unavailableColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);

		[SerializeField]
		private Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);

		[SerializeField]
		private Color highlightColor = new Color(0.8f, 0.8f, 0.2f, 0.5f);

		[Header("预览设置")]
		[SerializeField]
		private float previewAlpha = 0.5f;

		private SpriteRenderer cellRenderer;

		private SpriteRenderer blockRenderer;

		private SpriteRenderer queueBlockShadowRenderer;

		private SpriteRenderer blockBackgroundRenderer;

		private Transform blockVisualContainer;

		private Coroutine queueRefillAnimationCoroutine;

		private SpriteRenderer highlightRenderer;

		private SpriteRenderer previewRenderer;

		private SpriteRenderer previewBackgroundRenderer;

		private Cell cell;

		private GridConfig gridConfig;

		private float cellSize;

		private bool isHighlighted;

		private bool isShowingPreview;

		private bool queueBlockShadowEnabled;

		private Color queueBlockShadowColor;

		private Vector2 queueBlockShadowOffset;

		private float queueBlockShadowScale = 1f;

		private int queueBlockShadowSortingOrder = 1;

		private Sprite cachedSquareSprite;

		public Cell Cell => cell;

		public bool IsHighlighted => isHighlighted;

		public bool IsShowingPreview => isShowingPreview;

		private void Awake()
		{
			EnsureRenderersExist();
		}

		public void Initialize(Cell cellData, float size, GridConfig config)
		{
			cell = cellData;
			gridConfig = config;
			cellSize = size;
			if (cachedSquareSprite == null)
			{
				cachedSquareSprite = CreateSquareSprite();
			}
			EnsureRenderersExist();
			SetupRenderers();
			UpdateView();
		}

		private void EnsureRenderersExist()
		{
			if (blockVisualContainer == null)
			{
				Transform existing = base.transform.Find("BlockVisualContainer");
				if (existing != null)
				{
					blockVisualContainer = existing;
				}
				else
				{
					GameObject containerObject = new GameObject("BlockVisualContainer");
					containerObject.transform.SetParent(base.transform, false);
					blockVisualContainer = containerObject.transform;
				}
				blockVisualContainer.localPosition = Vector3.zero;
				blockVisualContainer.localRotation = Quaternion.identity;
				blockVisualContainer.localScale = Vector3.one;
			}
			if (cellRenderer == null)
			{
				GameObject cellObj = new GameObject("CellBackground");
				cellObj.transform.SetParent(base.transform);
				cellObj.transform.localPosition = Vector3.zero;
				cellRenderer = cellObj.AddComponent<SpriteRenderer>();
				cellRenderer.sprite = CreateSquareSprite();
				cellRenderer.sortingOrder = 0;
			}
			if (blockRenderer == null)
			{
				GameObject blockObj = new GameObject("Block");
				blockObj.transform.SetParent(base.transform);
				blockObj.transform.localPosition = new Vector3(0f, 0f, -0.1f);
				blockRenderer = blockObj.AddComponent<SpriteRenderer>();
				blockRenderer.sprite = CreateSquareSprite();
				blockRenderer.sortingOrder = 30;
			}
			blockRenderer.transform.SetParent(blockVisualContainer, true);
			if (blockBackgroundRenderer == null)
			{
				GameObject blockBgObj = new GameObject("BlockBackground");
				blockBgObj.transform.SetParent(base.transform);
				blockBgObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
				blockBackgroundRenderer = blockBgObj.AddComponent<SpriteRenderer>();
				blockBackgroundRenderer.sprite = CreateSquareSprite();
				blockBackgroundRenderer.sortingOrder = 20;
				blockBackgroundRenderer.enabled = false;
			}
			blockBackgroundRenderer.transform.SetParent(blockVisualContainer, true);
			if (queueBlockShadowRenderer == null)
			{
				GameObject shadowObject = new GameObject("QueueBlockShadow");
				shadowObject.transform.SetParent(blockVisualContainer, false);
				queueBlockShadowRenderer = shadowObject.AddComponent<SpriteRenderer>();
				queueBlockShadowRenderer.sprite = CreateSquareSprite();
				queueBlockShadowRenderer.enabled = false;
			}
			if (previewRenderer == null)
			{
				GameObject previewObj = new GameObject("Preview");
				previewObj.transform.SetParent(base.transform);
				previewObj.transform.localPosition = new Vector3(0f, 0f, -0.15f);
				previewRenderer = previewObj.AddComponent<SpriteRenderer>();
				previewRenderer.sprite = CreateSquareSprite();
				previewRenderer.sortingOrder = 50;
				previewRenderer.enabled = false;
			}
			if (previewBackgroundRenderer == null)
			{
				GameObject previewBgObj = new GameObject("PreviewBackground");
				previewBgObj.transform.SetParent(base.transform);
				previewBgObj.transform.localPosition = new Vector3(0f, 0f, -0.12f);
				previewBackgroundRenderer = previewBgObj.AddComponent<SpriteRenderer>();
				previewBackgroundRenderer.sprite = CreateSquareSprite();
				previewBackgroundRenderer.sortingOrder = 40;
				previewBackgroundRenderer.enabled = false;
			}
			if (highlightRenderer == null)
			{
				GameObject highlightObj = new GameObject("Highlight");
				highlightObj.transform.SetParent(base.transform);
				highlightObj.transform.localPosition = new Vector3(0f, 0f, -0.2f);
				highlightRenderer = highlightObj.AddComponent<SpriteRenderer>();
				highlightRenderer.sprite = CreateSquareSprite();
				highlightRenderer.sortingOrder = 60;
				highlightRenderer.enabled = false;
			}
		}

		private void SetupRenderers()
		{
			float scale = cellSize;
			cellRenderer.transform.localScale = new Vector3(scale, scale, 1f);
			ApplyBlockRendererScale(blockRenderer, blockRenderer.sprite);
			ApplyBlockRendererScale(blockBackgroundRenderer, blockBackgroundRenderer.sprite);
			ApplyBlockRendererScale(queueBlockShadowRenderer, queueBlockShadowRenderer.sprite);
			ApplyBlockRendererScale(previewRenderer, previewRenderer.sprite);
			ApplyBlockRendererScale(previewBackgroundRenderer, previewBackgroundRenderer.sprite);
			highlightRenderer.transform.localScale = new Vector3(scale, scale, 1f);
			highlightRenderer.color = highlightColor;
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

		public void ApplyBlockRendererScale(SpriteRenderer renderer, Sprite sprite)
		{
			if (!(renderer == null))
			{
				SpriteUtils.ApplyPixelSize(renderer.transform, sprite, GetResolvedBlockPixelSize(), cachedSquareSprite);
			}
		}

		public void UpdateView()
		{
			if (cell != null)
			{
				UpdateCellBackground();
				UpdateBlockDisplay();
			}
		}

		private void UpdateCellBackground()
		{
			switch (cell.State)
			{
			case CellState.Available:
				cellRenderer.color = emptyColor;
				cellRenderer.enabled = true;
				break;
			case CellState.Unavailable:
				cellRenderer.color = unavailableColor;
				cellRenderer.enabled = true;
				break;
			case CellState.Locked:
				cellRenderer.color = lockedColor;
				cellRenderer.enabled = true;
				break;
			}
		}

		private void UpdateBlockDisplay()
		{
			bool showQueueShadow = queueBlockShadowEnabled && gridConfig != null && gridConfig.AllowRemoveShape && cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid;
			if (cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
			{
				Block block = cell.CurrentBlock.Value;
				if (block.Type != null)
				{
					if (block.Type.Sprite != null)
					{
						if (blockRenderer.sprite != block.Type.Sprite)
						{
							blockRenderer.sprite = block.Type.Sprite;
						}
						ApplyBlockRendererScale(blockRenderer, blockRenderer.sprite);
						blockRenderer.color = Color.white;
					}
					else
					{
						if (blockRenderer.sprite != cachedSquareSprite)
						{
							blockRenderer.sprite = cachedSquareSprite;
						}
						ApplyBlockRendererScale(blockRenderer, blockRenderer.sprite);
						blockRenderer.color = block.Type.Color;
					}
					if (block.Type.HasBackground)
					{
						if (blockBackgroundRenderer.sprite != block.Type.BackgroundSprite)
						{
							blockBackgroundRenderer.sprite = block.Type.BackgroundSprite;
						}
						ApplyBlockRendererScale(blockBackgroundRenderer, blockBackgroundRenderer.sprite);
						blockBackgroundRenderer.color = Color.white;
						if (!blockBackgroundRenderer.enabled)
						{
							blockBackgroundRenderer.enabled = true;
						}
					}
					else if (blockBackgroundRenderer.enabled)
					{
						blockBackgroundRenderer.enabled = false;
					}
				}
				else
				{
					if (blockRenderer.sprite != cachedSquareSprite)
					{
						blockRenderer.sprite = cachedSquareSprite;
					}
					ApplyBlockRendererScale(blockRenderer, blockRenderer.sprite);
					blockRenderer.color = Color.white;
					if (blockBackgroundRenderer.enabled)
					{
						blockBackgroundRenderer.enabled = false;
					}
				}
				if (block.IsSelected)
				{
					blockRenderer.color = Color.Lerp(blockRenderer.color, Color.white, 0.3f);
				}
				if (!blockRenderer.enabled)
				{
					blockRenderer.enabled = true;
				}
			}
			else
			{
				if (blockRenderer.enabled)
				{
					blockRenderer.enabled = false;
					blockRenderer.color = Color.clear;
				}
				if (blockBackgroundRenderer.enabled)
				{
					blockBackgroundRenderer.enabled = false;
					blockBackgroundRenderer.color = Color.clear;
				}
			}
			UpdateQueueBlockShadow(showQueueShadow);
		}

		public void ConfigureQueueBlockShadow(bool enabled, Color color, Vector2 offset, float scale, int sortingOrder)
		{
			queueBlockShadowEnabled = enabled;
			queueBlockShadowColor = color;
			queueBlockShadowOffset = offset;
			queueBlockShadowScale = Mathf.Max(0.01f, scale);
			queueBlockShadowSortingOrder = sortingOrder;
			if (cell != null)
			{
				EnsureRenderersExist();
				UpdateBlockDisplay();
			}
		}

		private void UpdateQueueBlockShadow(bool visible)
		{
			if (!(queueBlockShadowRenderer == null))
			{
				queueBlockShadowRenderer.enabled = visible;
				if (visible)
				{
					queueBlockShadowRenderer.sprite = cachedSquareSprite ?? CreateSquareSprite();
					queueBlockShadowRenderer.sortingOrder = queueBlockShadowSortingOrder;
					ApplyBlockRendererScale(queueBlockShadowRenderer, queueBlockShadowRenderer.sprite);
					queueBlockShadowRenderer.transform.localPosition = new Vector3(queueBlockShadowOffset.x / 100f, queueBlockShadowOffset.y / 100f, 0.02f);
					Vector3 shadowScale = queueBlockShadowRenderer.transform.localScale;
					queueBlockShadowRenderer.transform.localScale = new Vector3(shadowScale.x * queueBlockShadowScale, shadowScale.y * queueBlockShadowScale, 1f);
					queueBlockShadowRenderer.color = queueBlockShadowColor;
				}
			}
		}

		public void PlayQueueRefillPopAnimation(float startScale, float duration)
		{
			if (!(blockVisualContainer == null) && !(blockRenderer == null) && blockRenderer.enabled)
			{
				if (queueRefillAnimationCoroutine != null)
				{
					StopCoroutine(queueRefillAnimationCoroutine);
				}
				startScale = Mathf.Clamp(startScale, 0.01f, 1f);
				duration = Mathf.Max(0.01f, duration);
				blockVisualContainer.localScale = Vector3.one * startScale;
				queueRefillAnimationCoroutine = StartCoroutine(PlayQueueRefillPopCoroutine(startScale, duration));
			}
		}

		private IEnumerator PlayQueueRefillPopCoroutine(float startScale, float duration)
		{
			float elapsed = 0f;
			while (elapsed < duration)
			{
				elapsed += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(elapsed / duration);
				float inverse = t - 1f;
				float eased = 1f + 2.70158f * inverse * inverse * inverse + 1.70158f * inverse * inverse;
				blockVisualContainer.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, eased);
				yield return null;
			}
			if (blockVisualContainer != null)
			{
				blockVisualContainer.localScale = Vector3.one;
			}
			queueRefillAnimationCoroutine = null;
		}

		public void ShowPreview(BlockTypeData blockType)
		{
			if (blockType == null)
			{
				HidePreview();
				return;
			}
			isShowingPreview = true;
			previewRenderer.enabled = true;
			if (blockType.Sprite != null)
			{
				previewRenderer.sprite = blockType.Sprite;
				ApplyBlockRendererScale(previewRenderer, previewRenderer.sprite);
				previewRenderer.color = new Color(1f, 1f, 1f, previewAlpha);
			}
			else
			{
				previewRenderer.sprite = cachedSquareSprite;
				ApplyBlockRendererScale(previewRenderer, previewRenderer.sprite);
				Color previewColor = blockType.Color;
				previewColor.a = previewAlpha;
				previewRenderer.color = previewColor;
			}
			if (blockType.HasBackground)
			{
				previewBackgroundRenderer.sprite = blockType.BackgroundSprite;
				ApplyBlockRendererScale(previewBackgroundRenderer, previewBackgroundRenderer.sprite);
				previewBackgroundRenderer.color = new Color(1f, 1f, 1f, previewAlpha);
				previewBackgroundRenderer.enabled = true;
			}
			else
			{
				previewBackgroundRenderer.enabled = false;
			}
		}

		public void ShowPreview(Color color)
		{
			isShowingPreview = true;
			previewRenderer.enabled = true;
			previewRenderer.sprite = cachedSquareSprite;
			ApplyBlockRendererScale(previewRenderer, previewRenderer.sprite);
			Color previewColor = color;
			previewColor.a = previewAlpha;
			previewRenderer.color = previewColor;
		}

		public void HidePreview()
		{
			isShowingPreview = false;
			previewRenderer.enabled = false;
			previewBackgroundRenderer.enabled = false;
		}

		public void SetPreviewAlpha(float alpha)
		{
			previewAlpha = Mathf.Clamp01(alpha);
			if (isShowingPreview && previewRenderer != null)
			{
				Color c = previewRenderer.color;
				c.a = previewAlpha;
				previewRenderer.color = c;
			}
		}

		public void SetHighlight(bool highlight)
		{
			isHighlighted = highlight;
			highlightRenderer.enabled = highlight;
		}

		public void SetHighlightColor(Color color)
		{
			highlightColor = color;
			if (highlightRenderer != null)
			{
				highlightRenderer.color = color;
			}
		}

		public void Reset()
		{
			cell = null;
			gridConfig = null;
			isHighlighted = false;
			isShowingPreview = false;
			if (queueRefillAnimationCoroutine != null)
			{
				StopCoroutine(queueRefillAnimationCoroutine);
				queueRefillAnimationCoroutine = null;
			}
			if (blockVisualContainer != null)
			{
				blockVisualContainer.localScale = Vector3.one;
			}
			if (cellRenderer != null)
			{
				cellRenderer.color = emptyColor;
			}
			if (blockRenderer != null)
			{
				blockRenderer.enabled = false;
				blockRenderer.sprite = CreateSquareSprite();
				ApplyBlockRendererScale(blockRenderer, blockRenderer.sprite);
				blockRenderer.color = Color.clear;
			}
			if (blockBackgroundRenderer != null)
			{
				blockBackgroundRenderer.enabled = false;
				blockBackgroundRenderer.sprite = CreateSquareSprite();
				ApplyBlockRendererScale(blockBackgroundRenderer, blockBackgroundRenderer.sprite);
				blockBackgroundRenderer.color = Color.clear;
			}
			if (queueBlockShadowRenderer != null)
			{
				queueBlockShadowRenderer.enabled = false;
				queueBlockShadowRenderer.color = Color.clear;
				queueBlockShadowRenderer.transform.localScale = Vector3.one;
			}
			if (previewRenderer != null)
			{
				previewRenderer.enabled = false;
				previewRenderer.sprite = CreateSquareSprite();
				ApplyBlockRendererScale(previewRenderer, previewRenderer.sprite);
				previewRenderer.color = Color.clear;
			}
			if (previewBackgroundRenderer != null)
			{
				previewBackgroundRenderer.enabled = false;
				previewBackgroundRenderer.sprite = CreateSquareSprite();
				ApplyBlockRendererScale(previewBackgroundRenderer, previewBackgroundRenderer.sprite);
				previewBackgroundRenderer.color = Color.clear;
			}
			if (highlightRenderer != null)
			{
				highlightRenderer.enabled = false;
			}
		}

		public void SetSize(float size)
		{
			cellSize = size;
			SetupRenderers();
		}

		public SpriteRenderer GetBlockRenderer()
		{
			return blockRenderer;
		}

		public void SetBlockVisualVisible(bool visible)
		{
			if (blockRenderer != null)
			{
				blockRenderer.enabled = visible;
			}
			if (blockBackgroundRenderer != null)
			{
				blockBackgroundRenderer.enabled = visible && cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid && cell.CurrentBlock.Value.Type != null && cell.CurrentBlock.Value.Type.HasBackground;
			}
		}

		public SpriteRenderer GetCellRenderer()
		{
			return cellRenderer;
		}

		public SpriteRenderer GetPreviewRenderer()
		{
			return previewRenderer;
		}

		private Sprite CreateSquareSprite()
		{
			return SpriteUtils.GetSquareSprite();
		}

		public void SetReferenceSprite(Sprite sprite)
		{
			if (!(blockRenderer == null) && !(sprite == null))
			{
				blockRenderer.sprite = sprite;
				blockRenderer.color = Color.white;
				ApplyReferenceImageScale(blockRenderer, sprite);
			}
		}

		public void SetPreviewReferenceSprite(Sprite sprite)
		{
			if (!(previewRenderer == null) && !(sprite == null))
			{
				isShowingPreview = true;
				previewRenderer.enabled = true;
				previewRenderer.sprite = sprite;
				ApplyReferenceImageScale(previewRenderer, sprite);
				previewRenderer.color = new Color(1f, 1f, 1f, previewAlpha);
				if (previewBackgroundRenderer != null)
				{
					previewBackgroundRenderer.enabled = false;
				}
			}
		}

		private void ApplyReferenceImageScale(SpriteRenderer renderer, Sprite sprite)
		{
			if (!(renderer == null))
			{
				float spacing = ((gridConfig != null) ? (gridConfig.CellSpacing / 100f) : 0f);
				float targetWorldSize = cellSize + spacing;
				if (sprite == null)
				{
					renderer.transform.localScale = new Vector3(targetWorldSize, targetWorldSize, 1f);
					return;
				}
				Vector2 spriteWorldSize = sprite.bounds.size;
				float scaleX = ((spriteWorldSize.x > Mathf.Epsilon) ? (targetWorldSize / spriteWorldSize.x) : targetWorldSize);
				float scaleY = ((spriteWorldSize.y > Mathf.Epsilon) ? (targetWorldSize / spriteWorldSize.y) : targetWorldSize);
				renderer.transform.localScale = new Vector3(scaleX, scaleY, 1f);
			}
		}

		public void RestoreOriginalBlock()
		{
			UpdateBlockDisplay();
		}

		public void SetActive(bool active)
		{
			base.gameObject.SetActive(active);
		}
	}
}
