using UnityEngine;
using System.Collections.Generic;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 响应式布局控制器
    /// 统一管理所有需要响应屏幕方向变化的 UI 元素
    /// 直接在 Inspector 中拖入组件并设置位置即可
    /// </summary>
    public class ResponsiveLayoutController : MonoBehaviour
    {
        [Header("UI 元素布局配置")]
        [Tooltip("所有需要响应式布局的 UI 元素")]
        [SerializeField] private List<UIElementLayout> elements = new List<UIElementLayout>();

        [Header("设置")]
        [SerializeField] private bool autoFindEventBus = true;

        private IEventBus eventBus;
        private ScreenOrientationType currentOrientation;

        /// <summary>
        /// 当前布局元素列表（只读）
        /// </summary>
        public IReadOnlyList<UIElementLayout> Elements => elements;

        private void Start()
        {
            if (autoFindEventBus)
            {
                var sceneInit = FindObjectOfType<SceneInitializer>();
                if (sceneInit != null)
                {
                    eventBus = sceneInit.EventBus;
                }
            }

            if (eventBus != null)
            {
                eventBus.Subscribe<LayoutOrientationChangedEvent>(OnOrientationChanged);
            }

            // 应用初始布局
            var detector = FindObjectOfType<OrientationDetector>();
            if (detector != null)
            {
                ApplyLayout(detector.CurrentOrientation);
            }
            else
            {
                ApplyLayout(Screen.width > Screen.height
                    ? ScreenOrientationType.Landscape
                    : ScreenOrientationType.Portrait);
            }
        }

        /// <summary>
        /// 手动初始化
        /// </summary>
        public void Initialize(IEventBus bus, ScreenOrientationType orientation)
        {
            eventBus = bus;
            autoFindEventBus = false;

            if (eventBus != null)
            {
                eventBus.Subscribe<LayoutOrientationChangedEvent>(OnOrientationChanged);
            }

            ApplyLayout(orientation);
        }

        private void OnOrientationChanged(LayoutOrientationChangedEvent evt)
        {
            if (evt != null)
            {
                ApplyLayout(evt.NewOrientation);
            }
        }

        /// <summary>
        /// 应用指定方向的布局
        /// </summary>
        public void ApplyLayout(ScreenOrientationType orientation)
        {
            currentOrientation = orientation;
            bool isLandscape = orientation == ScreenOrientationType.Landscape;

            foreach (var element in elements)
            {
                if (element == null || element.Target == null) continue;

                var data = isLandscape ? element.Landscape : element.Portrait;
                ApplyLayoutData(element.Target, data);
            }

            Debug.Log($"[ResponsiveLayoutController] 应用 {orientation} 布局，更新了 {elements.Count} 个元素");
        }

        private void ApplyLayoutData(Transform target, LayoutData data)
        {
            // 激活状态
            target.gameObject.SetActive(data.IsActive);
            if (!data.IsActive) return;

            // 位置
            RectTransform rectTransform = target as RectTransform;
            if (rectTransform != null && data.UseAnchoredPosition)
            {
                rectTransform.anchoredPosition = data.AnchoredPosition;
                if (data.SizeDelta != Vector2.zero)
                {
                    rectTransform.sizeDelta = data.SizeDelta;
                }
            }
            else
            {
                target.localPosition = new Vector3(data.Position.x, data.Position.y, target.localPosition.z);
            }

            // 缩放
            target.localScale = data.Scale;

            // 旋转
            if (data.Rotation != 0)
            {
                target.localRotation = Quaternion.Euler(0, 0, data.Rotation);
            }
        }

        /// <summary>
        /// 添加元素
        /// </summary>
        public void AddElement(Transform target, string name = "")
        {
            if (target == null) return;

            var element = new UIElementLayout
            {
                Name = string.IsNullOrEmpty(name) ? target.name : name,
                Target = target
            };

            // 用当前位置初始化两个布局
            Vector2 pos = new Vector2(target.localPosition.x, target.localPosition.y);
            element.Landscape.Position = pos;
            element.Portrait.Position = pos;
            element.Landscape.Scale = target.localScale;
            element.Portrait.Scale = target.localScale;

            elements.Add(element);
        }

        /// <summary>
        /// 移除元素
        /// </summary>
        public void RemoveElement(Transform target)
        {
            elements.RemoveAll(e => e.Target == target);
        }

        private void OnDestroy()
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<LayoutOrientationChangedEvent>(OnOrientationChanged);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// 捕获所有元素当前位置为横屏布局
        /// </summary>
        [ContextMenu("捕获所有为横屏布局")]
        public void CaptureAllAsLandscape()
        {
            foreach (var element in elements)
            {
                if (element?.Target == null) continue;
                CaptureTransform(element.Target, element.Landscape);
            }
            Debug.Log($"[ResponsiveLayoutController] 已捕获 {elements.Count} 个元素的横屏布局");
        }

        /// <summary>
        /// 捕获所有元素当前位置为竖屏布局
        /// </summary>
        [ContextMenu("捕获所有为竖屏布局")]
        public void CaptureAllAsPortrait()
        {
            foreach (var element in elements)
            {
                if (element?.Target == null) continue;
                CaptureTransform(element.Target, element.Portrait);
            }
            Debug.Log($"[ResponsiveLayoutController] 已捕获 {elements.Count} 个元素的竖屏布局");
        }

        private void CaptureTransform(Transform target, LayoutData data)
        {
            data.Position = new Vector2(target.localPosition.x, target.localPosition.y);
            data.Scale = target.localScale;
            data.Rotation = target.localRotation.eulerAngles.z;
            data.IsActive = target.gameObject.activeSelf;

            RectTransform rect = target as RectTransform;
            if (rect != null)
            {
                data.AnchoredPosition = rect.anchoredPosition;
                data.SizeDelta = rect.sizeDelta;
            }
        }

        /// <summary>
        /// 预览横屏布局
        /// </summary>
        [ContextMenu("预览横屏")]
        public void PreviewLandscape()
        {
            ApplyLayout(ScreenOrientationType.Landscape);
        }

        /// <summary>
        /// 预览竖屏布局
        /// </summary>
        [ContextMenu("预览竖屏")]
        public void PreviewPortrait()
        {
            ApplyLayout(ScreenOrientationType.Portrait);
        }
#endif
    }

    /// <summary>
    /// UI 元素布局配置
    /// </summary>
    [System.Serializable]
    public class UIElementLayout
    {
        [Tooltip("元素名称（仅用于显示）")]
        public string Name;

        [Tooltip("目标 Transform")]
        public Transform Target;

        [Tooltip("横屏布局")]
        public LayoutData Landscape = new LayoutData();

        [Tooltip("竖屏布局")]
        public LayoutData Portrait = new LayoutData();
    }

    /// <summary>
    /// 布局数据
    /// </summary>
    [System.Serializable]
    public class LayoutData
    {
        [Tooltip("位置")]
        public Vector2 Position;

        [Tooltip("缩放")]
        public Vector3 Scale = Vector3.one;

        [Tooltip("旋转角度 (Z轴)")]
        public float Rotation = 0f;

        [Tooltip("是否激活")]
        public bool IsActive = true;

        [Header("RectTransform 专用")]
        [Tooltip("使用锚点位置")]
        public bool UseAnchoredPosition = false;

        [Tooltip("锚点位置")]
        public Vector2 AnchoredPosition;

        [Tooltip("尺寸增量")]
        public Vector2 SizeDelta;
    }
}
