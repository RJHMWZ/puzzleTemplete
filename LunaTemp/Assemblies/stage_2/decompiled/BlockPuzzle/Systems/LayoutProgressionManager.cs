using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class LayoutProgressionManager
	{
		private readonly LevelConfig levelConfig;

		private readonly IEventBus eventBus;

		private readonly ShapeFactory shapeFactory;

		private readonly ShapeQueueManager shapeQueueManager;

		private readonly ExternalShapeRoundQueue externalShapeQueue;

		private readonly Dictionary<int, (string slotId, int layoutIndex)> chessboardSlotInfo;

		private readonly Dictionary<Chessboard, Shape> slotShapes = new Dictionary<Chessboard, Shape>();

		public LayoutProgressionManager(LevelConfig config, IEventBus eventBus, ShapeFactory shapeFactory, ShapeQueueManager shapeQueueManager, ExternalShapeRoundQueue externalShapeQueue = null)
		{
			levelConfig = config;
			this.eventBus = eventBus;
			this.shapeFactory = shapeFactory;
			this.shapeQueueManager = shapeQueueManager;
			this.externalShapeQueue = externalShapeQueue;
			chessboardSlotInfo = new Dictionary<int, (string, int)>();
		}

		public List<Chessboard> InitializeChessboards()
		{
			List<Chessboard> chessboards = new List<Chessboard>();
			chessboardSlotInfo.Clear();
			if (levelConfig?.GridConfigs == null)
			{
				return chessboards;
			}
			List<GridConfigEntry> initialGrids = levelConfig.GetAllInitialGrids();
			int chessboardIndex = 0;
			foreach (GridConfigEntry gridEntry2 in initialGrids)
			{
				if (!(gridEntry2?.Config == null))
				{
					Chessboard chessboard2 = new Chessboard();
					chessboard2.Initialize(gridEntry2.Config);
					ApplyCellStates(chessboard2, gridEntry2);
					ApplyInitialBlocks(chessboard2, gridEntry2);
					chessboards.Add(chessboard2);
					chessboardSlotInfo[chessboardIndex] = (gridEntry2.SlotId, 0);
					Debug.Log("[LayoutManager] 初始化槽位 " + gridEntry2.SlotId + ": " + gridEntry2.GridName);
					chessboardIndex++;
				}
			}
			for (int i = 0; i < chessboards.Count; i++)
			{
				Chessboard chessboard = chessboards[i];
				GridConfigEntry gridEntry = initialGrids[i];
				if (gridEntry?.Config != null && gridEntry.Config.AutoRefillWhenEmpty && chessboard.IsEmpty())
				{
					Debug.Log($"[LayoutManager] 初始填充自动填充Grid {i}: {gridEntry.GridName}");
					RefillChessboard(chessboard, i);
				}
			}
			return chessboards;
		}

		public void TrySwitchToNextLayout(Chessboard chessboard, int chessboardIndex)
		{
			if (!chessboardSlotInfo.TryGetValue(chessboardIndex, out var slotInfo))
			{
				Debug.LogWarning($"[LayoutManager] 找不到棋盘 {chessboardIndex} 的槽位信息");
				return;
			}
			string slotId = slotInfo.Item1;
			int nextLayoutIndex = slotInfo.Item2 + 1;
			GridConfigEntry nextGridEntry = levelConfig.GetGridForSlot(slotId, nextLayoutIndex);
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
				Debug.Log("[LayoutManager] 槽位 " + slotId + " 没有更多布局");
				GridConfigEntry currentGridEntry = levelConfig.GetGridForSlot(slotId, slotInfo.Item2);
				if (currentGridEntry?.Config != null && currentGridEntry.Config.AutoRefillWhenEmpty)
				{
					Debug.Log($"[LayoutManager] 自动填充棋盘 {chessboardIndex}");
					RefillChessboard(chessboard, chessboardIndex);
				}
			}
		}

		public (string slotId, int layoutIndex)? GetSlotInfo(int chessboardIndex)
		{
			if (chessboardSlotInfo.TryGetValue(chessboardIndex, out var info))
			{
				return info;
			}
			return null;
		}

		public bool TryGetSlotShape(Chessboard chessboard, out Shape shape)
		{
			shape = null;
			return chessboard != null && slotShapes.TryGetValue(chessboard, out shape) && shape != null;
		}

		public void SetSlotShape(Chessboard chessboard, Shape shape)
		{
			if (chessboard != null)
			{
				if (shape == null)
				{
					slotShapes.Remove(chessboard);
				}
				else
				{
					slotShapes[chessboard] = shape;
				}
			}
		}

		public void ApplyCellStates(Chessboard chessboard, GridConfigEntry gridEntry)
		{
			if (gridEntry.CellStates == null)
			{
				return;
			}
			CellStateData[] cellStates = gridEntry.CellStates;
			foreach (CellStateData cellState in cellStates)
			{
				Cell cell = chessboard.GetCell(cellState.Position);
				if (cell != null)
				{
					Cell cell2 = cell;
					CellStateType state = cellState.State;
					if (1 == 0)
					{
					}
					CellState state2;
					switch (state)
					{
					case CellStateType.Unavailable:
						state2 = CellState.Unavailable;
						break;
					case CellStateType.Locked:
						state2 = CellState.Locked;
						break;
					default:
						state2 = CellState.Available;
						break;
					}
					if (1 == 0)
					{
					}
					cell2.State = state2;
				}
			}
		}

		public void ApplyInitialBlocks(Chessboard chessboard, GridConfigEntry gridEntry)
		{
			if (gridEntry.InitialBlocks == null || gridEntry.InitialBlocks.Length == 0)
			{
				return;
			}
			BlockTypeCollection collection = levelConfig.BlockTypeCollection;
			if (collection == null)
			{
				Debug.LogWarning("LayoutManager: BlockTypeCollection is null!");
				return;
			}
			System.Random random = new System.Random();
			Dictionary<int, List<InitialBlockData>> groupedBlocks = new Dictionary<int, List<InitialBlockData>>();
			InitialBlockData[] initialBlocks = gridEntry.InitialBlocks;
			foreach (InitialBlockData blockData in initialBlocks)
			{
				if (string.IsNullOrEmpty(blockData.BlockTypeId) && !blockData.UseRandomColor)
				{
					continue;
				}
				string actualTypeId = blockData.GetActualBlockTypeId(collection, random);
				if (string.IsNullOrEmpty(actualTypeId))
				{
					continue;
				}
				BlockTypeData blockType = collection.GetType(actualTypeId);
				if (blockType != null)
				{
					int groupId = blockData.GroupId;
					if (!groupedBlocks.TryGetValue(groupId, out var list))
					{
						list = (groupedBlocks[groupId] = new List<InitialBlockData>());
					}
					list.Add(blockData);
				}
			}
			foreach (KeyValuePair<int, List<InitialBlockData>> kvp in groupedBlocks)
			{
				int groupId2 = kvp.Key;
				List<InitialBlockData> blocks = kvp.Value;
				if (groupId2 == 0 || blocks.Count == 1)
				{
					foreach (InitialBlockData blockData2 in blocks)
					{
						string actualTypeId2 = blockData2.GetActualBlockTypeId(collection, random);
						BlockTypeData blockType2 = collection.GetType(actualTypeId2);
						if (blockType2 != null)
						{
							chessboard.PlaceSingleBlockBySystem(blockData2.Position, new Block(blockType2));
						}
					}
				}
				else
				{
					PlaceBlockGroup(chessboard, blocks, collection, random);
				}
			}
		}

		private void PlaceBlockGroup(Chessboard chessboard, List<InitialBlockData> blocks, BlockTypeCollection collection, System.Random random)
		{
			if (blocks != null && blocks.Count != 0)
			{
				Vector2Int anchor = blocks[0].Position;
				Block[] blockArray = new Block[blocks.Count];
				Vector2Int[] offsets = new Vector2Int[blocks.Count];
				for (int i = 0; i < blocks.Count; i++)
				{
					string actualTypeId = blocks[i].GetActualBlockTypeId(collection, random);
					BlockTypeData blockType = collection.GetType(actualTypeId);
					blockArray[i] = new Block(blockType);
					offsets[i] = blocks[i].Position - anchor;
				}
				Shape tempShape = new Shape(blockArray, offsets);
				chessboard.PlaceShapeBySystem(tempShape, anchor);
			}
		}

		private void RefillChessboard(Chessboard chessboard, int chessboardIndex)
		{
			if (chessboard == null || !chessboard.IsEmpty())
			{
				return;
			}
			if (externalShapeQueue != null && externalShapeQueue.IsActive)
			{
				if (!externalShapeQueue.TryTakeNextSlot(out var externalShape))
				{
					return;
				}
				if (externalShape == null)
				{
					if (shapeQueueManager == null || shapeFactory == null || !shapeQueueManager.TryGetRandomShape(out var fillVariant))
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
				Vector2Int externalPosition = CalculateCenteredPosition(chessboard, externalShape);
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
			}
			else
			{
				if (shapeQueueManager == null || shapeFactory == null)
				{
					return;
				}
				for (int attempt = 0; attempt < 32; attempt++)
				{
					if (!shapeQueueManager.TryGetNextShape(out var variant))
					{
						return;
					}
					Shape newShape = shapeFactory.CreateFromVariant(variant, chessboard);
					if (newShape == null)
					{
						shapeQueueManager.RevertLastShape();
						continue;
					}
					Vector2Int position = CalculateCenteredPosition(chessboard, newShape);
					if (chessboard.CanPlaceShapeInternal(newShape, position))
					{
						chessboard.PlaceShapeBySystem(newShape, position);
						SetSlotShape(chessboard, newShape);
						eventBus?.Publish(new ShapeSlotRefilledEvent(chessboard, chessboardIndex, newShape));
						return;
					}
					shapeQueueManager.RevertLastShape();
					shapeFactory.ReleaseGemReservations(newShape);
					Debug.LogWarning($"[LayoutManager] 丢弃无法放入源槽位 {chessboardIndex} 的形状，继续尝试队列下一个候选。");
				}
				Debug.LogWarning($"[LayoutManager] 源槽位 {chessboardIndex} 在 {32} 次尝试后仍无可用形状。");
			}
		}

		private Vector2Int CalculateCenteredPosition(Chessboard chessboard, Shape shape)
		{
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			if (offsets == null || offsets.Length == 0)
			{
				return Vector2Int.zero;
			}
			int minX = int.MaxValue;
			int minY = int.MaxValue;
			int maxX = int.MinValue;
			Vector2Int[] array = offsets;
			for (int i = 0; i < array.Length; i++)
			{
				Vector2Int offset = array[i];
				minX = Mathf.Min(minX, offset.x);
				minY = Mathf.Min(minY, offset.y);
				maxX = Mathf.Max(maxX, offset.x);
			}
			int shapeWidth = maxX - minX + 1;
			int posX = (chessboard.Config.Width - shapeWidth) / 2 - minX;
			int posY = -minY;
			return new Vector2Int(posX, posY);
		}

		public void Clear()
		{
			chessboardSlotInfo.Clear();
			slotShapes.Clear();
		}
	}
}
