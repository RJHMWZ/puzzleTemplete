using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 布局进度管理器 - 管理棋盘布局切换和初始化
    /// </summary>
    public class LayoutProgressionManager
    {
        private readonly LevelConfig levelConfig;
        private readonly IEventBus eventBus;
        private readonly ShapeFactory shapeFactory;
        private readonly ShapeQueueManager shapeQueueManager;
        private readonly ExternalShapeRoundQueue externalShapeQueue;

        // 槽位布局跟踪：棋盘索引 -> (槽位ID, 当前布局索引)
        private readonly Dictionary<int, (string slotId, int layoutIndex)> chessboardSlotInfo;
        private readonly Dictionary<Chessboard, Shape> slotShapes = new Dictionary<Chessboard, Shape>();

        public LayoutProgressionManager(LevelConfig config, IEventBus eventBus, ShapeFactory shapeFactory, ShapeQueueManager shapeQueueManager, ExternalShapeRoundQueue externalShapeQueue = null)
        {
            this.levelConfig = config;
            this.eventBus = eventBus;
            this.shapeFactory = shapeFactory;
            this.shapeQueueManager = shapeQueueManager;
            this.externalShapeQueue = externalShapeQueue;
            this.chessboardSlotInfo = new Dictionary<int, (string, int)>();
        }

        /// <summary>
        /// 初始化所有棋盘
        /// </summary>
        public List<Chessboard> InitializeChessboards()
        {
            var chessboards = new List<Chessboard>();
            chessboardSlotInfo.Clear();

            if (levelConfig?.GridConfigs == null) return chessboards;

            var initialGrids = levelConfig.GetAllInitialGrids();
            int chessboardIndex = 0;

            foreach (var gridEntry in initialGrids)
            {
                if (gridEntry?.Config == null) continue;

                var chessboard = new Chessboard();
                chessboard.Initialize(gridEntry.Config);

                ApplyCellStates(chessboard, gridEntry);
                ApplyInitialBlocks(chessboard, gridEntry);

                chessboards.Add(chessboard);
                chessboardSlotInfo[chessboardIndex] = (gridEntry.SlotId, 0);

                Debug.Log($"[LayoutManager] 初始化槽位 {gridEntry.SlotId}: {gridEntry.GridName}");
                chessboardIndex++;
            }
            
            // 对设置了自动填充且为空的Grid进行初始填充
            for (int i = 0; i < chessboards.Count; i++)
            {
                var chessboard = chessboards[i];
                var gridEntry = initialGrids[i];
                
                if (gridEntry?.Config != null && 
                    gridEntry.Config.AutoRefillWhenEmpty && 
                    chessboard.IsEmpty())
                {
                    Debug.Log($"[LayoutManager] 初始填充自动填充Grid {i}: {gridEntry.GridName}");
                    RefillChessboard(chessboard, i);
                }
            }

            return chessboards;
        }

        /// <summary>
        /// 尝试切换到下一个布局
        /// </summary>
        public void TrySwitchToNextLayout(Chessboard chessboard, int chessboardIndex)
        {
            if (!chessboardSlotInfo.TryGetValue(chessboardIndex, out var slotInfo))
            {
                Debug.LogWarning($"[LayoutManager] 找不到棋盘 {chessboardIndex} 的槽位信息");
                return;
            }

            string slotId = slotInfo.slotId;
            int nextLayoutIndex = slotInfo.layoutIndex + 1;

            var nextGridEntry = levelConfig.GetGridForSlot(slotId, nextLayoutIndex);

            if (nextGridEntry?.Config != null)
            {
                Debug.Log($"[LayoutManager] 槽位 {slotId} 切换到布局 {nextLayoutIndex}: {nextGridEntry.GridName}");

                chessboardSlotInfo[chessboardIndex] = (slotId, nextLayoutIndex);

                chessboard.Initialize(nextGridEntry.Config);
                ApplyCellStates(chessboard, nextGridEntry);
                ApplyInitialBlocks(chessboard, nextGridEntry);

                eventBus?.Publish(new LayoutChangedEvent(chessboard, chessboardIndex, slotId, nextLayoutIndex, nextGridEntry));
            }
            else
            {
                Debug.Log($"[LayoutManager] 槽位 {slotId} 没有更多布局");

                var currentGridEntry = levelConfig.GetGridForSlot(slotId, slotInfo.layoutIndex);
                if (currentGridEntry?.Config != null && currentGridEntry.Config.AutoRefillWhenEmpty)
                {
                    Debug.Log($"[LayoutManager] 自动填充棋盘 {chessboardIndex}");
                    RefillChessboard(chessboard, chessboardIndex);
                }
            }
        }

        /// <summary>
        /// 获取槽位信息
        /// </summary>
        public (string slotId, int layoutIndex)? GetSlotInfo(int chessboardIndex)
        {
            if (chessboardSlotInfo.TryGetValue(chessboardIndex, out var info))
                return info;
            return null;
        }

        public bool TryGetSlotShape(Chessboard chessboard, out Shape shape)
        {
            shape = null;
            return chessboard != null && slotShapes.TryGetValue(chessboard, out shape) && shape != null;
        }

        public void SetSlotShape(Chessboard chessboard, Shape shape)
        {
            if (chessboard == null) return;
            if (shape == null) slotShapes.Remove(chessboard);
            else slotShapes[chessboard] = shape;
        }

        /// <summary>
        /// 应用格子状态
        /// </summary>
        public void ApplyCellStates(Chessboard chessboard, GridConfigEntry gridEntry)
        {
            if (gridEntry.CellStates == null) return;

            foreach (var cellState in gridEntry.CellStates)
            {
                var cell = chessboard.GetCell(cellState.Position);
                if (cell == null) continue;

                cell.State = cellState.State switch
                {
                    CellStateType.Unavailable => CellState.Unavailable,
                    CellStateType.Locked => CellState.Locked,
                    _ => CellState.Available
                };
            }
        }

        /// <summary>
        /// 应用初始方块
        /// </summary>
        public void ApplyInitialBlocks(Chessboard chessboard, GridConfigEntry gridEntry)
        {
            if (gridEntry.InitialBlocks == null || gridEntry.InitialBlocks.Length == 0)
                return;

            var collection = levelConfig.BlockTypeCollection;
            if (collection == null)
            {
                Debug.LogWarning("LayoutManager: BlockTypeCollection is null!");
                return;
            }

            // 创建随机数生成器用于随机颜色
            var random = new System.Random();

            // 按分组ID分类方块
            var groupedBlocks = new Dictionary<int, List<InitialBlockData>>();

            foreach (var blockData in gridEntry.InitialBlocks)
            {
                if (string.IsNullOrEmpty(blockData.BlockTypeId) && !blockData.UseRandomColor) continue;
                
                // 使用 GetActualBlockTypeId 处理随机颜色逻辑
                string actualTypeId = blockData.GetActualBlockTypeId(collection, random);
                if (string.IsNullOrEmpty(actualTypeId)) continue;
                
                var blockType = collection.GetType(actualTypeId);
                if (blockType == null) continue;

                int groupId = blockData.GroupId;
                if (!groupedBlocks.TryGetValue(groupId, out var list))
                {
                    list = new List<InitialBlockData>();
                    groupedBlocks[groupId] = list;
                }
                list.Add(blockData);
            }

            // 处理每个分组
            foreach (var kvp in groupedBlocks)
            {
                int groupId = kvp.Key;
                var blocks = kvp.Value;

                if (groupId == 0 || blocks.Count == 1)
                {
                    // 单独方块 - 使用系统方法绕过权限检查
                    foreach (var blockData in blocks)
                    {
                        // 使用 GetActualBlockTypeId 处理随机颜色
                        string actualTypeId = blockData.GetActualBlockTypeId(collection, random);
                        var blockType = collection.GetType(actualTypeId);
                        if (blockType != null)
                        {
                            chessboard.PlaceSingleBlockBySystem(blockData.Position, new Block(blockType));
                        }
                    }
                }
                else
                {
                    // 分组方块作为形状放置
                    PlaceBlockGroup(chessboard, blocks, collection, random);
                }
            }
        }

        /// <summary>
        /// 将一组方块作为形状放置
        /// </summary>
        private void PlaceBlockGroup(Chessboard chessboard, List<InitialBlockData> blocks, BlockTypeCollection collection, System.Random random)
        {
            if (blocks == null || blocks.Count == 0) return;

            Vector2Int anchor = blocks[0].Position;

            var blockArray = new Block[blocks.Count];
            var offsets = new Vector2Int[blocks.Count];

            for (int i = 0; i < blocks.Count; i++)
            {
                // 使用 GetActualBlockTypeId 处理随机颜色
                string actualTypeId = blocks[i].GetActualBlockTypeId(collection, random);
                var blockType = collection.GetType(actualTypeId);
                blockArray[i] = new Block(blockType);
                offsets[i] = blocks[i].Position - anchor;
            }

            var tempShape = new Shape(blockArray, offsets);
            chessboard.PlaceShapeBySystem(tempShape, anchor);
        }

        /// <summary>
        /// 填充棋盘
        /// </summary>
        private void RefillChessboard(Chessboard chessboard, int chessboardIndex)
        {
            // A candidate/source board owns exactly one shape.  Guard the
            // layout path as well as GameSession's refill path because a
            // layout-change event and a post-clear retry can arrive in the
            // same frame in WebGL.  Never append a second shape to a non-empty
            // queue slot.
            if (chessboard == null || !chessboard.IsEmpty())
            {
                return;
            }

            if (externalShapeQueue != null && externalShapeQueue.IsActive)
            {
                Shape externalShape;
                if (!externalShapeQueue.TryTakeNextSlot(out externalShape)) return;
                if (externalShape == null)
                {
                    ShapeVariant fillVariant;
                    if (shapeQueueManager == null || shapeFactory == null || !shapeQueueManager.TryGetRandomShape(out fillVariant))
                    {
                        externalShapeQueue.RevertLastShape();
                        Debug.LogWarning($"[ExternalPreview] Failed to fill empty external slot grid {chessboardIndex} from the template random pool.");
                        return;
                    }
                    externalShape = shapeFactory.CreateFromVariant(fillVariant, chessboard);
                    if (externalShape == null)
                    {
                        externalShapeQueue.RevertLastShape();
                        return;
                    }
                }
                var externalPosition = CalculateCenteredPosition(chessboard, externalShape);
                if (chessboard.CanPlaceShapeInternal(externalShape, externalPosition))
                {
                    chessboard.PlaceShapeBySystem(externalShape, externalPosition);
                    SetSlotShape(chessboard, externalShape);
                    eventBus?.Publish(new ShapeSlotRefilledEvent(chessboard, chessboardIndex, externalShape));
                }
                else
                {
                    externalShapeQueue.RevertLastShape();
                    Debug.LogWarning($"[ExternalPreview] Output shape does not fit slot grid {chessboardIndex}; slot was left empty.");
                }
                return;
            }

            if (shapeQueueManager == null || shapeFactory == null) return;

            // A malformed/oversized template must not permanently consume a
            // queue entry and leave the source slot empty.  Discard the bad
            // entry and keep pulling from the same native pool until a shape
            // fits the source grid (bounded to avoid a bad pool spinning).
            const int maxNativeRefillAttempts = 32;
            for (int attempt = 0; attempt < maxNativeRefillAttempts; attempt++)
            {
                if (!shapeQueueManager.TryGetNextShape(out ShapeVariant variant)) return;

                var newShape = shapeFactory.CreateFromVariant(variant, chessboard);
                if (newShape == null)
                {
                    shapeQueueManager.RevertLastShape();
                    continue;
                }

                var position = CalculateCenteredPosition(chessboard, newShape);

                // 使用系统方法放置，绕过AllowPlaceShape检查
                if (chessboard.CanPlaceShapeInternal(newShape, position))
                {
                    chessboard.PlaceShapeBySystem(newShape, position);
                    SetSlotShape(chessboard, newShape);
                    eventBus?.Publish(new ShapeSlotRefilledEvent(chessboard, chessboardIndex, newShape));
                    return;
                }

                shapeQueueManager.RevertLastShape();
                shapeFactory.ReleaseGemReservations(newShape);
                Debug.LogWarning(
                    $"[LayoutManager] 丢弃无法放入源槽位 {chessboardIndex} 的形状，继续尝试队列下一个候选。");
            }

            Debug.LogWarning($"[LayoutManager] 源槽位 {chessboardIndex} 在 {maxNativeRefillAttempts} 次尝试后仍无可用形状。");
        }

        /// <summary>
        /// 计算放置位置（水平居中，底部贴合）
        /// </summary>
        private Vector2Int CalculateCenteredPosition(Chessboard chessboard, Shape shape)
        {
            var offsets = shape.GetRotatedOffsets();
            if (offsets == null || offsets.Length == 0)
                return Vector2Int.zero;

            int minX = int.MaxValue, minY = int.MaxValue;
            int maxX = int.MinValue;

            foreach (var offset in offsets)
            {
                minX = Mathf.Min(minX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxX = Mathf.Max(maxX, offset.x);
            }

            int shapeWidth = maxX - minX + 1;

            // 水平居中
            int posX = (chessboard.Config.Width - shapeWidth) / 2 - minX;
            // 底部贴合：形状最低点放在y=0
            int posY = -minY;

            return new Vector2Int(posX, posY);
        }

        /// <summary>
        /// 清除槽位信息
        /// </summary>
        public void Clear()
        {
            chessboardSlotInfo.Clear();
            slotShapes.Clear();
        }
    }
}
