using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
	public static class MechanicBoardFactory
	{
		public const int BoardWidth = 8;

		public const int BoardHeight = 8;

		public const int QueueMatrixSize = 5;

		public static List<List<List<int>>> CreateEmptyBoard()
		{
			List<List<List<int>>> board = new List<List<List<int>>>(8);
			for (int y = 0; y < 8; y++)
			{
				List<List<int>> row = new List<List<int>>(8);
				for (int x = 0; x < 8; x++)
				{
					row.Add(new List<int>());
				}
				board.Add(row);
			}
			return board;
		}

		public static List<List<int>> CreateEmptyQueueMatrix()
		{
			List<List<int>> matrix = new List<List<int>>(5);
			for (int y = 0; y < 5; y++)
			{
				List<int> row = new List<int>(5);
				for (int x = 0; x < 5; x++)
				{
					row.Add(0);
				}
				matrix.Add(row);
			}
			return matrix;
		}
	}
}
