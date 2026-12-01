using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public struct MechanicPipeClearResult
	{
		public bool consumed;

		public MechanicBlock collectedBlock;

		public Vector2Int collectionPosition;
	}
}
