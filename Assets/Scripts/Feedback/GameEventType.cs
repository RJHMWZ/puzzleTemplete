namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 游戏事件类型枚举 - 用于配置 FeedbackPlayer 的触发事件
    /// </summary>
    public enum GameEventType
    {
        None = 0,
        ShapePlaced,        // 形状放置到棋盘
        BlockDestroyed,     // 方块被销毁
        LinesCleared,       // 行列消除
        LineClearPreview,   // 行列消除预览（拖动时检测到可消除）
        ShapeDragPreview,   // 形状拖动预览（实时位置和有效性）
        ShapeDropCancelled, // 形状放置取消
        Combo,              // 连击
        GridCleared,        // 棋盘清空
        GameOver,           // 游戏失败
        GameWin,            // 游戏胜利
        ShapeSlotRefilled,  // 形状槽填充
        GridInitialized,    // 棋盘初始化完成
        ShapePickedUp,      // 形状被选择拖动
        CollectionBlockDestroyed,  // 收集目标方块被消除
        MatchCleared        // 通用消除完成（任何规则触发消除）
    }
}
