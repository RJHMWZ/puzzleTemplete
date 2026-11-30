using UnityEngine;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 特定屏幕方向下的布局数据
    /// </summary>
    [System.Serializable]
    public class OrientationLayoutData
    {
        /// <summary>
        /// 屏幕方向
        /// </summary>
        [Tooltip("布局适用的屏幕方向")]
        public ScreenOrientationType Orientation;

        /// <summary>
        /// 棋盘在该布局下的屏幕位置
        /// </summary>
        [Tooltip("棋盘在该布局下的屏幕位置")]
        public Vector2 ScreenPosition;

        /// <summary>
        /// 棋盘在该布局下的自适应区域
        /// </summary>
        [Tooltip("棋盘在该布局下的自适应区域")]
        public Vector2 FitToArea = new Vector2(400, 400);

        /// <summary>
        /// 全局缩放因子（可选，默认1.0）
        /// </summary>
        [Tooltip("全局缩放因子")]
        public float ScaleFactor = 1.0f;
    }
}
