using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// 脏标记类型
    /// </summary>
    [Flags]
    public enum DirtyFlag
    {
        None = 0,
        BlockChanged = 1,    // 方块变化
        StateChanged = 2,    // 格子状态变化
        Highlight = 4        // 高亮变化
    }

    /// <summary>
    /// 脏标记追踪器 - 管理格子的脏标记状态
    /// </summary>
    public class DirtyTracker
    {
        private readonly Dictionary<Vector2Int, DirtyFlag> dirtyCells = new Dictionary<Vector2Int, DirtyFlag>();
        private readonly Func<Vector2Int, bool> isValidPosition;

        public DirtyTracker(Func<Vector2Int, bool> positionValidator)
        {
            this.isValidPosition = positionValidator;
        }

        /// <summary>
        /// 标记格子为脏
        /// </summary>
        public void Mark(Vector2Int position, DirtyFlag flag = DirtyFlag.BlockChanged)
        {
            if (isValidPosition == null || !isValidPosition(position)) return;

            if (dirtyCells.TryGetValue(position, out var existing))
            {
                dirtyCells[position] = existing | flag;
            }
            else
            {
                dirtyCells[position] = flag;
            }
        }

        /// <summary>
        /// 获取所有脏格子位置
        /// </summary>
        public IEnumerable<Vector2Int> GetDirtyCells() => dirtyCells.Keys;

        /// <summary>
        /// 获取所有脏格子及其标记
        /// </summary>
        public IEnumerable<KeyValuePair<Vector2Int, DirtyFlag>> GetDirtyCellsWithFlags() => dirtyCells;

        /// <summary>
        /// 获取指定位置的脏标记
        /// </summary>
        public DirtyFlag GetFlag(Vector2Int position)
        {
            return dirtyCells.TryGetValue(position, out var flag) ? flag : DirtyFlag.None;
        }

        /// <summary>
        /// 清除所有脏标记
        /// </summary>
        public void Clear() => dirtyCells.Clear();

        /// <summary>
        /// 是否有脏格子
        /// </summary>
        public bool HasDirty => dirtyCells.Count > 0;
    }
}
