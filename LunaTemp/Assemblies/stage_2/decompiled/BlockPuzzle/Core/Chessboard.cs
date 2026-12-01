using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using UnityEngine;

namespace BlockPuzzle.Core
{
	public class Chessboard
	{
		private BlockCounter blockCounter;

		private DirtyTracker dirtyTracker;

		private ShapePlacementValidator placementValidator;

		private int nextPlacementReservationToken = 1;

		private readonly Dictionary<int, HashSet<Vector2Int>> placementReservationsByToken = new Dictionary<int, HashSet<Vector2Int>>();

		private readonly Dictionary<Vector2Int, int> placementReservationCounts = new Dictionary<Vector2Int, int>();

		private int nextShapeId = 1;

		private Dictionary<int, (Vector2Int anchor, Vector2Int[] offsets)> shapeInfo = new Dictionary<int, (Vector2Int, Vector2Int[])>();

		public GridConfig Config { get; private set; }

		public Cell[,] Cells { get; private set; }

		public float ActualCellSize { get; private set; }

		public void Initialize(GridConfig config)
		{
			Config = config;
			Cells = new Cell[config.Width, config.Height];
			blockCounter = new BlockCounter();
			blockCounter.Initialize(config.Width, config.Height);
			dirtyTracker = new DirtyTracker(IsValidPosition);
			placementValidator = new ShapePlacementValidator(this);
			nextPlacementReservationToken = 1;
			placementReservationsByToken.Clear();
			placementReservationCounts.Clear();
			for (int x = 0; x < config.Width; x++)
			{
				for (int y = 0; y < config.Height; y++)
				{
					Cells[x, y] = new Cell();
				}
			}
			CalculateCellSize();
		}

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
			float availableWidth = Config.FitToArea.x - Config.GridPadding * 2f;
			float availableHeight = Config.FitToArea.y - Config.GridPadding * 2f;
			float cellByWidth = (availableWidth - Config.CellSpacing * (float)(Config.Width - 1)) / (float)Config.Width;
			float cellByHeight = (availableHeight - Config.CellSpacing * (float)(Config.Height - 1)) / (float)Config.Height;
			ActualCellSize = Mathf.Min(cellByWidth, cellByHeight);
			ActualCellSize = Mathf.Clamp(ActualCellSize, Config.MinCellSize, Config.MaxCellSize);
		}

		public void RecalculateCellSize(Vector2 fitToArea, float scaleFactor = 1f)
		{
			if (!(Config == null) && Config.AutoScale)
			{
				float availableWidth = fitToArea.x - Config.GridPadding * 2f;
				float availableHeight = fitToArea.y - Config.GridPadding * 2f;
				float cellSizeByWidth = (availableWidth - (float)(Config.Width - 1) * Config.CellSpacing) / (float)Config.Width;
				float cellSizeByHeight = (availableHeight - (float)(Config.Height - 1) * Config.CellSpacing) / (float)Config.Height;
				float newCellSize = Mathf.Min(cellSizeByWidth, cellSizeByHeight);
				newCellSize = Mathf.Clamp(newCellSize, Config.MinCellSize, Config.MaxCellSize);
				newCellSize = (ActualCellSize = newCellSize * scaleFactor);
			}
		}

		public void MarkDirty(Vector2Int position, DirtyFlag flag = DirtyFlag.BlockChanged)
		{
			dirtyTracker.Mark(position, flag);
		}

		public IEnumerable<Vector2Int> GetDirtyCells()
		{
			return dirtyTracker.GetDirtyCells();
		}

		public IEnumerable<KeyValuePair<Vector2Int, DirtyFlag>> GetDirtyCellsWithFlags()
		{
			return dirtyTracker.GetDirtyCellsWithFlags();
		}

		public DirtyFlag GetDirtyFlag(Vector2Int position)
		{
			return dirtyTracker.GetFlag(position);
		}

		public void ClearDirtyFlags()
		{
			dirtyTracker.Clear();
		}

