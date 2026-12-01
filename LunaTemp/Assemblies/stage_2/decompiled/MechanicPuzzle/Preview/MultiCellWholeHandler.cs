using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public static class MultiCellWholeHandler
	{
		public static bool TryConsumeClear(MechanicBoardRuntime board, MechanicMultiCellEntity entity, Vector2Int triggerPosition, int damage, out MechanicMultiCellClearResult result)
		{
			result = new MechanicMultiCellClearResult
			{
				consumed = true,
				suppressRemainingEntityCells = true,
				collectionPosition = new Vector2Int(entity.anchorX, entity.anchorY)
			};
			int fromHp = entity.block.hp;
			int fromVariant = ((entity.block.visualVariant > 0) ? entity.block.visualVariant : entity.block.variant);
			int resolvedDamage = MechanicResolver.ResolveGiftBoxDamage(fromHp, damage);
			int toHp = Mathf.Max(0, fromHp - resolvedDamage);
			if (toHp > 0)
			{
				entity.block.hp = toHp;
				entity.block.variant = toHp;
				entity.block.visualVariant = toHp;
				entity.block.state = toHp;
				board.EnqueueAnimation(entity.block, entity.anchorX, entity.anchorY, MechanicAnimationAction.StateChanged, fromVariant, toHp, false, fromHp, toHp, fromHp, toHp, entity.width, entity.height);
				return true;
			}
			board.EnqueueAnimation(entity.block, entity.anchorX, entity.anchorY, MechanicAnimationAction.Die, fromVariant, fromVariant, true, fromHp, 0, fromHp, 0, entity.width, entity.height);
			result.removed = true;
			result.collectedBlock = entity.block.Clone();
			board.Targets.Collect(entity.block.type, 1);
			board.RemoveMultiCellEntity(entity.id);
			return true;
		}
	}
}
