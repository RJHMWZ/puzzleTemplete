using System;

namespace BlockPuzzle.Core
{
	public class BlockCounter
	{
		private int[] rowCounts;

		private int[] columnCounts;

		private int width;

		private int height;

		public void Initialize(int width, int height)
		{
			this.width = width;
			this.height = height;
			rowCounts = new int[height];
			columnCounts = new int[width];
		}

		public void Increment(int x, int y)
		{
			if (IsValid(x, y))
			{
				rowCounts[y]++;
				columnCounts[x]++;
			}
		}

		public void Decrement(int x, int y)
		{
			if (IsValid(x, y))
			{
				rowCounts[y]--;
				columnCounts[x]--;
			}
		}

		public bool IsRowFull(int y)
		{
			if (y < 0 || y >= height)
			{
				return false;
			}
			return rowCounts[y] == width;
		}

		public bool IsColumnFull(int x)
		{
			if (x < 0 || x >= width)
			{
				return false;
			}
			return columnCounts[x] == height;
		}

		public int GetRowCount(int y)
		{
			return (y >= 0 && y < height) ? rowCounts[y] : 0;
		}

		public int GetColumnCount(int x)
		{
			return (x >= 0 && x < width) ? columnCounts[x] : 0;
		}

		public int GetTotalCount()
		{
			int count = 0;
			int[] array = rowCounts;
			foreach (int rowCount in array)
			{
				count += rowCount;
			}
			return count;
		}

		public void Clear()
		{
			Array.Clear(rowCounts, 0, rowCounts.Length);
			Array.Clear(columnCounts, 0, columnCounts.Length);
		}

		private bool IsValid(int x, int y)
		{
			return x >= 0 && x < width && y >= 0 && y < height;
		}
	}
}
