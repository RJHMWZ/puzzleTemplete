using System.Collections.Generic;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ResponsiveLayoutController : MonoBehaviour
	{
		[Header("UI 元素布局配置")]
		[Tooltip("所有需要响应式布局的 UI 元素")]
		[SerializeField]
		private List<UIElementLayout> elements = new List<UIElementLayout>();

		[Header("设置")]
		[SerializeField]
		private bool autoFindEventBus = true;

		private IEventBus eventBus;

		private ScreenOrientationType currentOrientation;

		public IReadOnlyList<UIElementLayout> Elements => elements;

		private void Start()
		{
			if (autoFindEventBus)
			{
				SceneInitializer sceneInit = Object.FindObjectOfType<SceneInitializer>();
				if (sceneInit != null)
				{
					eventBus = sceneInit.EventBus;
				}
			}
			if (eventBus != null)
			{
				eventBus.Subscribe<LayoutOrientationChangedEvent>(OnOrientationChanged);
			}
			OrientationDetector detector = Object.FindObjectOfType<OrientationDetector>();
			if (detector != null)
			{
				ApplyLayout(detector.CurrentOrientation);
			}
			else
			{
				ApplyLayout((Screen.width <= Screen.height) ? ScreenOrientationType.Portrait : ScreenOrientationType.Landscape);
			}
		}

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

		public void ApplyLayout(ScreenOrientationType orientation)
		{
			currentOrientation = orientation;
			bool isLandscape = orientation == ScreenOrientationType.Landscape;
			foreach (UIElementLayout element in elements)
			{
				if (element != null && !(element.Target == null))
				{
					LayoutData data = (isLandscape ? element.Landscape : element.Portrait);
					ApplyLayoutData(element.Target, data);
				}
			}
			Debug.Log($"[ResponsiveLayoutController] 应用 {orientation} 布局，更新了 {elements.Count} 个元素");
		}

		private void ApplyLayoutData(Transform target, LayoutData data)
		{
			target.gameObject.SetActive(data.IsActive);
			if (!data.IsActive)
			{
				return;
			}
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
			target.localScale = data.Scale;
			if (data.Rotation != 0f)
			{
				target.localRotation = Quaternion.Euler(0f, 0f, data.Rotation);
			}
		}

		public void AddElement(Transform target, string name = "")
		{
			if (!(target == null))
			{
				UIElementLayout element = new UIElementLayout
				{
					Name = (string.IsNullOrEmpty(name) ? target.name : name),
					Target = target
				};
				Vector2 pos = new Vector2(target.localPosition.x, target.localPosition.y);
				element.Landscape.Position = pos;
				element.Portrait.Position = pos;
				element.Landscape.Scale = target.localScale;
				element.Portrait.Scale = target.localScale;
				elements.Add(element);
			}
		}

		public void RemoveElement(Transform target)
		{
			elements.RemoveAll((UIElementLayout e) => e.Target == target);
		}

		private void OnDestroy()
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<LayoutOrientationChangedEvent>(OnOrientationChanged);
			}
		}
	}
}
