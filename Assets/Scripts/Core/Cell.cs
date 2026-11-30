using UnityEngine;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// Cell - 棋盘中的位置容器
    /// 位置由 Chessboard 的数组索引确定，不再冗余存储
    /// </summary>
    public class Cell
    {
        public CellState State { get; set; }
        public Block? CurrentBlock { get; set; }
        
        /// <summary>
        /// 该方块所属的形状 ID（用于整体取出）
        /// 0 或负数表示不属于任何形状（单独放置的方块）
        /// 正数表示属于某个形状
        /// </summary>
        public int ShapeId { get; set; }

        public bool IsEmpty => (!CurrentBlock.HasValue || !CurrentBlock.Value.IsValid) && State == CellState.Available;
        public bool CanPlaceBlock => State == CellState.Available && (!CurrentBlock.HasValue || !CurrentBlock.Value.IsValid);

        public Cell()
        {
            State = CellState.Available;
            CurrentBlock = null;
            ShapeId = 0;
        }
        
        /// <summary>
        /// 清空格子
        /// </summary>
        public void Clear()
        {
            CurrentBlock = null;
            ShapeId = 0;
        }
    }
}
