using System.Collections.Generic;

namespace ChristmasBlockBlast
{
	public sealed class LineClearResult
	{
		public readonly List<int> Rows = new List<int>();

		public readonly List<int> Columns = new List<int>();

		public readonly HashSet<CellPosition> Cells = new HashSet<CellPosition>();

		public readonly List<int> CollectedItems = new List<int>();

		public readonly Dictionary<CellPosition, int> CellItems = new Dictionary<CellPosition, int>();

		public int LineCount => Rows.Count + Columns.Count;

		public int Score => LineCount * 100 * ((LineCount <= 1) ? 1 : 2);
	}
}
