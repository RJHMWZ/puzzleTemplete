using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class PlacementCountTrigger : MonoBehaviour
	{
		[Header("触发设置")]
		[Tooltip("触发显示的消除次数（第N次消除后，下一次点击时触发）")]
		[SerializeField]
		private int triggerAfterClearCount = 3;

		[Header("Canvas设置")]
		[Tooltip("要显示的Canvas")]
		[SerializeField]
		private Canvas targetCanvas;

		[Tooltip("是否只触发一次")]
		[SerializeField]
		private bool triggerOnce = true;

		private int clearCount;

		private bool waitingForClick;

		private bool hasTriggered;

		private IEventBus eventBus;

		private void Start()
		{
			if (targetCanvas != null)
			{
				targetCanvas.gameObject.SetActive(false);
			}
			if (SceneInitializer.Instance != null)
			{
				eventBus = SceneInitializer.Instance.EventBus;
			}
			if (eventBus != null)
			{
				eventBus.Subscribe<LinesClearedEvent>(OnLinesCleared);
			}
		}

		private void OnDestroy()
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<LinesClearedEvent>(OnLinesCleared);
			}
		}

		private void Update()
		{
			if (waitingForClick && (!triggerOnce || !hasTriggered) && (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)))
			{
				ShowCanvas();
				waitingForClick = false;
				hasTriggered = true;
			}
		}

		private void OnLinesCleared(LinesClearedEvent evt)
		{
			if (!triggerOnce || !hasTriggered)
			{
				clearCount++;
				if (clearCount == triggerAfterClearCount)
				{
					waitingForClick = true;
				}
			}
		}

		private void ShowCanvas()
		{
			if (targetCanvas != null)
			{
				targetCanvas.gameObject.SetActive(true);
			}
		}

		public void HideCanvas()
		{
			if (targetCanvas != null)
			{
				targetCanvas.gameObject.SetActive(false);
			}
		}

		public void ResetCount()
		{
			clearCount = 0;
			waitingForClick = false;
			hasTriggered = false;
		}
	}
}
