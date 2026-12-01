using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public static class MechanicProjectAdapter
	{
		public const int ExplicitFirstNormalColorQueueValue = 8;

		public static MechanicBoardRuntime ApplyLevelToExistingChessboard(MechanicLevelConfig mechanicConfig, LevelConfig projectLevelConfig, Chessboard chessboard, MechanicVisualRegistry visualRegistry = null, bool clearBeforeApply = true)
		{
			if (mechanicConfig == null)
			{
				Debug.LogError("[MechanicProjectAdapter] Mechanic config is null.");
				return null;
			}
			if (chessboard == null)
			{
				Debug.LogError("[MechanicProjectAdapter] Target chessboard is null.");
				return null;
			}
			MechanicBoardRuntime runtime = new MechanicBoardRuntime(mechanicConfig, visualRegistry);
			if (clearBeforeApply)
			{
				chessboard.Clear();
			}
			int placedCount = ApplyRuntimeBaseBlocks(runtime, projectLevelConfig, chessboard, visualRegistry);
			return runtime;
		}

		public static Shape CreateShapeFromQueueSlot(MechanicBoardRuntime runtime, LevelConfig projectLevelConfig, int slotIndex, MechanicVisualRegistry visualRegistry = null)
		{
			if (runtime == null)
			{
				return null;
			}
			return CreateShapeFromQueueCells(runtime.CandidateQueue.GetSlot(slotIndex), projectLevelConfig, runtime.CandidateQueue.GetSlotColorVariant(slotIndex), visualRegistry);
		}

		public static bool ApplyQueueSlotToChessboard(MechanicBoardRuntime runtime, LevelConfig projectLevelConfig, Chessboard slotChessboard, int slotIndex, bool clearBeforeApply = true, MechanicVisualRegistry visualRegistry = null)
		{
			if (runtime == null || slotChessboard == null)
			{
				return false;
			}
			Shape shape = CreateShapeFromQueueSlot(runtime, projectLevelConfig, slotIndex, visualRegistry);
			if (clearBeforeApply)
			{
				slotChessboard.Clear();
			}
			if (shape == null)
			{
				return false;
			}
			Vector2Int position = CalculateCenteredPosition(slotChessboard, shape);
			if (!slotChessboard.CanPlaceShapeInternal(shape, position))
			{
				Debug.LogWarning($"[MechanicProjectAdapter] Queue slot {slotIndex} cannot be placed into candidate chessboard {slotChessboard.Config.Width}x{slotChessboard.Config.Height} at {position}.");
				return false;
			}
			slotChessboard.PlaceShapeBySystem(shape, position);
			return true;
		}

		public static Shape CreateShapeFromQueueCells(IReadOnlyList<MechanicQueueCell> queueCells, LevelConfig projectLevelConfig, int fallbackColorVariant = 1, MechanicVisualRegistry visualRegistry = null)
		{
			if (queueCells == null || queueCells.Count == 0)
			{
				return null;
			}
			Block[] blocks = new Block[queueCells.Count];
			Vector2Int[] offsets = new Vector2Int[queueCells.Count];
			for (int i = 0; i < queueCells.Count; i++)
			{
				MechanicQueueCell cell = queueCells[i];
				int variant = Mathf.Clamp(fallbackColorVariant, 1, 7);
				blocks[i] = MechanicProjectBlockMapper.CreateProjectBlock(projectLevelConfig, visualRegistry, 1, variant);
				offsets[i] = new Vector2Int(cell.x, cell.y);
			}
			return new Shape(blocks, offsets);
		}

		public static bool TryPlaceQueueSlot(MechanicBoardRuntime runtime, LevelConfig projectLevelConfig, GameSession session, Chessboard targetChessboard, int slotIndex, Vector2Int position, MechanicVisualRegistry visualRegistry = null)
		{
			if (runtime == null || session == null || targetChessboard == null)
			{
				return false;
			}
			Shape shape = CreateShapeFromQueueSlot(runtime, projectLevelConfig, slotIndex, visualRegistry);
			if (shape == null)
			{
				return false;
			}
			bool placed = session.TryPlaceShape(shape, targetChessboard, position);
			if (placed)
			{
				runtime.CandidateQueue.RefillSlot(slotIndex);
			}
			return placed;
		}

		public static int DecodeQueueColorVariant(int encodedValue, int fallbackColorVariant = 1)
		{
			if (encodedValue == 8)
			{
				return 1;
			}
			if (encodedValue > 1)
			{
				return Mathf.Clamp(encodedValue, 2, 7);
			}
			return Mathf.Clamp(fallbackColorVariant, 1, 7);
		}

		private static int ApplyRuntimeBaseBlocks(MechanicBoardRuntime runtime, LevelConfig projectLevelConfig, Chessboard chessboard, MechanicVisualRegistry visualRegistry)
		{
			int placedCount = 0;
			if (runtime?.cells == null)
			{
				Debug.LogWarning("[MechanicProjectAdapter] Mechanic runtime board is null.");
				return placedCount;
			}
			int width = Mathf.Min(8, chessboard.Config.Width);
			int height = Mathf.Min(8, chessboard.Config.Height);
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					MechanicBlock mechanicBlock = runtime.GetBaseBlockForBoardPosition(x, y);
					MechanicMultiCellEntity multiCellEntity = runtime.GetMultiCellOwnerAt(x, y);
					Block block = (((multiCellEntity != null && !multiCellEntity.isOverlay) || (runtime.cells[x, y] != null && runtime.cells[x, y].HasCrystalPath && mechanicBlock != null && MechanicBlockTypes.IsCrystal(mechanicBlock.type)) || MechanicVisualResolver.HasBoardSpineVisual(visualRegistry, mechanicBlock)) ? MechanicProjectBlockMapper.CreateInvisibleOccupancyBlock() : MechanicProjectBlockMapper.CreateProjectBoardBlock(projectLevelConfig, visualRegistry, mechanicBlock));
					if (block.IsValid && chessboard.PlaceSingleBlockBySystem(new Vector2Int(x, y), block))
					{
						placedCount++;
					}
				}
			}
			return placedCount;
		}

		private static Vector2Int CalculateCenteredPosition(Chessboard chessboard, Shape shape)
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
			int x = (chessboard.Config.Width - shapeWidth) / 2 - minX;
			int y = -minY;
			return new Vector2Int(x, y);
		}
	}
}
