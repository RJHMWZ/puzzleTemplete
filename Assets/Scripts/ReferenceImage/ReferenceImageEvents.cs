using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.ReferenceImage
{
    /// <summary>
    /// 参考图已加载事件。通知视图刷新棋盘方块的贴图覆盖。
    /// </summary>
    public class ReferenceImageLoadedEvent : IEvent
    {
        public int GridWidth { get; set; }
        public int GridHeight { get; set; }

        public ReferenceImageLoadedEvent(int gridWidth, int gridHeight)
        {
            GridWidth = gridWidth;
            GridHeight = gridHeight;
        }
    }

    /// <summary>
    /// 参考图已清除事件。通知视图恢复所有方块为原始贴图。
    /// </summary>
    public class ReferenceImageClearedEvent : IEvent
    {
    }
}
