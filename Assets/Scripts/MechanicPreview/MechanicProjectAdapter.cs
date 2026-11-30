using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using MechanicPuzzle.Shared;
using Unity.VisualScripting;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public static class MechanicProjectAdapter
    {
        // 1 is reserved by the original client as the random-color occupancy
        // marker. 8 is the backwards-compatible editor encoding for explicitly
        // requesting Normal variant 1 (yellow).
        public const int ExplicitFirstNormalColorQueueValue = MechanicBlockDefs.ExplicitFirstNormalColorQueueValue;

        public static MechanicBoardRuntime ApplyLevelToExistingChessboard(
            MechanicLevelConfig mechanicConfig,
            LevelConfig projectLevelConfig,
            Chessboard chessboard,
            MechanicVisualRegistry visualRegistry = null,
            bool clearBeforeApply = true)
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
#if UNITY_EDITOR
            Debug.Log($"[MechanicProjectAdapter] Applied board to chessboard {chessboard.Config.Width}x{chessboard.Config.Height}. clearBeforeApply={clearBeforeApply}, placedBaseBlocks={placedCount}, filledCells={chessboard.GetFilledCellCount()}");
#endif
            return runtime;
        }

        public static Shape CreateShapeFromQueueSlot(
            MechanicBoardRuntime runtime,
            LevelConfig projectLevelConfig,
            int slotIndex,
            MechanicVisualRegistry visualRegistry = null)
        {
            if (runtime == null)
            {
                return null;
            }

            return CreateShapeFromQueueCells(
                runtime.CandidateQueue.GetSlot(slotIndex),
                projectLevelConfig,
                runtime.CandidateQueue.GetSlotColorVariant(slotIndex),
                visualRegistry);
        }

        public static bool ApplyQueueSlotToChessboard(
            MechanicBoardRuntime runtime,
            LevelConfig projectLevelConfig,
            Chessboard slotChessboard,
            int slotIndex,
            bool clearBeforeApply = true,
            MechanicVisualRegistry visualRegistry = null)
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
#if UNITY_EDITOR
                Debug.Log($"[MechanicProjectAdapter] Queue slot {slotIndex} has no shape.");
#endif
                return false;
            }

            Vector2Int position = CalculateCenteredPosition(slotChessboard, shape);
            if (!slotChessboard.CanPlaceShapeInternal(shape, position))
            {
                Debug.LogWarning($"[MechanicProjectAdapter] Queue slot {slotIndex} cannot be placed into candidate chessboard {slotChessboard.Config.Width}x{slotChessboard.Config.Height} at {position}.");
                return false;
            }

            slotChessboard.PlaceShapeBySystem(shape, position);
#if UNITY_EDITOR
            Debug.Log($"[MechanicProjectAdapter] Applied queue slot {slotIndex} to candidate chessboard {slotChessboard.Config.Width}x{slotChessboard.Config.Height} at {position}, blocks={shape.Blocks.Length}.");
#endif
            return true;
        }

        public static Shape CreateShapeFromQueueCells(
            IReadOnlyList<MechanicQueueCell> queueCells,
            LevelConfig projectLevelConfig,
            int fallbackColorVariant = 1,
            MechanicVisualRegistry visualRegistry = null)
        {
            if (queueCells == null || queueCells.Count == 0)
            {
                return null;
            }

            var blocks = new Block[queueCells.Count];
            var offsets = new Vector2Int[queueCells.Count];
            for (int i = 0; i < queueCells.Count; i++)
            {
                MechanicQueueCell cell = queueCells[i];
                // The legacy client treats blockQueue values as occupancy/shape
                // data and chooses one Normal colour for the whole candidate.
                // Keep the same colour for every cell, even when an editor JSON
                // carries historical per-cell values (2-7 or 8). The special
                // queue is intentionally restricted to the slot-level green /
                // orange choice stored by MechanicCandidateQueue.
                int variant = Mathf.Clamp(fallbackColorVariant, 1, 7);
                blocks[i] = MechanicProjectBlockMapper.CreateProjectBlock(
                    projectLevelConfig,
                    visualRegistry,
                    MechanicBlockTypes.Normal,
                    variant);
                offsets[i] = new Vector2Int(cell.x, cell.y);
            }

            return new Shape(blocks, offsets);
        }

        public static bool TryPlaceQueueSlot(
            MechanicBoardRuntime runtime,
            LevelConfig projectLevelConfig,
            GameSession session,
            Chessboard targetChessboard,
            int slotIndex,
            Vector2Int position,
            MechanicVisualRegistry visualRegistry = null)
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
            if (encodedValue == ExplicitFirstNormalColorQueueValue)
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

            int width = Mathf.Min(MechanicBoardFactory.BoardWidth, chessboard.Config.Width);
            int height = Mathf.Min(MechanicBoardFactory.BoardHeight, chessboard.Config.Height);
            // Keep this path quiet on WebGL.  A full 8x8 board used to emit a
            // log for every cell during the first frame, which made the
            // browser console and the render loop noticeably stutter.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    MechanicBlock mechanicBlock = runtime.GetBaseBlockForBoardPosition(x, y);
                    var multiCellEntity = runtime.GetMultiCellOwnerAt(x, y);
                    bool useInvisibleOccupancy = multiCellEntity != null && !multiCellEntity.isOverlay
                        || (runtime.cells[x, y] != null && runtime.cells[x, y].HasCrystalPath && mechanicBlock != null && MechanicBlockTypes.IsCrystal(mechanicBlock.type))
                        || MechanicVisualResolver.HasBoardSpineVisual(visualRegistry, mechanicBlock);
                    Block block = useInvisibleOccupancy
                        ? MechanicProjectBlockMapper.CreateInvisibleOccupancyBlock()
                        : MechanicProjectBlockMapper.CreateProjectBoardBlock(projectLevelConfig, visualRegistry, mechanicBlock);
                    if (block.IsValid)
                    {
                        bool placed = chessboard.PlaceSingleBlockBySystem(new Vector2Int(x, y), block);
                        if (placed)
                        {
                            placedCount++;
                        }
                    }
                }
            }

            return placedCount;
        }

        private static Vector2Int CalculateCenteredPosition(Chessboard chessboard, Shape shape)
        {
            var offsets = shape.GetRotatedOffsets();
            if (offsets == null || offsets.Length == 0)
            {
                return Vector2Int.zero;
            }

            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            foreach (var offset in offsets)
            {
                minX = Mathf.Min(minX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxX = Mathf.Max(maxX, offset.x);
            }

            int shapeWidth = maxX - minX + 1;
            int x = (chessboard.Config.Width - shapeWidth) / 2 - minX;
            // Candidate boards are source slots, not a free-form preview
            // canvas.  Match GameSession/LayoutProgressionManager and the
            // original client: centre horizontally, then anchor the shape at
            // the bottom row.  Vertical centring here made legacy
            // ChallengeLevel slots disagree with the native/modern queue.
            int y = -minY;
            return new Vector2Int(x, y);
        }
    }
}
