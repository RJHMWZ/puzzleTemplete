using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// ShapeView - 形状视图组件
    /// 负责渲染形状预览
    /// 支持拖动时的位置跟随
    /// </summary>
    public class ShapeView : MonoBehaviour
    {
        [Header("视觉设置")]
        [SerializeField] private float blockSpacing = 2f;
        [SerializeField] private float previewAlpha = 0.7f;
        [SerializeField] private bool useInvalidPlacementFeedback = false;
        [SerializeField] private Color invalidPlacementColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField, Range(0f, 1f)] private float invalidPlacementAlphaMultiplier = 1f;
        
        [Header("调试设置")]
        [SerializeField] private bool showDebugGizmos = true;
        [SerializeField] private Color gizmosValidColor = Color.green;
        [SerializeField] private Color gizmosInvalidColor = Color.red;
        [SerializeField] private float gizmosBoundsExpand = 0.1f;
        [SerializeField] private float boundsExpandX = 0f;  // 碰撞箱X方向额外扩展
        [SerializeField] private float boundsExpandY = 0f;  // 碰撞箱Y方向额外扩展
        
        // 数据引用
        private Shape shape;
        private GridConfig gridConfig;
        private float cellSize;
        private bool isDragging;
        private bool isValidPlacement;
        
        // 方块视图列表
        private List<SpriteRenderer> blockRenderers = new List<SpriteRenderer>();
        private List<SpriteRenderer> blockBackgroundRenderers = new List<SpriteRenderer>();  // 背景渲染器列表

        // 参考图覆盖缓存：保存覆盖前的原始 Sprite，用于恢复
        private List<Sprite> originalBlockSprites = new List<Sprite>();
        private bool hasReferenceImageOverlay;
        private Transform blocksContainer;
        
        // 对象池引用
        private BlockViewPool blockViewPool;
        
        /// <summary>
        /// 当前绑定的形状
        /// </summary>
        public Shape Shape => shape;
        
        /// <summary>
        /// 是否正在拖动
        /// </summary>
        public bool IsDragging => isDragging;
        
        /// <summary>
        /// 当前放置位置是否有效
        /// </summary>
        public bool IsValidPlacement => isValidPlacement;

        private void Awake()
        {
            EnsureContainerExists();
        }

        /// <summary>
        /// 初始化ShapeView
        /// </summary>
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
        
        /// <summary>
        /// 确保容器存在
        /// </summary>
        private void EnsureContainerExists()
        {
            if (blocksContainer == null)
            {
                GameObject container = new GameObject("BlocksContainer");
                container.transform.SetParent(transform);
                container.transform.localPosition = Vector3.zero;
                blocksContainer = container.transform;
            }
        }
        
        /// <summary>
        /// 创建方块渲染器
        /// </summary>
        private void CreateBlockRenderers()
        {
            // 清理现有渲染器
            ClearBlockRenderers();
            
            if (shape == null || shape.Blocks == null)
            {
                return;
            }
            
            Vector2Int[] offsets = shape.GetRotatedOffsets();
            
            for (int i = 0; i < offsets.Length && i < shape.Blocks.Length; i++)
            {
                var block = shape.Blocks[i];
                
                // 创建背景渲染器（如果有背景sprite）
                SpriteRenderer bgRenderer = null;
                if (block.IsValid && block.Type != null && block.Type.HasBackground)
                {
                    bgRenderer = CreateBlockRenderer(GameplaySortingOrders.DraggingBlock);
                    bgRenderer.transform.SetParent(blocksContainer);
                    
                    Vector3 bgLocalPos = GetBlockLocalPosition(offsets[i]);
                    bgLocalPos.z = 0.01f;  // 稍微靠后
                    bgRenderer.transform.localPosition = bgLocalPos;
                    
                    bgRenderer.sprite = block.Type.BackgroundSprite;
                    ApplyBlockRendererScale(bgRenderer, bgRenderer.sprite);
                    Color bgColor = Color.white;
                    bgColor.a = 1f;
                    bgRenderer.color = bgColor;
                }
                blockBackgroundRenderers.Add(bgRenderer);
                
                // 创建前景渲染器
                SpriteRenderer renderer = CreateBlockRenderer(GameplaySortingOrders.DraggingBlock + 1);
                renderer.transform.SetParent(blocksContainer);
                
                // 设置位置
                Vector3 localPos = GetBlockLocalPosition(offsets[i]);
                renderer.transform.localPosition = localPos;
                
                // 设置外观：优先使用 Sprite，保持原始颜色
                if (block.IsValid && block.Type != null)
                {
                    if (block.Type.Sprite != null)
                    {
                        // 有 Sprite 时使用 Sprite，颜色设为白色（显示原始贴图）
                        renderer.sprite = block.Type.Sprite;
                        ApplyBlockRendererScale(renderer, renderer.sprite);
                        Color color = Color.white;
                        color.a = 1f;
                        renderer.color = color;
                    }
                    else
                    {
                        // 没有 Sprite 时才使用颜色（编辑器预览或调试用）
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

        /// <summary>
        /// 创建单个方块渲染器
        /// </summary>
        private SpriteRenderer CreateBlockRenderer(int sortingOrder = GameplaySortingOrders.DraggingBlock + 1)
        {
            GameObject blockObj;
            SpriteRenderer renderer;
            
            if (blockViewPool != null)
            {
                renderer = blockViewPool.Get();
                blockObj = renderer.gameObject;
            }
            else
            {
                blockObj = new GameObject("BlockRenderer");
                renderer = blockObj.AddComponent<SpriteRenderer>();
                renderer.sprite = CreateSquareSprite();
            }
            
            ApplyBlockRendererScale(renderer, renderer.sprite);
            renderer.sortingOrder = sortingOrder;
            
            return renderer;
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

        private void ApplyBlockRendererScale(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer == null)
            {
                return;
            }

            SpriteUtils.ApplyPixelSize(renderer.transform, sprite, GetResolvedBlockPixelSize(), CreateSquareSprite());
        }
        
        /// <summary>
        /// 清理方块渲染器
        /// </summary>
        private void ClearBlockRenderers()
        {
            // 清理前景渲染器
            foreach (var renderer in blockRenderers)
            {
                if (renderer == null) continue;
                
                // Luna/WebGL 兼容性：在返回对象池前重置渲染状态
                renderer.color = Color.clear;
                renderer.enabled = false;
                
                // 检查对象池是否仍然有效，且对象未被销毁
                if (blockViewPool != null && !IsBeingDestroyed() && renderer.gameObject != null)
                {
                    try
                    {
                        blockViewPool.Return(renderer);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"ShapeView: Failed to return renderer to pool: {e.Message}");
                        if (renderer.gameObject != null)
                        {
                            Destroy(renderer.gameObject);
                        }
                    }
                }
                else if (renderer.gameObject != null)
                {
                    Destroy(renderer.gameObject);
                }
            }
            blockRenderers.Clear();
            
            // 清理背景渲染器
            foreach (var renderer in blockBackgroundRenderers)
            {
                if (renderer == null) continue;
                
                renderer.color = Color.clear;
                renderer.enabled = false;
                
                if (blockViewPool != null && !IsBeingDestroyed() && renderer.gameObject != null)
                {
                    try
                    {
                        blockViewPool.Return(renderer);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"ShapeView: Failed to return bg renderer to pool: {e.Message}");
                        if (renderer.gameObject != null)
                        {
                            Destroy(renderer.gameObject);
                        }
                    }
                }
                else if (renderer.gameObject != null)
                {
                    Destroy(renderer.gameObject);
                }
            }
            blockBackgroundRenderers.Clear();
        }
        
        private bool isBeingDestroyed = false;
        
        /// <summary>
        /// 检查是否正在被销毁
        /// </summary>
        private bool IsBeingDestroyed()
        {
            return isBeingDestroyed || this == null || gameObject == null;
        }
        
        /// <summary>
        /// 获取方块的本地位置
        /// </summary>
        private Vector3 GetBlockLocalPosition(Vector2Int offset)
        {
            // cellSize 已经是世界单位，blockSpacing 也转换为世界单位
            float spacing = blockSpacing / 100f;
            float step = cellSize + spacing;
            return new Vector3(offset.x * step, offset.y * step, 0);
        }
        
        /// <summary>
        /// 更新视图显示
        /// </summary>
        public void UpdateView()
        {
            if (shape == null)
            {
                return;
            }
            
            Vector2Int[] offsets = shape.GetRotatedOffsets();
            
            for (int i = 0; i < blockRenderers.Count && i < offsets.Length; i++)
            {
                // 更新前景位置
                blockRenderers[i].transform.localPosition = GetBlockLocalPosition(offsets[i]);
                
                // 更新背景位置（如果存在）
                if (i < blockBackgroundRenderers.Count && blockBackgroundRenderers[i] != null)
                {
                    Vector3 bgLocalPos = GetBlockLocalPosition(offsets[i]);
                    bgLocalPos.z = 0.01f;
                    blockBackgroundRenderers[i].transform.localPosition = bgLocalPos;
                }
                
                // 更新颜色
                UpdateBlockColor(i);
            }
        }
        
        /// <summary>
        /// 更新方块颜色
        /// </summary>
        private void UpdateBlockColor(int index)
        {
            if (index >= blockRenderers.Count || index >= shape.Blocks.Length)
            {
                return;
            }
            
            var block = shape.Blocks[index];
            bool hasSprite = block.IsValid && block.Type?.Sprite != null;
            
            Color color;

            if (hasSprite)
            {
                // 有 Sprite 时使用白色（显示原始贴图）
                color = Color.white;
            }
            else if (block.IsValid && block.Type != null)
            {
                // 没有 Sprite 时才使用颜色（编辑器预览或调试用）
                color = block.Type.Color;
            }
            else
            {
                color = Color.white;
            }

            // 保持当前透明度，避免拖动时因可放置状态切换而改变显示
            float currentAlpha = blockRenderers[index].color.a;
            currentAlpha = currentAlpha > 0f ? currentAlpha : 1f;

            // 可选：无效放置反馈（颜色 + 透明度）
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
            
            // 更新背景渲染器颜色
            if (index < blockBackgroundRenderers.Count && blockBackgroundRenderers[index] != null)
            {
                float bgAlpha = blockBackgroundRenderers[index].color.a;
                bgAlpha = bgAlpha > 0f ? bgAlpha : 1f;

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

        /// <summary>
        /// 开始拖动
        /// </summary>
        public void StartDrag()
        {
            isDragging = true;
            SetAlpha(1f);
        }
        
        /// <summary>
        /// 结束拖动
        /// </summary>
        public void EndDrag()
        {
            isDragging = false;
            SetAlpha(1f);
        }
        
        /// <summary>
        /// 设置位置（用于拖动跟随）
        /// </summary>
        public void SetPosition(Vector3 worldPosition)
        {
            transform.position = worldPosition;
        }
        
        /// <summary>
        /// 设置放置有效性
        /// </summary>
        public void SetValidPlacement(bool valid)
        {
            if (isValidPlacement != valid)
            {
                isValidPlacement = valid;
                UpdateAllBlockColors();
            }
        }
        
        /// <summary>
        /// 更新所有方块颜色
        /// </summary>
        private void UpdateAllBlockColors()
        {
            for (int i = 0; i < blockRenderers.Count; i++)
            {
                UpdateBlockColor(i);
            }
        }
        
        /// <summary>
        /// 设置透明度
        /// </summary>
        private void SetAlpha(float alpha)
        {
            foreach (var renderer in blockRenderers)
            {
                Color color = renderer.color;
                color.a = alpha;
                renderer.color = color;
            }
            
            foreach (var renderer in blockBackgroundRenderers)
            {
                if (renderer != null)
                {
                    Color color = renderer.color;
                    color.a = alpha;
                    renderer.color = color;
                }
            }
        }
        
        /// <summary>
        /// 旋转形状
        /// </summary>
        public void Rotate(int degrees)
        {
            if (shape != null)
            {
                shape.Rotate(degrees);
                UpdateView();
            }
        }
        
        /// <summary>
        /// 设置格子大小
        /// </summary>
        public void SetCellSize(float size)
        {
            cellSize = size;

            foreach (var renderer in blockRenderers)
            {
                ApplyBlockRendererScale(renderer, renderer.sprite);
            }
            
            foreach (var renderer in blockBackgroundRenderers)
            {
                if (renderer != null)
                {
                    ApplyBlockRendererScale(renderer, renderer.sprite);
                }
            }
            
            UpdateView();
        }
        
        /// <summary>
        /// 设置方块间距
        /// </summary>
        public void SetBlockSpacing(float spacing)
        {
            blockSpacing = spacing;
            UpdateView();
        }
        
        /// <summary>
        /// 获取形状占用的网格位置（相对于锚点）
        /// </summary>
        public Vector2Int[] GetOccupiedOffsets()
        {
            if (shape == null)
            {
                return new Vector2Int[0];
            }
            return shape.GetRotatedOffsets();
        }
        
        /// <summary>
        /// 重置ShapeView状态（用于对象池回收）
        /// </summary>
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
        
        /// <summary>
        /// 创建一个简单的方形精灵
        /// </summary>
        private Sprite CreateSquareSprite()
        {
            return SpriteUtils.GetSquareSprite();
        }
        
        /// <summary>
        /// 获取碰撞箱扩展值（供外部使用）
        /// </summary>
        public Vector2 GetBoundsExpand() => new Vector2(boundsExpandX, boundsExpandY);
        
        /// <summary>
        /// 获取所有方块渲染器（用于高亮效果）
        /// </summary>
        public List<SpriteRenderer> GetBlockRenderers() => blockRenderers;

        /// <summary>
        /// 标记参考图覆盖已应用，缓存当前 Sprite 以便后续恢复。
        /// 在 ReapplyGhostOverlay 替换 Sprite 之前调用。
        /// </summary>
        public void MarkReferenceImageOverlay()
        {
            if (hasReferenceImageOverlay) return;

            originalBlockSprites.Clear();
            foreach (var renderer in blockRenderers)
            {
                originalBlockSprites.Add(renderer != null ? renderer.sprite : null);
            }
            hasReferenceImageOverlay = true;
        }

        /// <summary>
        /// 恢复所有方块渲染器的原始 Sprite（清除参考图覆盖）。
        /// 当放置预览消失时调用。
        /// </summary>
        public void RestoreOriginalSprites()
        {
            if (!hasReferenceImageOverlay) return;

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

            // 重新应用颜色（恢复原始方块颜色逻辑）
            UpdateAllBlockColors();
        }

        /// <summary>
        /// 是否已应用参考图覆盖
        /// </summary>
        public bool HasReferenceImageOverlay => hasReferenceImageOverlay;
        
        /// <summary>
        /// 激活/停用ShapeView
        /// </summary>
        public void SetActive(bool active)
        {
            gameObject.SetActive(active);
        }
        
        private void OnDestroy()
        {
            isBeingDestroyed = true;
            // 在销毁时不使用对象池，直接销毁
            foreach (var renderer in blockRenderers)
            {
                if (renderer != null && renderer.gameObject != null)
                {
                    Destroy(renderer.gameObject);
                }
            }
            blockRenderers.Clear();
            
            foreach (var renderer in blockBackgroundRenderers)
            {
                if (renderer != null && renderer.gameObject != null)
                {
                    Destroy(renderer.gameObject);
                }
            }
            blockBackgroundRenderers.Clear();
        }
        
#if UNITY_EDITOR
        /// <summary>
        /// 在 Scene 视图中绘制 AABB 包围盒（调试用）
        /// </summary>
        private void OnDrawGizmos()
        {
            if (!showDebugGizmos) return;
            if (shape == null || !gameObject.activeInHierarchy) return;
            
            Vector2Int[] offsets = GetOccupiedOffsets();
            if (offsets == null || offsets.Length == 0) return;
            
            float step = cellSize + blockSpacing / 100f;
            
            // 计算包围盒
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            
            foreach (var offset in offsets)
            {
                Vector3 blockPos = transform.position + new Vector3(offset.x * step, offset.y * step, 0);
                float halfSize = cellSize * 0.5f;
                
                minX = Mathf.Min(minX, blockPos.x - halfSize);
                minY = Mathf.Min(minY, blockPos.y - halfSize);
                maxX = Mathf.Max(maxX, blockPos.x + halfSize);
                maxY = Mathf.Max(maxY, blockPos.y + halfSize);
            }
            
            // 绘制包围盒
            Gizmos.color = isValidPlacement ? gizmosValidColor : gizmosInvalidColor;
            Vector3 center = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, transform.position.z);
            Vector3 size = new Vector3(
                maxX - minX + gizmosBoundsExpand + boundsExpandX, 
                maxY - minY + gizmosBoundsExpand + boundsExpandY, 
                0.01f);
            Gizmos.DrawWireCube(center, size);
            
            // 绘制锚点位置
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.05f);
        }
#endif
    }
}
