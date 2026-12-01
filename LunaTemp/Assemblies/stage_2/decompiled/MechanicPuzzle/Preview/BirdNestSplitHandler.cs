using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public static class BirdNestSplitHandler
	{
		private const int ChildSpawnCount = 3;

		public static bool TryConsumeClear(MechanicBoardRuntime board, MechanicMultiCellEntity entity, Vector2Int triggerPosition, out MechanicMultiCellClearResult result)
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
				board.EnqueueAnimation(entity.block, entity.anchorX, entity.anchorY, MechanicAnimationAction.StateChanged, fromHp, toHp, false, fromHp, toHp, fromHp, toHp, entity.width, entity.height);
				return true;
			}
			board.QueueBirdNestScatter(entity.anchorX, entity.anchorY, entity.width, entity.height, 3);
			board.EnqueueAnimation(entity.block, entity.anchorX, entity.anchorY, MechanicAnimationAction.Die, fromHp, fromHp, true, fromHp, 0, fromHp, 0, entity.width, entity.height);
			result.removed = true;
			board.RemoveMultiCellEntity(entity.id);
			return true;
		}
	}
}
