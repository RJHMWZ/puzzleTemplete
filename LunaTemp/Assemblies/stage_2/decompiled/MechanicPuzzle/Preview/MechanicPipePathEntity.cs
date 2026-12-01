using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public class MechanicPipePathEntity
	{
		public int id;

		public int startDirection;

		public readonly List<Vector2Int> cells = new List<Vector2Int>();

		public int Length => cells.Count;
	}
}