		public bool HasDirtyCells()
		{
			return dirtyTracker.HasDirty;
		}

		public bool IsValidPosition(Vector2Int pos)
		{
			return pos.x >= 0 && pos.x < Config.Width && pos.y >= 0 && pos.y < Config.Height;
		}

		public Cell GetCell(Vector2Int position)
		{
			if (!IsValidPosition(position))
			{
				return null;
			}
			return Cells[position.x, position.y];
		}

		public Cell GetCell(int x, int y)
		{
			return GetCell(new Vector2Int(x, y));
		}

		public bool CanPlaceShape(Shape shape, Vector2Int position)
		{
			if (!Config.AllowPlaceShape || shape == null)
			{
				return false;
			}
			return CanPlaceShapeInternal(shape, position);
		}

		public bool CanPlaceShapeInternal(Shape shape, Vector2Int position)
		{
			if (shape == null)
			{
				return false;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			HashSet<Vector2Int> occupiedPositions = new HashSet<Vector2Int>();
			Vector2Int[] array = offsets;
			foreach (Vector2Int offset in array)
			{
				Vector2Int cellPos = position + offset;
				if (!occupiedPositions.Add(cellPos))
				{
					return false;
				}
				if (!IsValidPosition(cellPos))
				{
					return false;
				}
				if (IsPlacementReserved(cellPos))
				{
					return false;
				}
				if (!Cells[cellPos.x, cellPos.y].CanPlaceBlock)
				{
					return false;
				}
			}
			return true;
		}

		public int ReservePlacementCells(IEnumerable<Vector2Int> positions)
		{
			if (positions == null)
			{
				return 0;
			}
			HashSet<Vector2Int> reservedPositions = new HashSet<Vector2Int>();
			foreach (Vector2Int position2 in positions)
			{
				if (IsValidPosition(position2))
				{
					reservedPositions.Add(position2);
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
				placementReservationCounts.TryGetValue(position, out var count);
				placementReservationCounts[position] = count + 1;
			}
			return token;
		}

		public bool ReleasePlacementReservation(int token)
		{
			if (token <= 0 || !placementReservationsByToken.TryGetValue(token, out var positions))
			{
				return false;
			}
			placementReservationsByToken.Remove(token);
			foreach (Vector2Int position in positions)
			{
				if (placementReservationCounts.TryGetValue(position, out var count))
				{
					if (count <= 1)
					{
						placementReservationCounts.Remove(position);
					}
					else
					{
						placementReservationCounts[position] = count - 1;
					}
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
			int count;
			return placementReservationCounts.TryGetValue(position, out count) && count > 0;
		}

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
					string currentTypeId = ((cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.Type != null) ? cell.CurrentBlock.Value.Type.TypeId : "none");
					return $"形状格 {i} 被占用或不可用: ({cellPos.x},{cellPos.y}), state={cell.State}, currentType={currentTypeId}";
				}
			}
			return null;
		}

		public bool CanPlaceShapeAnywhere(Shape shape)
		{
			return placementValidator.CanPlaceAnywhere(shape);
		}

		public bool CanPlaceShapeAnywhereWithRotation(Shape shape)
		{
			return placementValidator.CanPlaceAnywhereWithRotation(shape);
		}

		public List<Vector2Int> GetValidPlacementPositions(Shape shape)
		{
			return placementValidator.GetValidPositions(shape);
		}

		public int PlaceShape(Shape shape, Vector2Int position)
		{
			return PlaceShapeInternal(shape, position, true);
		}

		public int PlaceShapeBySystem(Shape shape, Vector2Int position)
		{
			return PlaceShapeInternal(shape, position, false);
		}

		private int PlaceShapeInternal(Shape shape, Vector2Int position, bool checkPermission)
		{
			if (!(checkPermission ? CanPlaceShape(shape, position) : CanPlaceShapeInternal(shape, position)))
			{
				return -1;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			int blockCount = Mathf.Min(offsets.Length, shape.Blocks.Length);
			if (blockCount == 0)
			{
				return -1;
			}
			int shapeId = nextShapeId++;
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

		public bool PlaceSingleBlock(Vector2Int position, Block block)
		{
			return PlaceSingleBlockInternal(position, block, true);
		}

		public bool PlaceSingleBlockBySystem(Vector2Int position, Block block)
		{
			return PlaceSingleBlockInternal(position, block, false);
		}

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

		private bool PlaceSingleBlockInternal(Vector2Int position, Block block, bool checkPermission)
		{
			if (checkPermission && !Config.AllowPlaceShape)
			{
				return false;
			}
			if (!IsValidPosition(position))
			{
				return false;
			}
			Cell cell = Cells[position.x, position.y];
			if (!cell.CanPlaceBlock)
			{
				return false;
			}
			SetBlock(position.x, position.y, block, 0);
			return true;
		}

		private void SetBlock(int x, int y, Block? block, int shapeId)
		{
			Cell cell = Cells[x, y];
			bool hadBlock = cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid;
			bool hasBlock = block.HasValue && block.Value.IsValid;
			cell.CurrentBlock = block;
			cell.ShapeId = (hasBlock ? shapeId : 0);
			MarkDirty(new Vector2Int(x, y));
			if (!hadBlock && hasBlock)
			{
				blockCounter.Increment(x, y);
			}
			else if (hadBlock && !hasBlock)
			{
				blockCounter.Decrement(x, y);
			}
		}

		public Block[] RemoveShapeAt(Vector2Int position, out List<Vector2Int> removedPositions)
		{
			removedPositions = new List<Vector2Int>();
			if (!Config.AllowRemoveShape || !IsValidPosition(position))
			{
				return null;
			}
			Cell startCell = Cells[position.x, position.y];
			if (!startCell.CurrentBlock.HasValue || !startCell.CurrentBlock.Value.IsValid)
			{
				return null;
			}
			int shapeId = startCell.ShapeId;
			if (shapeId <= 0)
			{
				Block block = startCell.CurrentBlock.Value;
				SetBlock(position.x, position.y, null, 0);
				removedPositions.Add(position);
				return new Block[1] { block };
			}
			if (!shapeInfo.TryGetValue(shapeId, out var info))
			{
				return RemoveShapeByScanning(shapeId, out removedPositions);
			}
			List<Block> removedBlocks = new List<Block>();
			Vector2Int anchor = info.Item1;
			Vector2Int[] offsets = info.Item2;
			for (int i = 0; i < offsets.Length; i++)
			{
				Vector2Int pos = anchor + offsets[i];
				if (IsValidPosition(pos))
				{
					Cell cell = Cells[pos.x, pos.y];
					if (cell.ShapeId == shapeId && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
					{
						removedBlocks.Add(cell.CurrentBlock.Value);
						removedPositions.Add(pos);
					}
				}
			}
			foreach (Vector2Int pos2 in removedPositions)
			{
				SetBlock(pos2.x, pos2.y, null, 0);
			}
			shapeInfo.Remove(shapeId);
			return removedBlocks.ToArray();
		}

		private Block[] RemoveShapeByScanning(int shapeId, out List<Vector2Int> removedPositions)
		{
			removedPositions = new List<Vector2Int>();
			List<Block> blocks = new List<Block>();
			for (int y = 0; y < Config.Height; y++)
			{
				for (int x = 0; x < Config.Width; x++)
				{
					Cell cell = Cells[x, y];
					if (cell.ShapeId == shapeId && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
					{
						blocks.Add(cell.CurrentBlock.Value);
						removedPositions.Add(new Vector2Int(x, y));
					}
				}
			}
			foreach (Vector2Int pos in removedPositions)
			{
				SetBlock(pos.x, pos.y, null, 0);
			}
			shapeInfo.Remove(shapeId);
			return blocks.ToArray();
		}

		public Block[] RemoveConnectedBlocksAt(Vector2Int position, out List<Vector2Int> removedPositions)
		{
			removedPositions = new List<Vector2Int>();
			if (!Config.AllowRemoveShape || !IsValidPosition(position))
			{
				return null;
			}
			Cell startCell = Cells[position.x, position.y];
			if (!startCell.CurrentBlock.HasValue || !startCell.CurrentBlock.Value.IsValid)
			{
				return null;
			}
			List<Vector2Int> connectedPositions = FindConnectedBlocks(position);
			if (connectedPositions.Count == 0)
			{
				return null;
			}
			Block[] removedBlocks = new Block[connectedPositions.Count];
			for (int i = 0; i < connectedPositions.Count; i++)
			{
				Vector2Int pos = connectedPositions[i];
				removedBlocks[i] = Cells[pos.x, pos.y].CurrentBlock.Value;
				SetBlock(pos.x, pos.y, null, 0);
			}
			removedPositions = connectedPositions;
			return removedBlocks;
		}

		private List<Vector2Int> FindConnectedBlocks(Vector2Int startPosition)
		{
			List<Vector2Int> result = new List<Vector2Int>();
			HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
			Queue<Vector2Int> queue = new Queue<Vector2Int>();
			queue.Enqueue(startPosition);
			visited.Add(startPosition);
			Vector2Int[] directions = new Vector2Int[4]
			{
				Vector2Int.up,
				Vector2Int.down,
				Vector2Int.left,
				Vector2Int.right
			};
			while (queue.Count > 0)
			{
				Vector2Int current = queue.Dequeue();
				Cell currentCell = Cells[current.x, current.y];
				if (!currentCell.CurrentBlock.HasValue || !currentCell.CurrentBlock.Value.IsValid)
				{
					continue;
				}
				result.Add(current);
				Vector2Int[] array = directions;
				foreach (Vector2Int dir in array)
				{
					Vector2Int neighbor = current + dir;
					if (IsValidPosition(neighbor) && !visited.Contains(neighbor))
					{
						Cell neighborCell = Cells[neighbor.x, neighbor.y];
						if (neighborCell.CurrentBlock.HasValue && neighborCell.CurrentBlock.Value.IsValid)
						{
							visited.Add(neighbor);
							queue.Enqueue(neighbor);
						}
					}
				}
			}
			return result;
		}

		public bool HasBlockAt(Vector2Int position)
		{
			if (!IsValidPosition(position))
			{
				return false;
			}
			Cell cell = Cells[position.x, position.y];
			return cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid;
		}

		public int GetShapeIdAt(Vector2Int position)
		{
			if (!IsValidPosition(position))
			{
				return 0;
			}
			return Cells[position.x, position.y].ShapeId;
		}

		public void ClearCell(Vector2Int position)
		{
			if (IsValidPosition(position))
			{
				Cell cell = Cells[position.x, position.y];
				if (cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
				{
					SetBlock(position.x, position.y, null, 0);
				}
			}
		}

		public bool IsRowFull(int y)
		{
			return blockCounter.IsRowFull(y);
		}

		public bool IsColumnFull(int x)
		{
			return blockCounter.IsColumnFull(x);
		}

		public int GetRowBlockCount(int y)
		{
			return blockCounter.GetRowCount(y);
		}

		public int GetColumnBlockCount(int x)
		{
			return blockCounter.GetColumnCount(x);
		}

		public float GetTotalWidth()
		{
			return (float)Config.Width * ActualCellSize + (float)(Config.Width - 1) * Config.CellSpacing + Config.GridPadding * 2f;
		}

		public float GetTotalHeight()
		{
			return (float)Config.Height * ActualCellSize + (float)(Config.Height - 1) * Config.CellSpacing + Config.GridPadding * 2f;
		}

		public int GetFilledCellCount()
		{
			return blockCounter.GetTotalCount();
		}

		public bool IsEmpty()
		{
			return GetFilledCellCount() == 0;
		}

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
	}
}
