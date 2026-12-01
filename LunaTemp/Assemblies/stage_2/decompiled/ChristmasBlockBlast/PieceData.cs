using System;
using System.Collections.Generic;
using System.Linq;

namespace ChristmasBlockBlast
{
	public sealed class PieceData
	{
		public readonly CellPosition[] Cells;

		public readonly int Width;

		public readonly int Height;

		public int Skin;

		public readonly int[] Items;

		public string Fingerprint => string.Join(";", from c in Cells
			orderby c.X, c.Y
			select c.X + "," + c.Y);

		public PieceData(IEnumerable<CellPosition> cells, int skin)
		{
			CellPosition[] source = cells.ToArray();
			if (source.Length == 0)
			{
				throw new ArgumentException("Empty piece");
			}
			int x = source.Min((CellPosition c) => c.X);
			int y = source.Min((CellPosition c) => c.Y);
			Cells = source.Select((CellPosition c) => new CellPosition(c.X - x, c.Y - y)).ToArray();
			if (Cells.Distinct().Count() != Cells.Length)
			{
				throw new ArgumentException("Duplicate piece coordinates");
			}
			Width = Cells.Max((CellPosition c) => c.X) + 1;
			Height = Cells.Max((CellPosition c) => c.Y) + 1;
			Skin = skin;
			Items = Enumerable.Repeat(-1, Cells.Length).ToArray();
		}
	}
}
