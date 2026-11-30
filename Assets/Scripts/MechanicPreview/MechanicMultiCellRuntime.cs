using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public class MechanicMultiCellEntity
    {
        public int id;
        public MechanicBlock block;
        public int anchorX;
        public int anchorY;
        public int width;
        public int height;
        public bool isOverlay;
        public bool[,] cupHolderCups;
        public bool[,] targetBoxItems;

        public int Type => block != null ? block.type : 0;
        public int Variant => block != null ? block.variant : 0;
    }

    public class MechanicCrystalPathEntity
    {
        public int id;
        public int direction;
        public readonly System.Collections.Generic.List<Vector2Int> cells = new System.Collections.Generic.List<Vector2Int>();

        public int Length => cells.Count;
    }

    public class MechanicPipePathEntity
    {
        public int id;
        public int startDirection;
        public readonly System.Collections.Generic.List<Vector2Int> cells = new System.Collections.Generic.List<Vector2Int>();

        public int Length => cells.Count;
    }

    public class MechanicCurtainRuntimeEntity
    {
        public int id;
        public int anchorX;
        public int anchorY;
        public int width;
        public int height;
        public int variant;
        public int color;
        public int remainingLayer;
        public bool isDying;
        public MechanicBlock block;
    }

    public struct MechanicMultiCellClearResult
    {
        public bool consumed;
        public bool removed;
        public bool suppressRemainingEntityCells;
        public MechanicBlock collectedBlock;
        public Vector2Int collectionPosition;
    }

    public struct MechanicCrystalClearResult
    {
        public bool consumed;
        public MechanicBlock collectedBlock;
        public Vector2Int collectionPosition;
        public System.Collections.Generic.List<int> blockedColumns;
    }

    public struct MechanicPipeClearResult
    {
        public bool consumed;
        public MechanicBlock collectedBlock;
        public Vector2Int collectionPosition;
    }

    public static class MechanicMultiCellHandlers
    {
        public static bool TryConsumeClear(
            MechanicBoardRuntime board,
            MechanicMultiCellEntity entity,
            Vector2Int triggerPosition,
            int damage,
            out MechanicMultiCellClearResult result)
        {
            result = default;
            if (board == null || entity?.block == null)
            {
                return false;
            }

            switch (entity.block.type)
            {
                case MechanicBlockTypes.GiftBox:
                    return MultiCellWholeHandler.TryConsumeClear(board, entity, triggerPosition, damage, out result);
                case MechanicBlockTypes.BirdNest:
                    return BirdNestSplitHandler.TryConsumeClear(board, entity, triggerPosition, out result);
                case MechanicBlockTypes.CupHolder:
                    result = new MechanicMultiCellClearResult { consumed = true };
                    return true;
                case MechanicBlockTypes.TargetBox:
                    return TargetBoxContainerHandler.TryConsumeClear(board, entity, triggerPosition, out result);
                default:
                    return false;
            }
        }
    }

    public static class MultiCellWholeHandler
    {
        public static bool TryConsumeClear(
            MechanicBoardRuntime board,
            MechanicMultiCellEntity entity,
            Vector2Int triggerPosition,
            int damage,
            out MechanicMultiCellClearResult result)
        {
            result = new MechanicMultiCellClearResult
            {
                consumed = true,
                suppressRemainingEntityCells = true,
                collectionPosition = new Vector2Int(entity.anchorX, entity.anchorY)
            };

            int fromHp = entity.block.hp;
            int fromVariant = entity.block.visualVariant > 0 ? entity.block.visualVariant : entity.block.variant;
            int resolvedDamage = MechanicResolver.ResolveGiftBoxDamage(fromHp, damage);
            int toHp = Mathf.Max(0, fromHp - resolvedDamage);

            if (toHp > 0)
            {
                entity.block.hp = toHp;
                entity.block.variant = toHp;
                entity.block.visualVariant = toHp;
                entity.block.state = toHp;
                board.EnqueueAnimation(
                    entity.block,
                    entity.anchorX,
                    entity.anchorY,
                    MechanicAnimationAction.StateChanged,
                    fromVariant,
                    toHp,
                    false,
                    fromHp,
                    toHp,
                    fromHp,
                    toHp,
                    entity.width,
                    entity.height);
                return true;
            }

            board.EnqueueAnimation(
                entity.block,
                entity.anchorX,
                entity.anchorY,
                MechanicAnimationAction.Die,
                fromVariant,
                fromVariant,
                true,
                fromHp,
                0,
                fromHp,
                0,
                entity.width,
                entity.height);

            result.removed = true;
            result.collectedBlock = entity.block.Clone();
            board.Targets.Collect(entity.block.type, 1);
            board.RemoveMultiCellEntity(entity.id);
            return true;
        }
    }

    public static class BirdNestSplitHandler
    {
        private const int ChildSpawnCount = 3;

        public static bool TryConsumeClear(
            MechanicBoardRuntime board,
            MechanicMultiCellEntity entity,
            Vector2Int triggerPosition,
            out MechanicMultiCellClearResult result)
        {
            result = new MechanicMultiCellClearResult
            {
                consumed = true,
                suppressRemainingEntityCells = true,
                collectionPosition = new Vector2Int(entity.anchorX, entity.anchorY)
            };

            int fromHp = Mathf.Max(1, entity.block.hp);
            int toHp = Mathf.Max(0, fromHp - 1);

            if (toHp > 0)
            {
                entity.block.hp = toHp;
                entity.block.variant = toHp;
                entity.block.visualVariant = toHp;
                entity.block.state = toHp;
                board.EnqueueAnimation(
                    entity.block,
                    entity.anchorX,
                    entity.anchorY,
                    MechanicAnimationAction.StateChanged,
                    fromHp,
                    toHp,
                    false,
                    fromHp,
                    toHp,
                    fromHp,
                    toHp,
                    entity.width,
                    entity.height);
                return true;
            }

            board.QueueBirdNestScatter(entity.anchorX, entity.anchorY, entity.width, entity.height, ChildSpawnCount);
            board.EnqueueAnimation(
                entity.block,
                entity.anchorX,
                entity.anchorY,
                MechanicAnimationAction.Die,
                fromHp,
                fromHp,
                true,
                fromHp,
                0,
                fromHp,
                0,
                entity.width,
                entity.height);
            result.removed = true;
            board.RemoveMultiCellEntity(entity.id);
            return true;
        }
    }
    public static class TargetBoxContainerHandler
    {
        public static bool TryConsumeClear(
            MechanicBoardRuntime board,
            MechanicMultiCellEntity entity,
            Vector2Int triggerPosition,
            out MechanicMultiCellClearResult result)
        {
            result = new MechanicMultiCellClearResult
            {
                consumed = true,
                collectionPosition = triggerPosition
            };

            if (entity.block.hp > 1)
            {
                int fromHp = entity.block.hp;
                int fromVariant = entity.block.visualVariant > 0 ? entity.block.visualVariant : entity.block.variant;
                entity.block.hp = 1;
                entity.block.state = 1;
                entity.block.variant = 1;
                entity.block.visualVariant = 1;
                board.EnqueueAnimation(
                    entity.block,
                    entity.anchorX,
                    entity.anchorY,
                    MechanicAnimationAction.StateChanged,
                    fromVariant,
                    1,
                    false,
                    fromHp,
                    1,
                    fromHp,
                    1,
                    entity.width,
                    entity.height);
                result.suppressRemainingEntityCells = true;
                return true;
            }

            int localX = triggerPosition.x - entity.anchorX;
            int localY = triggerPosition.y - entity.anchorY;
            if (entity.targetBoxItems != null
                && localX >= 0 && localX < entity.width
                && localY >= 0 && localY < entity.height
                && entity.targetBoxItems[localX, localY])
            {
                entity.targetBoxItems[localX, localY] = false;
                var collected = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.TargetBox, 1);
                collected.hp = 1;
                collected.state = 1;
                collected.variant = 1;
                collected.visualVariant = 1;
                result.collectedBlock = collected;
                board.Targets.Collect(collected.type, collected.variant);
                // Only the consumed item changes here. An extra Hit on the
                // entire open box falls back to stand1 and lifts its 2x2 body
                // above the surviving item visuals for the duration of that
                // action, making them appear to vanish after the clear.
            }

            if (!HasAnyTargetItems(entity))
            {
                board.EnqueueAnimation(
                    entity.block,
                    entity.anchorX,
                    entity.anchorY,
                    MechanicAnimationAction.Die,
                    entity.block.visualVariant > 0 ? entity.block.visualVariant : entity.block.variant,
                    entity.block.visualVariant > 0 ? entity.block.visualVariant : entity.block.variant,
                    true,
                    entity.block.hp,
                    0,
                    entity.block.state,
                    0,
                    entity.width,
                    entity.height);
                result.removed = true;
                board.RemoveMultiCellEntity(entity.id);
            }

            return true;
        }

        private static bool HasAnyTargetItems(MechanicMultiCellEntity entity)
        {
            if (entity?.targetBoxItems == null)
            {
                return false;
            }

            for (int y = 0; y < entity.height; y++)
            {
                for (int x = 0; x < entity.width; x++)
                {
                    if (entity.targetBoxItems[x, y])
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
