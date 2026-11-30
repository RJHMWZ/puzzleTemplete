using System;
using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// Chessboard - 棋盘，格子的容器
    /// 管理格子数组、方块放置和移除
    /// </summary>
    public class Chessboard
    {
        public GridConfig Config { get; private set; }
        public Cell[,] Cells { get; private set; }
        public float ActualCellSize { get; private set; }

        // 子系统
        private BlockCounter blockCounter;
        private DirtyTracker dirtyTracker;
        private ShapePlacementValidator placementValidator;
        private int nextPlacementReservationToken = 1;
        private readonly Dictionary<int, HashSet<Vector2Int>> placementReservationsByToken = new Dictionary<int, HashSet<Vector2Int>>();
        private readonly Dictionary<Vector2Int, int> placementReservationCounts = new Dictionary<Vector2Int, int>();

        // 形状信息存储
        private int nextShapeId = 1;
        private Dictionary<int, (Vector2Int anchor, Vector2Int[] offsets)> shapeInfo = new Dictionary<int, (Vector2Int, Vector2Int[])>();

        /// <summary>
        /// 初始化棋盘
        /// </summary>
        public void Initialize(GridConfig config)
        {
            Config = config;
            Cells = new Cell[config.Width, config.Height];

            // 初始化子系统
            blockCounter = new BlockCounter();
            blockCounter.Initialize(config.Width, config.Height);

            dirtyTracker = new DirtyTracker(IsValidPosition);
            placementValidator = new ShapePlacementValidator(this);
            nextPlacementReservationToken = 1;
            placementReservationsByToken.Clear();
            placementReservationCounts.Clear();

            // 初始化所有格子
            for (int x = 0; x < config.Width; x++)
            {
                for (int y = 0; y < config.Height; y++)
                {
                    Cells[x, y] = new Cell();
                }
            }

            CalculateCellSize();
        }

        /// <summary>
        /// 自适应计算格子大小
        /// </summary>
        public void CalculateCellSize()
        {
            if (Config == null)
            {
                ActualCellSize = 50f;
                return;
            }

            if (!Config.AutoScale)
            {
                ActualCellSize = Config.MaxCellSize;
                return;
            }

            float availableWidth = Config.FitToArea.x - Config.GridPadding * 2;
            float availableHeight = Config.FitToArea.y - Config.GridPadding * 2;

            float cellByWidth = (availableWidth - Config.CellSpacing * (Config.Width - 1)) / Config.Width;
            float cellByHeight = (availableHeight - Config.CellSpacing * (Config.Height - 1)) / Config.Height;

            ActualCellSize = Mathf.Min(cellByWidth, cellByHeight);
            ActualCellSize = Mathf.Clamp(ActualCellSize, Config.MinCellSize, Config.MaxCellSize);
        }

        /// <summary>
        /// 重新计算格子大小以适应新的区域
        /// 用于响应式布局系统在屏幕方向变化时动态调整格子大小
        /// </summary>
        /// <param name="fitToArea">新的自适应区域</param>
        /// <param name="scaleFactor">全局缩放因子，默认为1.0</param>
        public void RecalculateCellSize(Vector2 fitToArea, float scaleFactor = 1.0f)
        {
            if (Config == null || !Config.AutoScale) return;

            float availableWidth = fitToArea.x - Config.GridPadding * 2;
            float availableHeight = fitToArea.y - Config.GridPadding * 2;

            float cellSizeByWidth = (availableWidth - (Config.Width - 1) * Config.CellSpacing) / Config.Width;
            float cellSizeByHeight = (availableHeight - (Config.Height - 1) * Config.CellSpacing) / Config.Height;

            float newCellSize = Mathf.Min(cellSizeByWidth, cellSizeByHeight);
            newCellSize = Mathf.Clamp(newCellSize, Config.MinCellSize, Config.MaxCellSize);
            newCellSize *= scaleFactor;

            ActualCellSize = newCellSize;
        }

        #region 脏标记机制（委托给 DirtyTracker）

        public void MarkDirty(Vector2Int position, DirtyFlag flag = DirtyFlag.BlockChanged)
            => dirtyTracker.Mark(position, flag);

        public IEnumerable<Vector2Int> GetDirtyCells() => dirtyTracker.GetDirtyCells();
        public IEnumerable<KeyValuePair<Vector2Int, DirtyFlag>> GetDirtyCellsWithFlags() => dirtyTracker.GetDirtyCellsWithFlags();
        public DirtyFlag GetDirtyFlag(Vector2Int position) => dirtyTracker.GetFlag(position);
        public void ClearDirtyFlags() => dirtyTracker.Clear();
        public bool HasDirtyCells() => dirtyTracker.HasDirty;

        #endregion

        #region 位置验证

        public bool IsValidPosition(Vector2Int pos)
        {
            return pos.x >= 0 && pos.x < Config.Width &&
                   pos.y >= 0 && pos.y < Config.Height;
        }

        public Cell GetCell(Vector2Int position)
        {
            if (!IsValidPosition(position)) return null;
            return Cells[position.x, position.y];
        }

        public Cell GetCell(int x, int y) => GetCell(new Vector2Int(x, y));

        #endregion

        #region 形状放置检查（委托给 ShapePlacementValidator）

        public bool CanPlaceShape(Shape shape, Vector2Int position)
        {
            if (!Config.AllowPlaceShape || shape == null) return false;
            return CanPlaceShapeInternal(shape, position);
        }
        
        /// <summary>
        /// 内部检查是否可以放置形状（不检查AllowPlaceShape权限）
        /// </summary>
        public bool CanPlaceShapeInternal(Shape shape, Vector2Int position)
        {
            if (shape == null) return false;

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            // A candidate is one shape, so two cells of that shape must never
            // resolve to the same board coordinate.  Without this invariant a
            // malformed/partially deserialized template can overwrite one
            // Cell repeatedly and make the queue appear to contain stacked
            // blocks at a single slot.
            var occupiedPositions = new HashSet<Vector2Int>();
            foreach (var offset in offsets)
            {
                Vector2Int cellPos = position + offset;
                if (!occupiedPositions.Add(cellPos)) return false;
                if (!IsValidPosition(cellPos)) return false;
                if (IsPlacementReserved(cellPos)) return false;
                if (!Cells[cellPos.x, cellPos.y].CanPlaceBlock) return false;
            }
            return true;
        }

        /// <summary>
        /// Temporarily prevents player shape placement over cells whose visuals
        /// are moving while the logical board is being synchronized. Reservations
        /// are independent of Cells, block counts, matches, and clear behavior.
        /// Each call returns a token so overlapping reservations can be released
        /// independently.
        /// </summary>
        public int ReservePlacementCells(IEnumerable<Vector2Int> positions)
        {
            if (positions == null)
            {
                return 0;
            }

            var reservedPositions = new HashSet<Vector2Int>();
            foreach (Vector2Int position in positions)
            {
                if (IsValidPosition(position))
                {
                    reservedPositions.Add(position);
                }
            }

            if (reservedPositions.Count == 0)
            {
                return 0;
            }

            int token = nextPlacementReservationToken++;
            if (token <= 0)
            {
                nextPlacementReservationToken = 2;
                token = 1;
                while (placementReservationsByToken.ContainsKey(token))
                {
                    token = nextPlacementReservationToken++;
                    if (token <= 0)
                    {
                        nextPlacementReservationToken = 2;
                        token = 1;
                    }
                }
            }

            placementReservationsByToken[token] = reservedPositions;
            foreach (Vector2Int position in reservedPositions)
            {
                placementReservationCounts.TryGetValue(position, out int count);
                placementReservationCounts[position] = count + 1;
            }

            return token;
        }

        /// <summary>
        /// Releases only the cells associated with this reservation token.
        /// </summary>
        public bool ReleasePlacementReservation(int token)
        {
            if (token <= 0 || !placementReservationsByToken.TryGetValue(token, out HashSet<Vector2Int> positions))
            {
                return false;
            }

            placementReservationsByToken.Remove(token);
            foreach (Vector2Int position in positions)
            {
                if (!placementReservationCounts.TryGetValue(position, out int count))
                {
                    continue;
                }

                if (count <= 1)
                {
                    placementReservationCounts.Remove(position);
                }
                else
                {
                    placementReservationCounts[position] = count - 1;
                }
            }

            return true;
        }

        public void ReleaseAllPlacementReservations()
        {
            placementReservationsByToken.Clear();
            placementReservationCounts.Clear();
        }

        public bool IsPlacementReserved(Vector2Int position)
        {
            return placementReservationCounts.TryGetValue(position, out int count) && count > 0;
        }

        /// <summary>
        /// Returns a diagnostic reason for a rejected placement.  The normal
        /// CanPlaceShape path intentionally stays allocation-free; this method
        /// is only used by interaction diagnostics when a user reports that a
        /// visually empty cell cannot accept a piece.
        /// </summary>
        public string GetPlacementFailureReason(Shape shape, Vector2Int position)
        {
            if (Config == null)
            {
                return "棋盘尚未初始化";
            }

            if (shape == null)
            {
                return "形状为空";
            }

            if (!Config.AllowPlaceShape)
            {
                return "棋盘配置 AllowPlaceShape=false";
            }

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            if (offsets == null || offsets.Length == 0)
            {
                return "形状没有有效格子";
            }

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2Int cellPos = position + offsets[i];
                if (!IsValidPosition(cellPos))
                {
                    return $"形状格 {i} 越界: ({cellPos.x},{cellPos.y})";
                }

                if (IsPlacementReserved(cellPos))
                {
                    return $"Shape cell {i} is temporarily reserved at ({cellPos.x},{cellPos.y})";
                }

                Cell cell = Cells[cellPos.x, cellPos.y];
                if (cell == null)
                {
                    return $"形状格 {i} 对应棋盘格为空: ({cellPos.x},{cellPos.y})";
                }

                if (!cell.CanPlaceBlock)
                {
                    string currentTypeId = cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.Type != null
                        ? cell.CurrentBlock.Value.Type.TypeId
                        : "none";
                    return $"形状格 {i} 被占用或不可用: ({cellPos.x},{cellPos.y}), state={cell.State}, currentType={currentTypeId}";
                }
            }

            return null;
        }

        public bool CanPlaceShapeAnywhere(Shape shape) => placementValidator.CanPlaceAnywhere(shape);
        public bool CanPlaceShapeAnywhereWithRotation(Shape shape) => placementValidator.CanPlaceAnywhereWithRotation(shape);
        public List<Vector2Int> GetValidPlacementPositions(Shape shape) => placementValidator.GetValidPositions(shape);

        #endregion

        #region 形状放置和移除

        /// <summary>
        /// 在指定位置放置形状，返回分配的形状ID
        /// </summary>
        public int PlaceShape(Shape shape, Vector2Int position)
        {
            return PlaceShapeInternal(shape, position, checkPermission: true);
        }
        
        /// <summary>
        /// 在指定位置放置形状（系统内部使用，绕过权限检查）
        /// </summary>
        public int PlaceShapeBySystem(Shape shape, Vector2Int position)
        {
            return PlaceShapeInternal(shape, position, checkPermission: false);
        }
        
        /// <summary>
        /// 内部放置形状方法
        /// </summary>
        private int PlaceShapeInternal(Shape shape, Vector2Int position, bool checkPermission)
        {
            bool canPlace = checkPermission 
                ? CanPlaceShape(shape, position) 
                : CanPlaceShapeInternal(shape, position);
            
            if (!canPlace) return -1;

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            int blockCount = Mathf.Min(offsets.Length, shape.Blocks.Length);
            if (blockCount == 0) return -1;

            int shapeId = nextShapeId++;

            // 存储形状信息
            Vector2Int[] actualOffsets = new Vector2Int[blockCount];
            Array.Copy(offsets, actualOffsets, blockCount);
            shapeInfo[shapeId] = (position, actualOffsets);

            for (int i = 0; i < blockCount; i++)
            {
                Vector2Int cellPos = position + offsets[i];
                SetBlock(cellPos.x, cellPos.y, shape.Blocks[i], shapeId);
            }

            return shapeId;
        }

        /// <summary>
        /// 放置单个方块
        /// </summary>
        public bool PlaceSingleBlock(Vector2Int position, Block block)
        {
            return PlaceSingleBlockInternal(position, block, checkPermission: true);
        }
        
        /// <summary>
        /// 放置单个方块（系统内部使用，绕过权限检查）
        /// </summary>
        public bool PlaceSingleBlockBySystem(Vector2Int position, Block block)
        {
            return PlaceSingleBlockInternal(position, block, checkPermission: false);
        }

        /// <summary>
        /// Replaces an already occupied cell without changing the shape that
        /// owns it. This is intentionally a system-only operation used when a
        /// ChallengeLevel queue item has exceeded or completed its gem budget;
        /// the queue slot must keep its footprint while the visual gem is
        /// removed. Ordinary player placement remains permission-checked.
        /// </summary>
        public bool ReplaceBlockBySystem(Vector2Int position, Block block)
        {
            if (!IsValidPosition(position) || !block.IsValid)
            {
                return false;
            }

            Cell cell = Cells[position.x, position.y];
            if (cell == null || !cell.CurrentBlock.HasValue || !cell.CurrentBlock.Value.IsValid)
            {
                return false;
            }

            SetBlock(position.x, position.y, block, cell.ShapeId);
            return true;
        }
        
        /// <summary>
        /// 内部放置单个方块方法
        /// </summary>
        private bool PlaceSingleBlockInternal(Vector2Int position, Block block, bool checkPermission)
        {
            if (checkPermission && !Config.AllowPlaceShape) return false;
            if (!IsValidPosition(position)) return false;

            var cell = Cells[position.x, position.y];
            if (!cell.CanPlaceBlock) return false;

            SetBlock(position.x, position.y, block, 0);
            return true;
        }

        /// <summary>
        /// 设置方块（内部方法）
        /// </summary>
        private void SetBlock(int x, int y, Block? block, int shapeId)
        {
            var cell = Cells[x, y];
            bool hadBlock = cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid;
            bool hasBlock = block.HasValue && block.Value.IsValid;

            cell.CurrentBlock = block;
            cell.ShapeId = hasBlock ? shapeId : 0;
            MarkDirty(new Vector2Int(x, y));

            // 更新计数器
            if (!hadBlock && hasBlock)
                blockCounter.Increment(x, y);
            else if (hadBlock && !hasBlock)
                blockCounter.Decrement(x, y);
        }

        /// <summary>
        /// 根据形状 ID 移除整个形状
        /// </summary>
        public Block[] RemoveShapeAt(Vector2Int position, out List<Vector2Int> removedPositions)
        {
            removedPositions = new List<Vector2Int>();

            if (!Config.AllowRemoveShape || !IsValidPosition(position)) return null;

            Cell startCell = Cells[position.x, position.y];
            if (!startCell.CurrentBlock.HasValue || !startCell.CurrentBlock.Value.IsValid) return null;

            int shapeId = startCell.ShapeId;

            // 单独方块
            if (shapeId <= 0)
            {
                Block block = startCell.CurrentBlock.Value;
                SetBlock(position.x, position.y, null, 0);
                removedPositions.Add(position);
                return new Block[] { block };
            }

            // 获取形状信息
            if (!shapeInfo.TryGetValue(shapeId, out var info))
            {
                return RemoveShapeByScanning(shapeId, out removedPositions);
            }

            // 按原始偏移量顺序收集
            List<Block> removedBlocks = new List<Block>();
            Vector2Int anchor = info.anchor;
            Vector2Int[] offsets = info.offsets;

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2Int pos = anchor + offsets[i];
                if (IsValidPosition(pos))
                {
                    var cell = Cells[pos.x, pos.y];
                    if (cell.ShapeId == shapeId && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
                    {
                        removedBlocks.Add(cell.CurrentBlock.Value);
                        removedPositions.Add(pos);
                    }
                }
            }

            // 移除所有方块
            foreach (var pos in removedPositions)
            {
                SetBlock(pos.x, pos.y, null, 0);
            }

            shapeInfo.Remove(shapeId);
            return removedBlocks.ToArray();
        }

        /// <summary>
        /// 通过扫描移除形状（回退方法）
        /// </summary>
        private Block[] RemoveShapeByScanning(int shapeId, out List<Vector2Int> removedPositions)
        {
            removedPositions = new List<Vector2Int>();
            List<Block> blocks = new List<Block>();

            for (int y = 0; y < Config.Height; y++)
            {
                for (int x = 0; x < Config.Width; x++)
                {
                    var cell = Cells[x, y];
                    if (cell.ShapeId == shapeId && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
                    {
                        blocks.Add(cell.CurrentBlock.Value);
                        removedPositions.Add(new Vector2Int(x, y));
                    }
                }
            }

            foreach (var pos in removedPositions)
            {
                SetBlock(pos.x, pos.y, null, 0);
            }

            shapeInfo.Remove(shapeId);
            return blocks.ToArray();
        }

        /// <summary>
        /// 使用洪水填充移除相连的方块
        /// </summary>
        public Block[] RemoveConnectedBlocksAt(Vector2Int position, out List<Vector2Int> removedPositions)
        {
            removedPositions = new List<Vector2Int>();

            if (!Config.AllowRemoveShape || !IsValidPosition(position)) return null;

            Cell startCell = Cells[position.x, position.y];
            if (!startCell.CurrentBlock.HasValue || !startCell.CurrentBlock.Value.IsValid) return null;

            var connectedPositions = FindConnectedBlocks(position);
            if (connectedPositions.Count == 0) return null;

            Block[] removedBlocks = new Block[connectedPositions.Count];
            for (int i = 0; i < connectedPositions.Count; i++)
            {
                var pos = connectedPositions[i];
                removedBlocks[i] = Cells[pos.x, pos.y].CurrentBlock.Value;
                SetBlock(pos.x, pos.y, null, 0);
            }

            removedPositions = connectedPositions;
            return removedBlocks;
        }

        private List<Vector2Int> FindConnectedBlocks(Vector2Int startPosition)
        {
            var result = new List<Vector2Int>();
            var visited = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();

            queue.Enqueue(startPosition);
            visited.Add(startPosition);

            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var currentCell = Cells[current.x, current.y];

                if (!currentCell.CurrentBlock.HasValue || !currentCell.CurrentBlock.Value.IsValid)
                    continue;

                result.Add(current);

                foreach (var dir in directions)
                {
                    var neighbor = current + dir;
                    if (!IsValidPosition(neighbor) || visited.Contains(neighbor))
                        continue;

                    var neighborCell = Cells[neighbor.x, neighbor.y];
                    if (neighborCell.CurrentBlock.HasValue && neighborCell.CurrentBlock.Value.IsValid)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return result;
        }

        public bool HasBlockAt(Vector2Int position)
        {
            if (!IsValidPosition(position)) return false;
            var cell = Cells[position.x, position.y];
            return cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid;
        }

        public int GetShapeIdAt(Vector2Int position)
        {
            if (!IsValidPosition(position)) return 0;
            return Cells[position.x, position.y].ShapeId;
        }

        public void ClearCell(Vector2Int position)
        {
            if (!IsValidPosition(position)) return;

            Cell cell = Cells[position.x, position.y];
            if (cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
            {
                SetBlock(position.x, position.y, null, 0);
            }
        }

        #endregion

        #region 行列消除检测（委托给 BlockCounter）

        public bool IsRowFull(int y) => blockCounter.IsRowFull(y);
        public bool IsColumnFull(int x) => blockCounter.IsColumnFull(x);
        public int GetRowBlockCount(int y) => blockCounter.GetRowCount(y);
        public int GetColumnBlockCount(int x) => blockCounter.GetColumnCount(x);

        #endregion

        #region 辅助方法

        public float GetTotalWidth() => Config.Width * ActualCellSize + (Config.Width - 1) * Config.CellSpacing + Config.GridPadding * 2;
        public float GetTotalHeight() => Config.Height * ActualCellSize + (Config.Height - 1) * Config.CellSpacing + Config.GridPadding * 2;

        public int GetFilledCellCount() => blockCounter.GetTotalCount();

        public bool IsEmpty() => GetFilledCellCount() == 0;

        public void Clear()
        {
            for (int x = 0; x < Config.Width; x++)
            {
                for (int y = 0; y < Config.Height; y++)
                {
                    if (Cells[x, y].CurrentBlock.HasValue && Cells[x, y].CurrentBlock.Value.IsValid)
                    {
                        Cells[x, y].Clear();
                        MarkDirty(new Vector2Int(x, y));
                    }
                }
            }

            blockCounter.Clear();
            shapeInfo.Clear();
        }

        #endregion
    }
}
