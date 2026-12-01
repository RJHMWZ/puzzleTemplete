using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Core
{
	public class DirtyTracker
	{
		private readonly Dictionary<Vector2Int, DirtyFlag> dirtyCells = new Dictionary<Vector2Int, DirtyFlag>();

		private readonly Func<Vector2Int, bool> isValidPosition;

		public bool HasDirty => dirtyCells.Count > 0;

		public DirtyTracker(Func<Vector2Int, bool> positionValidator)
		{
			isValidPosition = positionValidator;
		}

		public void Mark(Vector2Int position, DirtyFlag flag = DirtyFlag.BlockChanged)
		{
			if (isValidPosition != null && isValidPosition(position))
			{
				if (dirtyCells.TryGetValue(position, out var existing))
				{
					dirtyCells[position] = existing | flag;
				}
				else
				{
					dirtyCells[position] = flag;
				}
			}
		}

		public IEnumerable<Vector2Int> GetDirtyCells()
		{
			return dirtyCells.Keys;
		}

		public IEnumerable<KeyValuePair<Vector2Int, DirtyFlag>> GetDirtyCellsWithFlags()
		{
			return dirtyCells;
		}

		public DirtyFlag GetFlag(Vector2Int position)
		{
			DirtyFlag flag;
			return dirtyCells.TryGetValue(position, out flag) ? flag : DirtyFlag.None;
		}

		public void Clear()
		{
			dirtyCells.Clear();
		}
	}
}
