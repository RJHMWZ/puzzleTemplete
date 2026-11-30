namespace BlockPuzzle.Core
{
    /// <summary>
    /// CellState - 格子状态枚举
    /// </summary>
    public enum CellState
    {
        Available,      // 可用
        Unavailable,    // 不可用（空洞）
        Locked          // 锁定
    }
}
