using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public static class MechanicMultiCellHandlers
	{
		public static bool TryConsumeClear(MechanicBoardRuntime board, MechanicMultiCellEntity entity, Vector2Int triggerPosition, int damage, out MechanicMultiCellClearResult result)
		{
			result = default(MechanicMultiCellClearResult);
			if (board == null || entity?.block == null)
			{
				return false;
			}
			switch (entity.block.type)
			{
			case 5:
				return MultiCellWholeHandler.TryConsumeClear(board, entity, triggerPosition, damage, out result);
			case 9:
				return BirdNestSplitHandler.TryConsumeClear(board, entity, triggerPosition, out result);
			case 8:
				result = new MechanicMultiCellClearResult
				{
					consumed = true
				};
				return true;
			case 6:
				return TargetBoxContainerHandler.TryConsumeClear(board, entity, triggerPosition, out result);
			default:
				return false;
			}
		}
	}
}
