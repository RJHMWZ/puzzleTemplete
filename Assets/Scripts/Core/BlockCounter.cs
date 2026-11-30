using System;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// 方块计数器 - 追踪行列方块数量，支持 O(1) 消除检测
    /// </summary>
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

        /// <summary>
        /// 增加指定位置的计数
        /// </summary>
        public void Increment(int x, int y)
        {
            if (IsValid(x, y))
            {
                rowCounts[y]++;
                columnCounts[x]++;
            }
        }

        /// <summary>
        /// 减少指定位置的计数
        /// </summary>
        public void Decrement(int x, int y)
        {
            if (IsValid(x, y))
            {
                rowCounts[y]--;
                columnCounts[x]--;
            }
        }

        /// <summary>
        /// 检查行是否已满
        /// </summary>
        public bool IsRowFull(int y)
        {
            if (y < 0 || y >= height) return false;
            return rowCounts[y] == width;
        }

        /// <summary>
        /// 检查列是否已满
        /// </summary>
        public bool IsColumnFull(int x)
        {
            if (x < 0 || x >= width) return false;
            return columnCounts[x] == height;
        }

        /// <summary>
        /// 获取行方块数量
        /// </summary>
        public int GetRowCount(int y)
        {
            return (y >= 0 && y < height) ? rowCounts[y] : 0;
        }

        /// <summary>
        /// 获取列方块数量
        /// </summary>
        public int GetColumnCount(int x)
        {
            return (x >= 0 && x < width) ? columnCounts[x] : 0;
        }

        /// <summary>
        /// 获取总方块数量
        /// </summary>
        public int GetTotalCount()
        {
            int count = 0;
            foreach (var rowCount in rowCounts)
                count += rowCount;
            return count;
        }

        /// <summary>
        /// 清空计数器
        /// </summary>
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
