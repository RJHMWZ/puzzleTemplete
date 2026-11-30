using System.Collections;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// CellView - 格子视图组件
    /// 负责显示单个格子及其包含的方块
    /// 支持高亮显示、预览虚影和状态更新
    /// </summary>
    public class CellView : MonoBehaviour
    {
        [Header("视觉设置")]
        [SerializeField] private Color emptyColor = new Color(0.4f, 0.4f, 0.4f, 1f);
        [SerializeField] private Color unavailableColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        [SerializeField] private Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        [SerializeField] private Color highlightColor = new Color(0.8f, 0.8f, 0.2f, 0.5f);
        
        [Header("预览设置")]
        [SerializeField] private float previewAlpha = 0.5f;  // 预览虚影透明度
        
        // 渲染组件
        private SpriteRenderer cellRenderer;
        private SpriteRenderer blockRenderer;
        private SpriteRenderer queueBlockShadowRenderer;
        private SpriteRenderer blockBackgroundRenderer;  // 方块背景渲染器（用于特殊方块）
        private Transform blockVisualContainer;
        private Coroutine queueRefillAnimationCoroutine;
        private SpriteRenderer highlightRenderer;
        private SpriteRenderer previewRenderer;  // 预览虚影渲染器
        private SpriteRenderer previewBackgroundRenderer;  // 预览背景渲染器（用于特殊方块）
        
        // 数据引用
        private Cell cell;
        private GridConfig gridConfig;
        private float cellSize;
        private bool isHighlighted;
        private bool isShowingPreview;

        // 形状队列视觉参数由 SceneInitializer 统一下发，不在 CellView Inspector 中暴露。
        private bool queueBlockShadowEnabled;
        private Color queueBlockShadowColor;
        private Vector2 queueBlockShadowOffset;
        private float queueBlockShadowScale = 1f;
        private int queueBlockShadowSortingOrder = 1;
        
        /// <summary>
        /// 当前绑定的格子数据
        /// </summary>
        public Cell Cell => cell;
        
        /// <summary>
        /// 是否高亮
        /// </summary>
        public bool IsHighlighted => isHighlighted;
        
        /// <summary>
        /// 是否显示预览
        /// </summary>
        public bool IsShowingPreview => isShowingPreview;

        private void Awake()
        {
            EnsureRenderersExist();
        }

        /// <summary>
        /// 初始化CellView
        /// </summary>
        public void Initialize(Cell cellData, float size, GridConfig config)
        {
            cell = cellData;
            gridConfig = config;
            cellSize = size;
            
            // 缓存方形精灵
            if (cachedSquareSprite == null)
            {
                cachedSquareSprite = CreateSquareSprite();
            }
            
            EnsureRenderersExist();
            SetupRenderers();
            UpdateView();
        }
        
        /// <summary>
        /// 确保渲染器存在
        /// </summary>
        private void EnsureRenderersExist()
        {
            if (blockVisualContainer == null)
            {
                Transform existing = transform.Find("BlockVisualContainer");
                if (existing != null)
                {
                    blockVisualContainer = existing;
                }
                else
                {
                    GameObject containerObject = new GameObject("BlockVisualContainer");
                    containerObject.transform.SetParent(transform, false);
                    blockVisualContainer = containerObject.transform;
                }

                blockVisualContainer.localPosition = Vector3.zero;
                blockVisualContainer.localRotation = Quaternion.identity;
                blockVisualContainer.localScale = Vector3.one;
            }

            // 格子背景渲染器
            if (cellRenderer == null)
            {
                GameObject cellObj = new GameObject("CellBackground");
                cellObj.transform.SetParent(transform);
                cellObj.transform.localPosition = Vector3.zero;
                cellRenderer = cellObj.AddComponent<SpriteRenderer>();
                cellRenderer.sprite = CreateSquareSprite();
                cellRenderer.sortingOrder = GameplaySortingOrders.CellBackground;
            }
            
            // 方块渲染器
            if (blockRenderer == null)
            {
                GameObject blockObj = new GameObject("Block");
                blockObj.transform.SetParent(transform);
                blockObj.transform.localPosition = new Vector3(0, 0, -0.1f);
                blockRenderer = blockObj.AddComponent<SpriteRenderer>();
                blockRenderer.sprite = CreateSquareSprite();
                blockRenderer.sortingOrder = GameplaySortingOrders.BoardBlock;
            }
            blockRenderer.transform.SetParent(blockVisualContainer, true);
            
            // 方块背景渲染器（用于特殊方块的背景层）
            if (blockBackgroundRenderer == null)
            {
                GameObject blockBgObj = new GameObject("BlockBackground");
                blockBgObj.transform.SetParent(transform);
                blockBgObj.transform.localPosition = new Vector3(0, 0, -0.05f);
                blockBackgroundRenderer = blockBgObj.AddComponent<SpriteRenderer>();
                blockBackgroundRenderer.sprite = CreateSquareSprite();
                blockBackgroundRenderer.sortingOrder = GameplaySortingOrders.BlockBackground;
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
            
            // 预览虚影渲染器
            if (previewRenderer == null)
            {
                GameObject previewObj = new GameObject("Preview");
                previewObj.transform.SetParent(transform);
                previewObj.transform.localPosition = new Vector3(0, 0, -0.15f);
                previewRenderer = previewObj.AddComponent<SpriteRenderer>();
                previewRenderer.sprite = CreateSquareSprite();
                previewRenderer.sortingOrder = GameplaySortingOrders.PlacementPreview;
                previewRenderer.enabled = false;
            }
            
            // 预览背景渲染器（用于特殊方块的背景层）
            if (previewBackgroundRenderer == null)
            {
                GameObject previewBgObj = new GameObject("PreviewBackground");
                previewBgObj.transform.SetParent(transform);
                previewBgObj.transform.localPosition = new Vector3(0, 0, -0.12f);
                previewBackgroundRenderer = previewBgObj.AddComponent<SpriteRenderer>();
                previewBackgroundRenderer.sprite = CreateSquareSprite();
                previewBackgroundRenderer.sortingOrder = GameplaySortingOrders.PreviewBackground;
                previewBackgroundRenderer.enabled = false;
            }
            
            // 高亮渲染器
            if (highlightRenderer == null)
            {
                GameObject highlightObj = new GameObject("Highlight");
                highlightObj.transform.SetParent(transform);
                highlightObj.transform.localPosition = new Vector3(0, 0, -0.2f);
                highlightRenderer = highlightObj.AddComponent<SpriteRenderer>();
                highlightRenderer.sprite = CreateSquareSprite();
                highlightRenderer.sortingOrder = GameplaySortingOrders.Highlight;
                highlightRenderer.enabled = false;
            }
        }

        /// <summary>
        /// 设置渲染器大小
        /// </summary>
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
            float cellPixelSize = cellSize * SpriteUtils.DefaultPixelsPerUnit;
            if (gridConfig != null)
            {
                return gridConfig.GetResolvedBlockPixelSize(cellPixelSize);
            }

            float fallback = cellPixelSize * 0.9f;
            return new Vector2(fallback, fallback);
        }

        public void ApplyBlockRendererScale(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer == null)
            {
                return;
            }

            SpriteUtils.ApplyPixelSize(renderer.transform, sprite, GetResolvedBlockPixelSize(), cachedSquareSprite);
        }
        
        /// <summary>
        /// 更新视图显示
        /// </summary>
        public void UpdateView()
        {
            if (cell == null)
            {
                return;
            }
            
            UpdateCellBackground();
            UpdateBlockDisplay();
        }
        
        /// <summary>
        /// 更新格子背景
        /// </summary>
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
        
        /// <summary>
        /// 更新方块显示
        /// Luna/WebGL 优化：减少不必要的渲染器状态变更
        /// </summary>
        private void UpdateBlockDisplay()
        {
            bool showQueueShadow = queueBlockShadowEnabled && gridConfig != null
                && gridConfig.AllowRemoveShape && cell != null
                && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid;

            if (cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
            {
                var block = cell.CurrentBlock.Value;
                
                if (block.Type != null)
                {
                    if (block.Type.Sprite != null)
                    {
                        // 只在需要时更新 sprite
                        if (blockRenderer.sprite != block.Type.Sprite)
                        {
                            blockRenderer.sprite = block.Type.Sprite;
                        }
                        ApplyBlockRendererScale(blockRenderer, blockRenderer.sprite);
                        blockRenderer.color = Color.white;
                    }
                    else
                    {
                        // 没有 Sprite 时使用默认方块并设置颜色
                        if (blockRenderer.sprite != cachedSquareSprite)
                        {
                            blockRenderer.sprite = cachedSquareSprite;
                        }
                        ApplyBlockRendererScale(blockRenderer, blockRenderer.sprite);
                        blockRenderer.color = block.Type.Color;
                    }
                    
                    // 处理背景精灵（特殊方块）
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
                    else
                    {
                        if (blockBackgroundRenderer.enabled)
                        {
                            blockBackgroundRenderer.enabled = false;
                        }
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
                    
                    // 无类型时隐藏背景
                    if (blockBackgroundRenderer.enabled)
                    {
                        blockBackgroundRenderer.enabled = false;
                    }
                }
                
                // 选中状态视觉反馈
                if (block.IsSelected)
                {
                    blockRenderer.color = Color.Lerp(blockRenderer.color, Color.white, 0.3f);
                }
                
                // 只在需要时启用渲染器
                if (!blockRenderer.enabled)
                {
                    blockRenderer.enabled = true;
                }
            }
            else
            {
                // Luna/WebGL 兼容性修复：完全重置渲染器状态
                if (blockRenderer.enabled)
                {
                    blockRenderer.enabled = false;
                    blockRenderer.color = Color.clear;  // 使用透明色确保不显示残留
                }
                
                // 隐藏背景渲染器
                if (blockBackgroundRenderer.enabled)
                {
                    blockBackgroundRenderer.enabled = false;
                    blockBackgroundRenderer.color = Color.clear;
                }
            }

            UpdateQueueBlockShadow(showQueueShadow);
        }

        /// <summary>
        /// 接收 SceneInitializer 中统一配置的形状队列阴影参数。
        /// </summary>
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
            if (queueBlockShadowRenderer == null) return;

            queueBlockShadowRenderer.enabled = visible;
            if (!visible) return;

            queueBlockShadowRenderer.sprite = cachedSquareSprite ?? CreateSquareSprite();
            queueBlockShadowRenderer.sortingOrder = queueBlockShadowSortingOrder;
            // 阴影使用形状格子的目标像素尺寸，不继承方块图片自身因裁剪、
            // 像素尺寸或宽高比产生的缩放。这样不同图片的阴影大小始终一致。
            ApplyBlockRendererScale(queueBlockShadowRenderer, queueBlockShadowRenderer.sprite);
            queueBlockShadowRenderer.transform.localPosition = new Vector3(
                queueBlockShadowOffset.x / SpriteUtils.DefaultPixelsPerUnit,
                queueBlockShadowOffset.y / SpriteUtils.DefaultPixelsPerUnit,
                0.02f);

            Vector3 shadowScale = queueBlockShadowRenderer.transform.localScale;
            queueBlockShadowRenderer.transform.localScale = new Vector3(
                shadowScale.x * queueBlockShadowScale,
                shadowScale.y * queueBlockShadowScale,
                1f);
            queueBlockShadowRenderer.color = queueBlockShadowColor;
        }

        /// <summary>
        /// 形状槽补齐时，让方块（含背景和阴影）从指定比例弹入。
        /// </summary>
        public void PlayQueueRefillPopAnimation(float startScale, float duration)
        {
            if (blockVisualContainer == null || blockRenderer == null || !blockRenderer.enabled) return;

            if (queueRefillAnimationCoroutine != null)
            {
                StopCoroutine(queueRefillAnimationCoroutine);
            }

            startScale = Mathf.Clamp(startScale, 0.01f, 1f);
            duration = Mathf.Max(0.01f, duration);
            blockVisualContainer.localScale = Vector3.one * startScale;
            queueRefillAnimationCoroutine = StartCoroutine(PlayQueueRefillPopCoroutine(startScale, duration));
        }

        private IEnumerator PlayQueueRefillPopCoroutine(float startScale, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float inverse = t - 1f;
                float eased = 1f + 2.70158f * inverse * inverse * inverse
                    + 1.70158f * inverse * inverse;
                blockVisualContainer.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, eased);
                yield return null;
            }

            if (blockVisualContainer != null) blockVisualContainer.localScale = Vector3.one;
            queueRefillAnimationCoroutine = null;
        }
        
        // 缓存的方形精灵引用
        private Sprite cachedSquareSprite;
        
        /// <summary>
        /// 显示方块预览虚影
        /// </summary>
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
            
            // 处理背景精灵（特殊方块）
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
        
        /// <summary>
        /// 显示方块预览虚影（使用颜色）
        /// </summary>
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
        
        /// <summary>
        /// 隐藏预览虚影
        /// </summary>
        public void HidePreview()
        {
            isShowingPreview = false;
            previewRenderer.enabled = false;
            previewBackgroundRenderer.enabled = false;
        }
        
        /// <summary>
        /// 设置预览透明度
        /// </summary>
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
        
        /// <summary>
        /// 设置高亮状态
        /// </summary>
        public void SetHighlight(bool highlight)
        {
            isHighlighted = highlight;
            highlightRenderer.enabled = highlight;
        }
        
        /// <summary>
        /// 设置高亮颜色
        /// </summary>
        public void SetHighlightColor(Color color)
        {
            highlightColor = color;
            if (highlightRenderer != null)
            {
                highlightRenderer.color = color;
            }
        }

        /// <summary>
        /// 重置CellView状态（用于对象池回收）
        /// </summary>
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
                // Luna/WebGL 兼容性修复：完全重置渲染器状态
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
        
        /// <summary>
        /// 设置格子大小
        /// </summary>
        public void SetSize(float size)
        {
            cellSize = size;
            SetupRenderers();
        }
        
        /// <summary>
        /// 获取方块渲染器（用于动画）
        /// </summary>
        public SpriteRenderer GetBlockRenderer()
        {
            return blockRenderer;
        }

        /// <summary>
        /// 在不改变棋盘数据的情况下临时隐藏/显示完整方块视觉。
        /// 机制收集飞行动画接管视觉时使用。
        /// </summary>
        public void SetBlockVisualVisible(bool visible)
        {
            if (blockRenderer != null)
            {
                blockRenderer.enabled = visible;
            }

            if (blockBackgroundRenderer != null)
            {
                blockBackgroundRenderer.enabled = visible
                    && cell != null
                    && cell.CurrentBlock.HasValue
                    && cell.CurrentBlock.Value.IsValid
                    && cell.CurrentBlock.Value.Type != null
                    && cell.CurrentBlock.Value.Type.HasBackground;
            }
        }
        
        /// <summary>
        /// 获取格子渲染器
        /// </summary>
        public SpriteRenderer GetCellRenderer()
        {
            return cellRenderer;
        }
        
        /// <summary>
        /// 获取预览渲染器
        /// </summary>
        public SpriteRenderer GetPreviewRenderer()
        {
            return previewRenderer;
        }
        
        /// <summary>
        /// 创建一个简单的方形精灵
        /// </summary>
        private Sprite CreateSquareSprite()
        {
            return SpriteUtils.GetSquareSprite();
        }
        
        /// <summary>
        /// 设置参考图裁切 Sprite（覆盖方块原始外观）
        /// 参考图 Sprite 使用格子步距（cellSize + spacing）作为目标尺寸，
        /// 使相邻格子无缝拼合，消除 CellSpacing 导致的间隙。
        /// </summary>
        public void SetReferenceSprite(Sprite sprite)
        {
            if (blockRenderer == null || sprite == null) return;
            blockRenderer.sprite = sprite;
            blockRenderer.color = Color.white;
            ApplyReferenceImageScale(blockRenderer, sprite);
        }

        /// <summary>
        /// 设置预览虚影的参考图裁切 Sprite（覆盖预览原始外观）
        /// 用于拖拽放置预览时，将预览虚影显示为参考图对应区域的图片
        /// </summary>
        public void SetPreviewReferenceSprite(Sprite sprite)
        {
            if (previewRenderer == null || sprite == null) return;
            isShowingPreview = true;
            previewRenderer.enabled = true;
            previewRenderer.sprite = sprite;
            ApplyReferenceImageScale(previewRenderer, sprite);
            previewRenderer.color = new Color(1f, 1f, 1f, previewAlpha);

            // 隐藏预览背景渲染器（参考图不需要背景层）
            if (previewBackgroundRenderer != null)
            {
                previewBackgroundRenderer.enabled = false;
            }
        }

        /// <summary>
        /// 参考图 Sprite 缩放：使用格子步距（cellSize + spacing）作为目标世界尺寸，
        /// 使相邻参考图 Sprite 无缝拼合，消除 CellSpacing 导致的间隙。
        /// 普通方块的 ApplyBlockRendererScale 使用 BlockFillRatio 缩放留间隙，
        /// 参考图不需要间隙。
        /// </summary>
        private void ApplyReferenceImageScale(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer == null) return;

            // 目标世界尺寸 = 格子步距（cellSize + spacing），使相邻 Sprite 无缝
            float spacing = gridConfig != null ? gridConfig.CellSpacing / SpriteUtils.DefaultPixelsPerUnit : 0f;
            float targetWorldSize = cellSize + spacing;

            if (sprite == null)
            {
                renderer.transform.localScale = new Vector3(targetWorldSize, targetWorldSize, 1f);
                return;
            }

            Vector2 spriteWorldSize = sprite.bounds.size;
            float scaleX = spriteWorldSize.x > Mathf.Epsilon ? targetWorldSize / spriteWorldSize.x : targetWorldSize;
            float scaleY = spriteWorldSize.y > Mathf.Epsilon ? targetWorldSize / spriteWorldSize.y : targetWorldSize;
            renderer.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        }

        /// <summary>
        /// 恢复原始方块外观（清除参考图覆盖时调用）
        /// </summary>
        public void RestoreOriginalBlock()
        {
            UpdateBlockDisplay();
        }

        /// <summary>
        /// 激活/停用CellView
        /// </summary>
        public void SetActive(bool active)
        {
            gameObject.SetActive(active);
        }
    }
}
