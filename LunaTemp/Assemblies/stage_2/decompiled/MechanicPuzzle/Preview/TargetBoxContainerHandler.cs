using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public static class TargetBoxContainerHandler
	{
		public static bool TryConsumeClear(MechanicBoardRuntime board, MechanicMultiCellEntity entity, Vector2Int triggerPosition, out MechanicMultiCellClearResult result)
		{
			result = new MechanicMultiCellClearResult
			{
				consumed = true,
				collectionPosition = triggerPosition
			};
			if (entity.block.hp > 1)
			{
				int fromHp = entity.block.hp;
				int fromVariant = ((entity.block.visualVariant > 0) ? entity.block.visualVariant : entity.block.variant);
				entity.block.hp = 1;
				entity.block.state = 1;
				entity.block.variant = 1;
				entity.block.visualVariant = 1;
				board.EnqueueAnimation(entity.block, entity.anchorX, entity.anchorY, MechanicAnimationAction.StateChanged, fromVariant, 1, false, fromHp, 1, fromHp, 1, entity.width, entity.height);
				result.suppressRemainingEntityCells = true;
				return true;
			}
			int localX = triggerPosition.x - entity.anchorX;
			int localY = triggerPosition.y - entity.anchorY;
			if (entity.targetBoxItems != null && localX >= 0 && localX < entity.width && localY >= 0 && localY < entity.height && entity.targetBoxItems[localX, localY])
			{
				entity.targetBoxItems[localX, localY] = false;
				MechanicBlock collected = MechanicBlockDefs.CreateRuntimeBlock(6, 1);
				collected.hp = 1;
				collected.state = 1;
				collected.variant = 1;
				collected.visualVariant = 1;
				result.collectedBlock = collected;
				board.Targets.Collect(collected.type, collected.variant);
			}
			if (!HasAnyTargetItems(entity))
			{
				board.EnqueueAnimation(entity.block, entity.anchorX, entity.anchorY, MechanicAnimationAction.Die, (entity.block.visualVariant > 0) ? entity.block.visualVariant : entity.block.variant, (entity.block.visualVariant > 0) ? entity.block.visualVariant : entity.block.variant, true, entity.block.hp, 0, entity.block.state, 0, entity.width, entity.height);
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
