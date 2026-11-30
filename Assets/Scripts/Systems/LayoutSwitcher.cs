using UnityEngine;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 布局切换器
    /// 负责响应屏幕方向变化并触发布局切换
    /// </summary>
    public class LayoutSwitcher : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("防抖时间（秒），避免频繁切换")]
        private float debounceTime = 0.02f;

        private OrientationDetector orientationDetector;
        private IEventBus eventBus;
        private LevelConfig levelConfig;

        private float lastSwitchTime;
        private ScreenOrientationType pendingOrientation;
        private bool hasPendingSwitch;

        /// <summary>
        /// 当前布局方向
        /// </summary>
        public ScreenOrientationType CurrentLayoutOrientation { get; private set; }

        /// <summary>
        /// 防抖时间（秒）
        /// </summary>
        public float DebounceTime
        {
            get => debounceTime;
            set => debounceTime = value;
        }

        /// <summary>
        /// 初始化布局切换器
        /// </summary>
        /// <param name="detector">屏幕方向检测器</param>
        /// <param name="bus">事件总线</param>
        /// <param name="config">关卡配置</param>
        public void Initialize(OrientationDetector detector, IEventBus bus, LevelConfig config)
        {
            orientationDetector = detector;
            eventBus = bus;
            levelConfig = config;

            if (detector != null)
            {
                CurrentLayoutOrientation = detector.CurrentOrientation;
                detector.OnOrientationChanged += OnOrientationChanged;
            }

            hasPendingSwitch = false;
        }

        /// <summary>
        /// 处理方向变化（带防抖）
        /// </summary>
        /// <param name="newOrientation">新的屏幕方向</param>
        private void OnOrientationChanged(ScreenOrientationType newOrientation)
        {
            // 如果方向相同，忽略
            if (newOrientation == CurrentLayoutOrientation) return;
            
            pendingOrientation = newOrientation;
            hasPendingSwitch = true;
            lastSwitchTime = Time.time;
            
            // 如果防抖时间很短，立即执行
            if (debounceTime <= 0.01f)
            {
                hasPendingSwitch = false;
                ExecuteLayoutSwitch(newOrientation);
            }
        }

        /// <summary>
        /// 执行布局切换
        /// </summary>
        /// <param name="targetOrientation">目标屏幕方向</param>
        public void ExecuteLayoutSwitch(ScreenOrientationType targetOrientation)
        {
            if (targetOrientation == CurrentLayoutOrientation) return;

            var oldOrientation = CurrentLayoutOrientation;
            CurrentLayoutOrientation = targetOrientation;

            // 发布布局切换事件
            eventBus?.Publish(new LayoutOrientationChangedEvent(
                targetOrientation,
                oldOrientation,
                levelConfig
            ));
        }

        private void Update()
        {
            // 防抖处理
            if (hasPendingSwitch && Time.time - lastSwitchTime >= debounceTime)
            {
                hasPendingSwitch = false;
                ExecuteLayoutSwitch(pendingOrientation);
            }
        }

        private void OnDestroy()
        {
            // 取消订阅事件
            if (orientationDetector != null)
            {
                orientationDetector.OnOrientationChanged -= OnOrientationChanged;
            }
        }
    }
}
