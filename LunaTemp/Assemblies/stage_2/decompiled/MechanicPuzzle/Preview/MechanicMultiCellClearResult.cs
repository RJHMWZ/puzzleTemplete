using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public struct MechanicMultiCellClearResult
	{
		public bool consumed;

		public bool removed;

		public bool suppressRemainingEntityCells;

		public MechanicBlock collectedBlock;

		public Vector2Int collectionPosition;
	}
}
