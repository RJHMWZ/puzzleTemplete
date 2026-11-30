using UnityEngine;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 屏幕方向检测器
    /// 负责检测屏幕尺寸变化并判断屏幕方向
    /// </summary>
    public class OrientationDetector : MonoBehaviour
    {
        /// <summary>
        /// 屏幕方向变化事件
        /// </summary>
        public event System.Action<ScreenOrientationType> OnOrientationChanged;

        /// <summary>
        /// 当前屏幕方向
        /// </summary>
        public ScreenOrientationType CurrentOrientation { get; private set; }

        private int lastScreenWidth;
        private int lastScreenHeight;
        private bool isInitialized;

        /// <summary>
        /// 根据屏幕尺寸判断方向
        /// </summary>
        /// <param name="width">屏幕宽度</param>
        /// <param name="height">屏幕高度</param>
        /// <returns>屏幕方向类型</returns>
        public static ScreenOrientationType DetectOrientation(int width, int height)
        {
            return width > height
                ? ScreenOrientationType.Landscape
                : ScreenOrientationType.Portrait;
        }

        /// <summary>
        /// 初始化并检测当前方向
        /// </summary>
        public void Initialize()
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            CurrentOrientation = DetectOrientation(lastScreenWidth, lastScreenHeight);
            isInitialized = true;
        }

        /// <summary>
        /// 检查屏幕尺寸是否变化，如果方向改变则触发事件
        /// </summary>
        public void CheckForOrientationChange()
        {
            if (!isInitialized) return;
            
            int currentWidth = Screen.width;
            int currentHeight = Screen.height;

            if (currentWidth != lastScreenWidth || currentHeight != lastScreenHeight)
            {
                lastScreenWidth = currentWidth;
                lastScreenHeight = currentHeight;

                var newOrientation = DetectOrientation(currentWidth, currentHeight);
                if (newOrientation != CurrentOrientation)
                {
                    CurrentOrientation = newOrientation;
                    OnOrientationChanged?.Invoke(newOrientation);
                }
            }
        }
    }
}
