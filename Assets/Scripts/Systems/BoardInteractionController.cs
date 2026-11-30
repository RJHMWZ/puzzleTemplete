using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// BoardInteractionController - 棋盘交互控制器
    /// 实现形状拖动逻辑、放置预览和确认、形状旋转输入
    /// </summary>
    public class BoardInteractionController : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private InputHandler inputHandler;
        [SerializeField] private Transform shapeViewContainer;

        [Header("设置")]
        [SerializeField] private float baseDragOffsetY = 30f;      // 基础偏移量（像素）
        [SerializeField] private float perBlockOffsetY = 15f;      // 每个方块额外偏移（像素）
        [SerializeField] private float clickPositionFactor = 0.5f; // 点击位置影响因子（0-1）
        [SerializeField] private int rotationDegrees = 90;
        [SerializeField] private bool hidePreviewWhenCannotPlace = true; // 无法放置时是否隐藏棋盘预览
        
        // 动态计算的偏移量
        private float dynamicDragOffsetY;

        // 游戏会话
        private GameSession gameSession;
        private IEventBus eventBus;

        // 视图引用
        private List<GridView> gridViews = new List<GridView>();
        private ShapeView currentShapeView;
        private Shape currentShape;

        // 拖动状态
        private bool isDraggingShape;
        private GridView targetGridView;
        private Vector2Int targetGridPosition;
        private List<Vector2Int> highlightedCells = new List<Vector2Int>();

        // 拖动来源信息（用于从棋盘取出方块）
        private GridView sourceGridView;
        private List<Vector2Int> sourcePositions = new List<Vector2Int>();
        private Block[] sourceBlocks;
        private bool isDraggingFromBoard;
        private Vector3 dragOffset;  // 点击位置到ShapeView锚点的偏移（世界坐标）
        
        // 防止高频点击的冷却机制
        private float lastInteractionTime;
        private bool isProcessingInteraction;  // 是否正在处理交互
        
        // 消除预览缓存
        private List<int> cachedPreviewRows = new List<int>();
        private List<int> cachedPreviewColumns = new List<int>();
        
        // 消除预览节流
        private float lastPreviewUpdateTime;
        private const float PREVIEW_UPDATE_INTERVAL = 0.05f;  // 预览更新间隔（秒）
        private Vector2Int lastPreviewPosition = new Vector2Int(int.MinValue, int.MinValue);
        private GridView lastPreviewGridView;

        public bool IsDraggingShape => isDraggingShape;
        public Shape CurrentShape => currentShape;

        /// <summary>
        /// 当前拖拽的 ShapeView（供参考图覆盖系统使用）
        /// </summary>
        public ShapeView CurrentShapeView => currentShapeView;

        /// <summary>
        /// 当前拖拽目标在棋盘上的网格坐标（供参考图覆盖系统使用）
        /// </summary>
        public Vector2Int CurrentDragGridPosition => targetGridPosition;

        /// <summary>
        /// 当前拖拽是否有有效的放置预览（ShapeView 在棋盘上方且位置有效可放置）
        /// </summary>
        public bool HasValidPlacementPreview => isDraggingShape && targetGridView != null && currentShapeView != null && currentShapeView.IsValidPlacement;

        private void Awake()
        {
            if (shapeViewContainer == null)
            {
                GameObject container = new GameObject("ShapeViewContainer");
                container.transform.SetParent(transform);
                shapeViewContainer = container.transform;
            }
        }

        public void Initialize(GameSession session, IEventBus eventBus, List<GridView> views)
        {
            this.gameSession = session;
            this.eventBus = eventBus;
            this.gridViews = views ?? new List<GridView>();

            if (inputHandler == null)
                inputHandler = GetComponent<InputHandler>();

            if (inputHandler != null)
            {
                inputHandler.OnPointerDown += HandlePointerDown;
                inputHandler.OnPointerDrag += HandlePointerDrag;
                inputHandler.OnPointerUp += HandlePointerUp;
                inputHandler.OnDoubleTap += HandleDoubleTap;
            }
        }

        public void AddGridView(GridView gridView) { if (gridView != null && !gridViews.Contains(gridView)) gridViews.Add(gridView); }
        public void RemoveGridView(GridView gridView) => gridViews.Remove(gridView);

        #region 输入处理

        private void HandlePointerDown(Vector3 worldPosition)
        {
            // This is the first pointer state observed by Unity's frame-polled
            // InputHandler. Luna's native DOM listener performs the real browser
            // AudioContext resume; prepare our one-shot pools before early exits.
            BlockPuzzle.Feedback.SoundFeedbackPlayer.UnlockWebAudioFromUserGestureForAll();
            MechanicPuzzle.Preview.MechanicAudioPlayer.Instance?.UnlockWebAudioFromUserGesture();

            if (gameSession == null || gameSession.State != GameState.Playing) return;
            
            // 防止高频点击
            if (isDraggingShape || isProcessingInteraction) return;
            if (Time.time - lastInteractionTime < Constants.INTERACTION_COOLDOWN) return;
            
            isProcessingInteraction = true;
            lastInteractionTime = Time.time;

            try
            {
                // 检查是否点击了棋盘
                GridView gridView = GetGridViewAtPosition(worldPosition);
                if (gridView?.Chessboard != null)
                {
                    Vector2Int gridPos = gridView.WorldToGridPosition(worldPosition);
                    Chessboard chessboard = gridView.Chessboard;
                    
                    if (chessboard.Config.AllowRemoveShape)
                    {
                        // 如果启用了点击任意位置拾取，找到棋盘上的第一个方块
                        if (chessboard.Config.ClickAnywhereToPickup)
                        {
                            Vector2Int? firstBlockPos = FindFirstBlockPosition(chessboard);
                            if (firstBlockPos.HasValue)
                            {
                                StartDraggingFromBoard(gridView, firstBlockPos.Value, worldPosition);
                            }
                        }
                        else if (chessboard.HasBlockAt(gridPos))
                        {
                            // 原有逻辑：必须点击方块位置
                            StartDraggingFromBoard(gridView, gridPos, worldPosition);
                        }
                    }
                }
            }
            finally
            {
                isProcessingInteraction = false;
            }
        }

        /// <summary>
        /// 从棋盘开始拖动方块
        /// </summary>
        private void StartDraggingFromBoard(GridView gridView, Vector2Int clickPos, Vector3 worldPosition)
        {
            Chessboard chessboard = gridView.Chessboard;
            
            List<Vector2Int> removedPositions;
            Block[] removedBlocks;
            
            // 根据配置选择移除模式
            if (chessboard.Config.RemoveMode == ShapeRemoveMode.ByConnectedBlocks)
            {
                removedBlocks = chessboard.RemoveConnectedBlocksAt(clickPos, out removedPositions);
            }
            else
            {
                removedBlocks = chessboard.RemoveShapeAt(clickPos, out removedPositions);
            }
            
            if (removedBlocks == null || removedBlocks.Length == 0) return;
            
            // 记录来源信息
            sourceGridView = gridView;
            sourcePositions = new List<Vector2Int>(removedPositions);
            sourceBlocks = removedBlocks;
            isDraggingFromBoard = true;
            
            // 计算点击位置到锚点的偏移（世界坐标）
            // 锚点的世界位置
            Vector2Int anchorPos = removedPositions[0];
            Vector3 anchorWorldPos = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(anchorPos));
            dragOffset = anchorWorldPos - worldPosition;
            
            // 更新视图
            gridView.UpdateDirtyCells();
            
            // 计算偏移量：相对于锚点
            Vector2Int[] offsets = new Vector2Int[removedPositions.Count];
            for (int i = 0; i < removedPositions.Count; i++)
            {
                offsets[i] = removedPositions[i] - anchorPos;
            }
            
            // 创建临时 Shape 用于拖动显示
            Shape tempShape = new Shape(removedBlocks, offsets);
            
            // 计算动态偏移量
            CalculateDynamicOffset(tempShape, clickPos, removedPositions);
            
            // 发布形状拾取事件
            eventBus?.Publish(new ShapePickedUpEvent(tempShape, worldPosition, chessboard, true));
            
            StartDraggingShape(tempShape, worldPosition);
            
            // 立即更新放置预览
            UpdatePlacementPreview(worldPosition);
        }
        
        /// <summary>
        /// 计算动态拖动偏移量
        /// 根据形状大小和点击位置动态调整
        /// </summary>
        private void CalculateDynamicOffset(Shape shape, Vector2Int clickPos, List<Vector2Int> positions)
        {
            if (shape == null || positions == null || positions.Count == 0)
            {
                dynamicDragOffsetY = baseDragOffsetY;
                return;
            }
            
            // 1. 根据形状大小计算基础偏移
            int blockCount = shape.Blocks.Length;
            float sizeOffset = baseDragOffsetY + (blockCount - 1) * perBlockOffsetY;
            
            // 2. 计算形状的Y轴范围
            int minY = int.MaxValue;
            int maxY = int.MinValue;
            foreach (var pos in positions)
            {
                minY = Mathf.Min(minY, pos.y);
                maxY = Mathf.Max(maxY, pos.y);
            }
            
            // 3. 根据点击位置在形状中的相对位置调整偏移
            // 点击形状上方时少偏移，点击下方时多偏移
            float clickRelativeY = 0.5f; // 默认中间
            if (maxY > minY)
            {
                clickRelativeY = (float)(clickPos.y - minY) / (maxY - minY);
            }
            
            // clickRelativeY: 0=点击最下方, 1=点击最上方
            // 点击下方时需要更多偏移，点击上方时需要更少偏移
            float positionMultiplier = 1f + (1f - clickRelativeY) * clickPositionFactor;
            
            dynamicDragOffsetY = sizeOffset * positionMultiplier;
        }

        private void HandlePointerDrag(Vector3 worldPosition, Vector3 delta)
        {
            if (!isDraggingShape || currentShapeView == null) return;
            
            // 如果游戏已结束，取消拖动
            if (gameSession != null && gameSession.State != GameState.Playing)
            {
                EndDrag();
                return;
            }

            // 使用动态偏移量
            Vector3 dragPosition = worldPosition + dragOffset + new Vector3(0, dynamicDragOffsetY / 100f, 0);
            currentShapeView.SetPosition(dragPosition);
            UpdatePlacementPreview(worldPosition);
        }

        private void HandlePointerUp(Vector3 worldPosition)
        {
            if (!isDraggingShape) return;
            
            // 移除 isProcessingInteraction 检查，因为 PointerUp 必须处理以结束拖动状态
            // 否则会导致拖动状态卡住
            lastInteractionTime = Time.time;

            try
            {
                bool placedSuccessfully = false;
                
                // 如果游戏已结束，不尝试放置，直接放回原位或取消
                bool gameEnded = gameSession != null && gameSession.State != GameState.Playing;

                if (!gameEnded && targetGridView != null && currentShapeView != null && currentShapeView.IsValidPlacement)
                {
                    placedSuccessfully = TryPlaceCurrentShape();
                }

                // 如果放置失败且是从棋盘拖出的，放回原位
                if (!placedSuccessfully && isDraggingFromBoard)
                {
                    ReturnShapeToSource();
                    
                    // 发布取消事件
                    eventBus?.Publish(new ShapeDropCancelledEvent(currentShape, gameEnded ? "GameEnded" : "PlacementFailed"));
                }
                else if (!placedSuccessfully)
                {
                    if (!gameEnded && targetGridView?.Chessboard != null && currentShape != null && Debug.isDebugBuild)
                    {
                        Debug.LogWarning($"[BoardInteraction] 拖放位置无效: gridPosition=({targetGridPosition.x},{targetGridPosition.y}), reason={targetGridView.Chessboard.GetPlacementFailureReason(currentShape, targetGridPosition)}");
                    }

                    // 非棋盘拖出的形状放置失败
                    eventBus?.Publish(new ShapeDropCancelledEvent(currentShape, gameEnded ? "GameEnded" : "InvalidPosition"));
                }

                EndDrag();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[BoardInteractionController] HandlePointerUp 异常: {ex.Message}");
                // 确保拖动状态被清理
                EndDrag();
            }
        }

        /// <summary>
        /// 将形状放回原来的棋盘
        /// </summary>
        private void ReturnShapeToSource()
        {
            if (sourceGridView?.Chessboard == null || sourceBlocks == null || sourcePositions.Count == 0) return;

            Chessboard chessboard = sourceGridView.Chessboard;
            int count = Mathf.Min(sourceBlocks.Length, sourcePositions.Count);
            
            if (count == 0) return;
            
            // 检查所有位置是否都可以放置（不检查AllowPlaceShape权限）
            bool canPlaceAll = true;
            for (int i = 0; i < count; i++)
            {
                var pos = sourcePositions[i];
                if (!chessboard.IsValidPosition(pos))
                {
                    canPlaceAll = false;
                    break;
                }
                var cell = chessboard.GetCell(pos);
                if (cell == null || !cell.CanPlaceBlock)
                {
                    canPlaceAll = false;
                    break;
                }
            }
            
            if (canPlaceAll && count > 1)
            {
                // 作为整体形状放回 - 使用系统方法绕过权限检查
                Vector2Int anchorPos = sourcePositions[0];
                Vector2Int[] offsets = new Vector2Int[count];
                for (int i = 0; i < count; i++)
                {
                    offsets[i] = sourcePositions[i] - anchorPos;
                }
                
                Shape tempShape = new Shape(sourceBlocks, offsets);
                chessboard.PlaceShapeBySystem(tempShape, anchorPos);
            }
            else
            {
                // 逐个放回 - 使用系统方法绕过权限检查
                for (int i = 0; i < count; i++)
                {
                    var pos = sourcePositions[i];
                    if (chessboard.IsValidPosition(pos))
                    {
                        var cell = chessboard.GetCell(pos);
                        if (cell != null && cell.CanPlaceBlock)
                        {
                            chessboard.PlaceSingleBlockBySystem(pos, sourceBlocks[i]);
                        }
                    }
                }
            }
            
            sourceGridView.UpdateDirtyCells();
        }

        private void HandleDoubleTap(Vector3 worldPosition)
        {
            // 暂时禁用旋转功能
            // if (isDraggingShape && currentShapeView != null)
            //     RotateCurrentShape();
        }

        #endregion

        #region 形状拖动

        public void StartDraggingShape(Shape shape, Vector3 startPosition)
        {
            if (shape == null) return;

            currentShape = shape;
            isDraggingShape = true;

            if (currentShapeView == null)
                currentShapeView = CreateShapeView();

            float cellSize = 50f;
            Configs.GridConfig gridConfig = null;
            if (gridViews.Count > 0 && gridViews[0].Chessboard != null)
            {
                cellSize = gridViews[0].CellSize;
                gridConfig = gridViews[0].Chessboard.Config;
            }

            currentShapeView.Initialize(shape, cellSize, gridConfig);
            currentShapeView.SetActive(true);
            currentShapeView.StartDrag();

            // 计算动态偏移量
            if (dragOffset == Vector3.zero)
            {
                // 计算动态偏移
                CalculateDynamicOffsetForShape(shape);
                Vector3 dragPosition = startPosition + new Vector3(0, dynamicDragOffsetY / 100f, 0);
                currentShapeView.SetPosition(dragPosition);
            }
            else
            {
                // 使用记录的偏移，保持点击位置不变（从棋盘拖动时已计算过动态偏移）
                Vector3 dragPosition = startPosition + dragOffset + new Vector3(0, dynamicDragOffsetY / 100f, 0);
                currentShapeView.SetPosition(dragPosition);
            }
        }
        
        /// <summary>
        /// 计算动态偏移（简化版，没有点击位置信息）
        /// </summary>
        private void CalculateDynamicOffsetForShape(Shape shape)
        {
            if (shape == null)
            {
                dynamicDragOffsetY = baseDragOffsetY;
                return;
            }
            
            // 根据形状大小计算偏移
            int blockCount = shape.Blocks.Length;
            dynamicDragOffsetY = baseDragOffsetY + (blockCount - 1) * perBlockOffsetY;
            
            // 考虑形状的高度
            Vector2Int[] offsets = shape.GetRotatedOffsets();
            int minY = 0, maxY = 0;
            foreach (var offset in offsets)
            {
                minY = Mathf.Min(minY, offset.y);
                maxY = Mathf.Max(maxY, offset.y);
            }
            int shapeHeight = maxY - minY + 1;
            
            // 高度越大，偏移越多
            dynamicDragOffsetY += (shapeHeight - 1) * perBlockOffsetY * 0.5f;
        }

        private void EndDrag()
        {
            isDraggingShape = false;
            currentShape = null;

            // 清除来源信息
            sourceGridView = null;
            sourcePositions.Clear();
            sourceBlocks = null;
            isDraggingFromBoard = false;
            dragOffset = Vector3.zero;
            dynamicDragOffsetY = baseDragOffsetY;

            ClearHighlights();
            
            // 清除消除预览
            if (targetGridView?.Chessboard != null)
            {
                ClearLineClearPreview(targetGridView.Chessboard);
            }
            
            // 重置预览节流状态
            lastPreviewPosition = new Vector2Int(int.MinValue, int.MinValue);
            lastPreviewGridView = null;

            if (currentShapeView != null)
            {
                // 恢复参考图覆盖前的原始 Sprite（如果有）
                if (currentShapeView.HasReferenceImageOverlay)
                {
                    currentShapeView.RestoreOriginalSprites();
                }
                currentShapeView.EndDrag();
                currentShapeView.SetActive(false);
            }

            targetGridView = null;
        }

        #endregion

        #region 放置预览

        private void UpdatePlacementPreview(Vector3 worldPosition)
        {
            ClearHighlights();

            if (currentShapeView == null)
            {
                targetGridView = null;
                return;
            }

            // 使用ShapeView的实际位置来判断目标Grid和计算网格坐标
            Vector3 shapeWorldPos = currentShapeView.transform.position;
            
            GridView newTargetGridView = GetGridViewAtPosition(shapeWorldPos);
            if (newTargetGridView?.Chessboard == null)
            {
                // 形状移出棋盘范围，清除之前的消除预览
                if (targetGridView?.Chessboard != null)
                {
                    ClearLineClearPreview(targetGridView.Chessboard);
                }
                targetGridView = null;
                currentShapeView.SetValidPlacement(false);
                return;
            }
            
            // 如果Grid不允许放置，不显示任何预览
            if (!newTargetGridView.Chessboard.Config.AllowPlaceShape)
            {
                // 清除之前的消除预览
                if (targetGridView?.Chessboard != null)
                {
                    ClearLineClearPreview(targetGridView.Chessboard);
                }
                targetGridView = null;
                currentShapeView.SetValidPlacement(false);
                return;
            }

            targetGridView = newTargetGridView;
            
            // 锚点位置就是ShapeView的位置对应的网格坐标
            targetGridPosition = targetGridView.WorldToGridPosition(shapeWorldPos);

            bool canPlace = targetGridView.Chessboard.CanPlaceShape(currentShape, targetGridPosition);
            currentShapeView.SetValidPlacement(canPlace);
            HighlightTargetCells(canPlace);
            
            // 检测并发布消除预览事件（带节流）
            // 节流：只有位置变化或超过更新间隔时才更新预览
            float currentTime = Time.time;
            bool positionChanged = targetGridPosition != lastPreviewPosition || targetGridView != lastPreviewGridView;
            bool intervalPassed = currentTime - lastPreviewUpdateTime >= PREVIEW_UPDATE_INTERVAL;
            
            if (positionChanged || intervalPassed)
            {
                lastPreviewUpdateTime = currentTime;
                lastPreviewPosition = targetGridPosition;
                lastPreviewGridView = targetGridView;
                
                // 发布拖动预览事件（用于通用消除预览）
                eventBus?.Publish(new ShapeDragPreviewEvent(
                    currentShape,
                    targetGridView.Chessboard,
                    targetGridPosition,
                    canPlace,
                    currentShapeView
                ));
                
                if (canPlace)
                {
                    CheckAndPublishLineClearPreview(targetGridView.Chessboard, currentShape, targetGridPosition);
                }
                else
                {
                    // 无法放置时清除预览
                    ClearLineClearPreview(targetGridView.Chessboard);
                }
            }
        }
        
        /// <summary>
        /// 检测放置形状后会消除的行列，并发布预览事件
        /// </summary>
        private void CheckAndPublishLineClearPreview(Chessboard chessboard, Shape shape, Vector2Int position)
        {
            if (chessboard == null || shape == null || eventBus == null) return;
            
            cachedPreviewRows.Clear();
            cachedPreviewColumns.Clear();
            
            var config = chessboard.Config;
            if (config == null) return;
            
            int width = config.Width;
            int height = config.Height;
            
            // 获取形状的偏移
            Vector2Int[] offsets = shape.GetRotatedOffsets();
            
            // 模拟放置后检测哪些行列会满
            // 统计每行每列会增加的方块数
            Dictionary<int, int> rowAdditions = new Dictionary<int, int>();
            Dictionary<int, int> colAdditions = new Dictionary<int, int>();
            
            foreach (var offset in offsets)
            {
                Vector2Int cellPos = position + offset;
                if (chessboard.IsValidPosition(cellPos))
                {
                    // 只统计空格子
                    if (!chessboard.HasBlockAt(cellPos))
                    {
                        if (!rowAdditions.ContainsKey(cellPos.y))
                            rowAdditions[cellPos.y] = 0;
                        rowAdditions[cellPos.y]++;
                        
                        if (!colAdditions.ContainsKey(cellPos.x))
                            colAdditions[cellPos.x] = 0;
                        colAdditions[cellPos.x]++;
                    }
                }
            }
            
            // 检测哪些行会满
            foreach (var kvp in rowAdditions)
            {
                int row = kvp.Key;
                int additions = kvp.Value;
                int currentCount = chessboard.GetRowBlockCount(row);
                if (currentCount + additions >= width)
                {
                    cachedPreviewRows.Add(row);
                }
            }
            
            // 检测哪些列会满
            foreach (var kvp in colAdditions)
            {
                int col = kvp.Key;
                int additions = kvp.Value;
                int currentCount = chessboard.GetColumnBlockCount(col);
                if (currentCount + additions >= height)
                {
                    cachedPreviewColumns.Add(col);
                }
            }
            
            // 发布预览事件
            eventBus.Publish(new LineClearPreviewEvent(
                new List<int>(cachedPreviewRows),
                new List<int>(cachedPreviewColumns),
                chessboard,
                shape
            ));
        }
        
        /// <summary>
        /// 清除消除预览
        /// </summary>
        private void ClearLineClearPreview(Chessboard chessboard)
        {
            if (eventBus == null) return;
            
            // 发布空的预览事件来清除特效
            eventBus.Publish(new LineClearPreviewEvent(
                new List<int>(),
                new List<int>(),
                chessboard,
                null
            ));
        }

        private void HighlightTargetCells(bool validPlacement)
        {
            if (targetGridView == null || currentShape == null) return;

            // 无效放置时可配置为完全不显示预览
            if (!validPlacement && hidePreviewWhenCannotPlace) return;
            
            // 再次检查，确保不会在不允许放置的Grid上显示预览
            if (!targetGridView.Chessboard.Config.AllowPlaceShape) return;

            Vector2Int[] offsets = currentShape.GetRotatedOffsets();
            Block[] blocks = currentShape.Blocks;
            highlightedCells.Clear();

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2Int cellPos = targetGridPosition + offsets[i];
                if (targetGridView.IsValidCellPosition(cellPos))
                {
                    highlightedCells.Add(cellPos);
                    
                    // 只在空格子上显示预览虚影，避免与已有方块重叠导致颜色变化
                    CellView cellView = targetGridView.GetCellView(cellPos);
                    if (cellView != null && i < blocks.Length && blocks[i].Type != null)
                    {
                        // 检查格子是否已有方块
                        bool hasBlock = targetGridView.Chessboard.HasBlockAt(cellPos);
                        if (!hasBlock)
                        {
                            cellView.ShowPreview(blocks[i].Type);
                        }
                    }
                }
            }

            // 如果放置无效，还是显示高亮提示
            if (!validPlacement)
            {
                targetGridView.HighlightCells(highlightedCells, true);
            }
        }

        private void ClearHighlights()
        {
            // 清除所有预览虚影
            foreach (var gridView in gridViews)
            {
                if (gridView == null) continue;
                
                gridView.ClearAllHighlights();
                gridView.ClearAllPreviews();
            }
            highlightedCells.Clear();
        }

        #endregion

        #region 形状放置

        private bool TryPlaceCurrentShape()
        {
            if (gameSession == null || currentShape == null || targetGridView == null) return false;

            Chessboard targetChessboard = targetGridView.Chessboard;
            if (targetChessboard == null) return false;

            // 记录源Grid信息（在放置前，因为放置后会清除）
            GridView sourceGrid = isDraggingFromBoard ? sourceGridView : null;

            // 获取主方块类型 ID 传递给 GameSession 用于后续特效判断
            string mainBlockTypeId = null;
            if (currentShape.Blocks != null && currentShape.Blocks.Length > 0 && currentShape.Blocks[0].IsValid)
            {
                mainBlockTypeId = currentShape.Blocks[0].Type?.TypeId;
            }

            // 放置时不自动检测失败，等填充完成后再检测
            bool success = gameSession.TryPlaceShape(
                currentShape,
                targetChessboard,
                targetGridPosition,
                mainBlockTypeId,
                autoCheckGameOver: false,
                sourceChessboard: sourceGrid?.Chessboard);
            if (success)
            {
                targetGridView.UpdateDirtyCells();
                
                // 检查源Grid是否需要自动填充（形状被拖走后，源Grid变空）
                if (sourceGrid != null && sourceGrid.Chessboard != null)
                {
                    CheckAndRefillSourceGrid(sourceGrid);
                }
                
                // ChallengeLevel's mechanic bridge performs one post-clear
                // sync on the next frame (special blocks intercept the native
                // clear first). Delay its no-move check until that sync has
                // also refilled the native queue. Ordinary levels retain the
                // original immediate check.
                if (gameSession.LevelConfig != null
                    && gameSession.LevelConfig.EnableSpecialMechanics)
                {
                    StartCoroutine(CheckChallengeGameOverNextFrame());
                }
                else
                {
                    gameSession.CheckGameOver();
                }
            }

            return success;
        }

        private IEnumerator CheckChallengeGameOverNextFrame()
        {
            yield return null;
            // MechanicPreviewBridge's post-clear coroutine also starts on the
            // placement event. Give it a full frame to mirror special-cell
            // occupancy and reconcile the queue before checking no-move.
            yield return null;
            if (gameSession != null && gameSession.State == GameState.Playing)
            {
                gameSession.CheckGameOver();
            }
        }
        
        /// <summary>
        /// 检查并填充源Grid（如果配置了自动填充且为空）
        /// </summary>
        private void CheckAndRefillSourceGrid(GridView sourceGrid)
        {
            var chessboard = sourceGrid.Chessboard;
            if (chessboard == null || chessboard.Config == null) return;
            if (gameSession.IsExternalSlotOwned(chessboard)) return;
            
            // 只有配置了自动填充且Grid为空时才填充
            if (!chessboard.Config.AutoRefillWhenEmpty) return;
            if (!chessboard.IsEmpty()) return;
            
            // 通过GameSession触发填充
            int chessboardIndex = gameSession.Chessboards.IndexOf(chessboard);
            if (chessboardIndex >= 0)
            {
                Debug.Log($"[BoardInteraction] 源Grid {chessboardIndex} 为空，触发自动填充");
                gameSession.RefillEmptyAutoFillGrid(chessboard, chessboardIndex);
                sourceGrid.UpdateDirtyCells();
            }
        }

        #endregion

        #region 形状旋转

        public void RotateCurrentShape()
        {
            if (currentShapeView == null || currentShape == null) return;
            
            currentShapeView.Rotate(rotationDegrees);

            if (isDraggingShape && targetGridView != null)
            {
                bool canPlace = targetGridView.Chessboard.CanPlaceShape(currentShape, targetGridPosition);
                currentShapeView.SetValidPlacement(canPlace);
                ClearHighlights();
                HighlightTargetCells(canPlace);
            }
        }

        public void RotateCurrentShapeCounterClockwise()
        {
            if (currentShapeView == null || currentShape == null) return;
            
            currentShapeView.Rotate(-rotationDegrees);

            if (isDraggingShape && targetGridView != null)
            {
                bool canPlace = targetGridView.Chessboard.CanPlaceShape(currentShape, targetGridPosition);
                currentShapeView.SetValidPlacement(canPlace);
                ClearHighlights();
                HighlightTargetCells(canPlace);
            }
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 查找棋盘上第一个有方块的位置
        /// </summary>
        private Vector2Int? FindFirstBlockPosition(Chessboard chessboard)
        {
            if (chessboard == null) return null;
            
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    if (chessboard.HasBlockAt(pos))
                    {
                        return pos;
                    }
                }
            }
            return null;
        }

        private GridView GetGridViewAtPosition(Vector3 worldPosition)
        {
            foreach (var gridView in gridViews)
            {
                if (gridView?.Chessboard == null) continue;
                Vector2Int gridPos = gridView.WorldToGridPosition(worldPosition);
                if (gridView.Chessboard.IsValidPosition(gridPos))
                    return gridView;
            }
            return null;
        }

        private ShapeView CreateShapeView()
        {
            GameObject shapeObj = new GameObject("DragShapeView");
            shapeObj.transform.SetParent(shapeViewContainer);
            return shapeObj.AddComponent<ShapeView>();
        }

        #endregion

        private void OnDestroy()
        {
            if (inputHandler != null)
            {
                inputHandler.OnPointerDown -= HandlePointerDown;
                inputHandler.OnPointerDrag -= HandlePointerDrag;
                inputHandler.OnPointerUp -= HandlePointerUp;
                inputHandler.OnDoubleTap -= HandleDoubleTap;
            }

            if (currentShapeView != null)
                Destroy(currentShapeView.gameObject);
        }
    }
}
