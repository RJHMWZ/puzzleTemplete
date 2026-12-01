using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class CellStateData
	{
		public Vector2Int Position;

		public CellStateType State;
	}
}
