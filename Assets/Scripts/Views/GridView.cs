using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// GridView - 棋盘视图组件
    /// 负责渲染网格（格子、间隙、背景）
    /// 支持脏标记增量更新
    /// </summary>
    public class GridView : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private Transform cellContainer;
        [SerializeField] private SpriteRenderer backgroundRenderer;
        
        [Header("预制体")]
        [SerializeField] private CellView cellViewPrefab;
        
        [Header("视觉设置")]
        [SerializeField] private Color backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f);
        [SerializeField] private Color gridLineColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        
        // 数据引用
        private Chessboard chessboard;
        private CellView[,] cellViews;

        // 由 SceneInitializer 统一配置，避免各 GridView/Prefab 各自保存一份参数。
        private bool queueBlockShadowEnabled;
        private Color queueBlockShadowColor;
        private Vector2 queueBlockShadowOffset;
        private float queueBlockShadowScale = 1f;
        private int queueBlockShadowSortingOrder = 1;
        private bool queueRefillAnimationEnabled;
        private float queueRefillStartScale = 0.2f;
        private float queueRefillAnimationDuration = 0.28f;
        
        // 对象池引用
        private CellViewPool cellViewPool;
        
        /// <summary>
        /// 当前绑定的棋盘
        /// </summary>
        public Chessboard Chessboard => chessboard;
        
        /// <summary>
        /// 格子大小（转换为世界单位，1单位 = 100像素）
        /// </summary>
        public float CellSize => (chessboard?.ActualCellSize ?? 50f) / 100f;
        
        /// <summary>
        /// 格子间隙（转换为世界单位）
        /// </summary>
        public float CellSpacing => (chessboard?.Config?.CellSpacing ?? 2f) / 100f;

        public void ConfigureShapeQueueVisuals(
            bool shadowEnabled,
            Color shadowColor,
            Vector2 shadowOffset,
            float shadowScale,
            int shadowSortingOrder,
            bool refillAnimationEnabled,
            float refillStartScale,
            float refillAnimationDuration)
        {
            queueBlockShadowEnabled = shadowEnabled;
            queueBlockShadowColor = shadowColor;
            queueBlockShadowOffset = shadowOffset;
            queueBlockShadowScale = Mathf.Max(0.01f, shadowScale);
            queueBlockShadowSortingOrder = shadowSortingOrder;
            queueRefillAnimationEnabled = refillAnimationEnabled;
            queueRefillStartScale = Mathf.Clamp(refillStartScale, 0.01f, 1f);
            queueRefillAnimationDuration = Mathf.Max(0.01f, refillAnimationDuration);

            if (cellViews == null) return;
            foreach (CellView cellView in cellViews)
            {
                cellView?.ConfigureQueueBlockShadow(
                    queueBlockShadowEnabled,
                    queueBlockShadowColor,
                    queueBlockShadowOffset,
                    queueBlockShadowScale,
                    queueBlockShadowSortingOrder);
            }
        }

        /// <summary>
        /// 初始化GridView
        /// </summary>
        public void Initialize(Chessboard board, CellViewPool pool = null)
        {
            // 如果已有cellViews，先清理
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
            
            // 确保容器存在
            EnsureContainerExists();
            
            // 创建格子视图数组
            CreateCellViews();
            
            // 渲染背景
            RenderBackground();
            
            // 初始渲染所有格子
            RenderAllCells();
        }
        
        // 背景独立缩放
        private Vector2 backgroundImageScale = Vector2.one;

        // Candidate/source slots without authored board art show the scene
        // background instead of the shared prefab's solid fallback colour.
        private bool emptyShapeSlotBackgroundHidden;

        public void SetEmptyShapeSlotBackgroundHidden(bool hidden)
        {
            emptyShapeSlotBackgroundHidden = hidden;
            if (hidden && backgroundRenderer != null && backgroundRenderer.sprite != null)
            {
                backgroundRenderer.color = Color.clear;
            }
        }

        /// <summary>
        /// 设置背景图和缩放
        /// </summary>
        public void SetBackgroundSprite(Sprite sprite, Vector2 imageScale = default)
        {
            if (backgroundRenderer == null) return;

            // The board must render above the scene's back canvas in Luna/WebGL,
            // while remaining below cells, blocks, mechanics and previews.
            backgroundRenderer.sortingOrder = GameplaySortingOrders.BoardBackground;
            
            // 如果传入了有效的缩放值，则更新缓存；否则如果是默认值（且不是第一次调用），则保持现有缩放
            if (imageScale != default || sprite == null)
            {
                backgroundImageScale = imageScale == default ? Vector2.one : imageScale;
            }
            
            if (sprite != null)
            {
                emptyShapeSlotBackgroundHidden = false;
                backgroundRenderer.sprite = sprite;
                backgroundRenderer.color = Color.white; // 使用原图颜色
#if UNITY_LUNA
                // Luna's SpriteRenderer backend does not reproduce Unity's sliced
                // renderer sizing.  Keeping the imported sprite in Simple mode
                // lets us size it deterministically with the Transform instead.
                backgroundRenderer.drawMode = SpriteDrawMode.Simple;
#else
                backgroundRenderer.drawMode = SpriteDrawMode.Sliced; // 允许九宫格缩放或拉伸
#endif
            }
            else
            {
                backgroundRenderer.sprite = CreateSquareSprite();
                backgroundRenderer.color = emptyShapeSlotBackgroundHidden ? Color.clear : backgroundColor;
                backgroundRenderer.drawMode = SpriteDrawMode.Simple; // 恢复默认模式
            }

            UpdateBackgroundSize();
        }

        /// <summary>
        /// 设置背景颜色
        /// </summary>
        public void SetBackgroundColor(Color color)
        {
            backgroundColor = color;
            if (backgroundRenderer != null)
            {
                backgroundRenderer.color = color;
            }
        }
        
        /// <summary>
        /// 清理现有的CellViews
        /// </summary>
        private void CleanupCellViews()
        {
            if (cellViews == null) return;
            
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
                            Destroy(cellViews[x, y].gameObject);
                        }
                    }
                }
            }
            
            cellViews = null;
        }

        /// <summary>
        /// 确保容器存在
        /// </summary>
        private void EnsureContainerExists()
        {
            if (cellContainer == null)
            {
                GameObject container = new GameObject("CellContainer");
                container.transform.SetParent(transform);
                container.transform.localPosition = Vector3.zero;
                cellContainer = container.transform;
            }
        }
        
        /// <summary>
        /// 创建所有格子视图
        /// </summary>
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
                    cellView.ConfigureQueueBlockShadow(
                        queueBlockShadowEnabled,
                        queueBlockShadowColor,
                        queueBlockShadowOffset,
                        queueBlockShadowScale,
                        queueBlockShadowSortingOrder);
                    cellView.Initialize(chessboard.Cells[x, y], CellSize, chessboard.Config);
                    cellViews[x, y] = cellView;
                }
            }
        }
        
        /// <summary>
        /// 创建单个格子视图（使用对象池或实例化）
        /// </summary>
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
                return Instantiate(cellViewPrefab);
            }
            
            // 如果没有预制体，创建默认的CellView
            GameObject cellObj = new GameObject("CellView");
            return cellObj.AddComponent<CellView>();
        }
        
        /// <summary>
        /// 渲染背景
        /// </summary>
        private void RenderBackground()
        {
            if (backgroundRenderer == null)
            {
                GameObject bgObj = new GameObject("Background");
                bgObj.transform.SetParent(transform);
                bgObj.transform.localPosition = new Vector3(0, 0, 0.1f); // 稍微在后面
                backgroundRenderer = bgObj.AddComponent<SpriteRenderer>();
                backgroundRenderer.sprite = CreateSquareSprite();
            }
            else if (backgroundRenderer.sprite == null)
            {
                // GridView.prefab deliberately leaves the sprite slot empty so
                // LevelConfig can provide the board art.  If that reference is
                // stripped or unresolved in WebGL, keep the board visible with
                // the same generated square used by the no-prefab path.
                backgroundRenderer.sprite = CreateSquareSprite();
                backgroundRenderer.drawMode = SpriteDrawMode.Simple;
            }

            backgroundRenderer.color = emptyShapeSlotBackgroundHidden ? Color.clear : backgroundColor;
            backgroundRenderer.sortingOrder = GameplaySortingOrders.BoardBackground;
            
            // 背景居中（原点已经是棋盘中心，所以直接放在原点）
            backgroundRenderer.transform.localPosition = new Vector3(0, 0, 0.1f);
            
            UpdateBackgroundSize();
        }

        /// <summary>
        /// 更新背景尺寸
        /// </summary>
        private void UpdateBackgroundSize()
        {
            if (backgroundRenderer == null || chessboard == null || chessboard.Config == null) return;

            // 计算总尺寸（世界单位）
            float cellSize = CellSize;
            float spacing = CellSpacing;
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            
            float totalWidth = width * cellSize + (width - 1) * spacing + 0.1f; // 加一点边距
            float totalHeight = height * cellSize + (height - 1) * spacing + 0.1f;

            if (backgroundRenderer.drawMode == SpriteDrawMode.Sliced || backgroundRenderer.drawMode == SpriteDrawMode.Tiled)
            {
                // 如果是图片替换模式，使用 size 属性来拉伸基础大小
                backgroundRenderer.size = new Vector2(totalWidth, totalHeight);
                // 应用独立的背景图片缩放比例（不改变格子和棋盘逻辑尺寸）
                backgroundRenderer.transform.localScale = new Vector3(backgroundImageScale.x, backgroundImageScale.y, 1f);
            }
            else
            {
                // Simple sprites are sized through their transform. Imported board
                // art is not guaranteed to be 1 world unit, so account for its
                // authored bounds (the generated square fallback is exactly 1x1).
                Vector2 spriteSize = backgroundRenderer.sprite != null
                    ? (Vector2)backgroundRenderer.sprite.bounds.size
                    : Vector2.one;
                float spriteWidth = spriteSize.x > Mathf.Epsilon ? spriteSize.x : 1f;
                float spriteHeight = spriteSize.y > Mathf.Epsilon ? spriteSize.y : 1f;
                backgroundRenderer.transform.localScale = new Vector3(
                    totalWidth / spriteWidth * backgroundImageScale.x,
                    totalHeight / spriteHeight * backgroundImageScale.y,
                    1f);
            }
        }

        /// <summary>
        /// 渲染所有格子
        /// </summary>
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
        
        /// <summary>
        /// 增量更新 - 仅更新脏格子
        /// </summary>
        public void UpdateDirtyCells()
        {
            if (chessboard == null || cellViews == null || !chessboard.HasDirtyCells())
            {
                return;
            }
            
            // 获取所有脏格子并批量更新
            // 注意：不再限制每帧更新数量，因为这会导致部分格子无法更新
            // Luna/WebGL 性能优化应该在其他地方处理（如动画数量限制）
            foreach (var pos in chessboard.GetDirtyCells())
            {
                if (IsValidCellPosition(pos))
                {
                    cellViews[pos.x, pos.y].UpdateView();
                }
            }
            
            chessboard.ClearDirtyFlags();
        }

        /// <summary>
        /// ShapeSlotRefilledEvent 后播放整个新形状的补齐弹入动画。
        /// </summary>
        public void PlayQueueRefillPopEffect()
        {
            if (!queueRefillAnimationEnabled || chessboard == null || cellViews == null) return;

            for (int x = 0; x < cellViews.GetLength(0); x++)
            {
                for (int y = 0; y < cellViews.GetLength(1); y++)
                {
                    CellView cellView = cellViews[x, y];
                    if (cellView?.Cell == null || !cellView.Cell.CurrentBlock.HasValue
                        || !cellView.Cell.CurrentBlock.Value.IsValid) continue;

                    cellView.UpdateView();
                    cellView.PlayQueueRefillPopAnimation(queueRefillStartScale, queueRefillAnimationDuration);
                }
            }
        }
        
        /// <summary>
        /// 强制刷新所有格子（包括位置和大小）
        /// </summary>
        public void RefreshAll()
        {
            if (chessboard == null)
            {
                return;
            }

            // A partially deserialized Luna prefab can retain the board
            // reference while losing its CellView array.  Recreate the view
            // once instead of dereferencing a null array and aborting the
            // entire 1014 initialization, which previously left a blank
            // blue screen after the native board had been cleared.
            if (cellViews == null)
            {
                Initialize(chessboard, cellViewPool);
                return;
            }
            
            // 更新所有格子的位置和大小
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            float cellSize = CellSize;
            
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var cellView = cellViews[x, y];
                    if (cellView != null)
                    {
                        // 更新位置
                        cellView.transform.localPosition = GetCellWorldPosition(x, y);
                        // 更新大小
                        cellView.SetSize(cellSize);
                        // 更新显示
                        cellView.UpdateView();
                    }
                }
            }
            
            // 更新背景大小
            RenderBackground();
            
            chessboard.ClearDirtyFlags();
        }
        
        /// <summary>
        /// 获取格子的世界坐标位置（以棋盘中心为原点）
        /// </summary>
        public Vector3 GetCellWorldPosition(int x, int y)
        {
            float cellSize = CellSize;
            float spacing = CellSpacing;
            float step = cellSize + spacing;
            
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            
            // 计算中心偏移量，使(0,0)格子位于棋盘中心左下方
            float offsetX = (width - 1) * step / 2f;
            float offsetY = (height - 1) * step / 2f;
            
            float posX = x * step - offsetX;
            float posY = y * step - offsetY;
            
            return new Vector3(posX, posY, 0);
        }
        
        /// <summary>
        /// 获取格子的世界坐标位置
        /// </summary>
        public Vector3 GetCellWorldPosition(Vector2Int gridPos)
        {
            return GetCellWorldPosition(gridPos.x, gridPos.y);
        }
        
        /// <summary>
        /// 将世界坐标转换为网格坐标（以棋盘中心为原点）
        /// </summary>
        public Vector2Int WorldToGridPosition(Vector3 worldPos)
        {
            Vector3 localPos = transform.InverseTransformPoint(worldPos);
            
            float cellSize = CellSize;
            float spacing = CellSpacing;
            float step = cellSize + spacing;
            
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            
            // 计算中心偏移量
            float offsetX = (width - 1) * step / 2f;
            float offsetY = (height - 1) * step / 2f;
            
            // 先加回偏移量，再计算网格坐标
            int x = Mathf.RoundToInt((localPos.x + offsetX) / step);
            int y = Mathf.RoundToInt((localPos.y + offsetY) / step);
            
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// 检查网格位置是否有效
        /// </summary>
        public bool IsValidCellPosition(Vector2Int pos)
        {
            return chessboard != null && chessboard.IsValidPosition(pos) &&
                   cellViews != null && pos.x < cellViews.GetLength(0) && pos.y < cellViews.GetLength(1);
        }
        
        /// <summary>
        /// 获取指定位置的CellView
        /// </summary>
        public CellView GetCellView(Vector2Int pos)
        {
            if (!IsValidCellPosition(pos))
            {
                return null;
            }
            return cellViews[pos.x, pos.y];
        }
        
        /// <summary>
        /// 高亮显示指定位置的格子
        /// </summary>
        public void HighlightCells(IEnumerable<Vector2Int> positions, bool highlight)
        {
            foreach (var pos in positions)
            {
                if (IsValidCellPosition(pos))
                {
                    cellViews[pos.x, pos.y].SetHighlight(highlight);
                }
            }
        }
        
        /// <summary>
        /// 清除所有高亮
        /// </summary>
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
        
        /// <summary>
        /// 清除所有预览虚影
        /// </summary>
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
        
        /// <summary>
        /// 创建一个简单的方形精灵
        /// </summary>
        private Sprite CreateSquareSprite()
        {
            return SpriteUtils.GetSquareSprite();
        }
        
        /// <summary>
        /// 清理资源
        /// </summary>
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
                            Destroy(cellViews[x, y].gameObject);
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
