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
            var board = new List<List<List<int>>>(BoardHeight);
            for (int y = 0; y < BoardHeight; y++)
            {
                var row = new List<List<int>>(BoardWidth);
                for (int x = 0; x < BoardWidth; x++)
                {
                    row.Add(new List<int>());
                }

                board.Add(row);
            }

            return board;
        }

        public static List<List<int>> CreateEmptyQueueMatrix()
        {
            var matrix = new List<List<int>>(QueueMatrixSize);
            for (int y = 0; y < QueueMatrixSize; y++)
            {
                var row = new List<int>(QueueMatrixSize);
                for (int x = 0; x < QueueMatrixSize; x++)
                {
                    row.Add(0);
                }

                matrix.Add(row);
            }

            return matrix;
        }
    }
}
