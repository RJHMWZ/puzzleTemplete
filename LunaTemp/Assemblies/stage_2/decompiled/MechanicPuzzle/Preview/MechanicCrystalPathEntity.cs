using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public class MechanicCrystalPathEntity
	{
		public int id;

		public int direction;

		public readonly List<Vector2Int> cells = new List<Vector2Int>();

		public int Length => cells.Count;
	}
}
