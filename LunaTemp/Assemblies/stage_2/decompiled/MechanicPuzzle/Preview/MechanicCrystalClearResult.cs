using System.Collections.Generic;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public struct MechanicCrystalClearResult
	{
		public bool consumed;

		public MechanicBlock collectedBlock;

		public Vector2Int collectionPosition;

		public List<int> blockedColumns;
	}
}
