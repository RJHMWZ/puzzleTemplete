using System;
using System.Collections;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class CanvasActivateFeedbackPlayer : FeedbackPlayer
	{
		[Header("UI 引用")]
		[Tooltip("事件触发时立即显示的 Panel")]
		[SerializeField]
		private GameObject immediatePanel;

		[Tooltip("延迟后显示的 Canvas")]
		[SerializeField]
		private Canvas delayedCanvas;

		[Header("延迟设置")]
		[Tooltip("显示 Canvas 前的等待时间（秒）")]
		[SerializeField]
		private float canvasDelay = 1.5f;

		private Coroutine activeCoroutine;

		public float SequenceDelay => Mathf.Max(0f, canvasDelay);

		public event Action SequenceCompleted;

		private void Awake()
		{
			EnsureDelayedCanvasIsTopmost();
			if (immediatePanel != null)
			{
				immediatePanel.SetActive(false);
			}
			if (delayedCanvas != null)
			{
				delayedCanvas.gameObject.SetActive(false);
			}
			IvyEndcardTracker.WatchEndcard(immediatePanel, delayedCanvas);
		}

		public override void Play(FeedbackContext context)
		{
			if (context != null && context.EventType == triggerEvent)
			{
				if (activeCoroutine != null)
				{
					StopCoroutine(activeCoroutine);
				}
				activeCoroutine = StartCoroutine(ShowSequence());
			}
		}

		private IEnumerator ShowSequence()
		{
			IvyEndcardTracker.WatchEndcard(immediatePanel, delayedCanvas);
			if (immediatePanel != null)
			{
				immediatePanel.SetActive(true);
			}
			yield return new WaitForSeconds(canvasDelay);
			this.SequenceCompleted?.Invoke();
			if (delayedCanvas != null)
			{
				EnsureDelayedCanvasIsTopmost();
				delayedCanvas.gameObject.SetActive(true);
			}
			activeCoroutine = null;
		}

		public void Reset()
		{
			if (activeCoroutine != null)
			{
				StopCoroutine(activeCoroutine);
				activeCoroutine = null;
			}
			if (immediatePanel != null)
			{
				immediatePanel.SetActive(false);
			}
			if (delayedCanvas != null)
			{
				delayedCanvas.gameObject.SetActive(false);
			}
		}

		private void OnDestroy()
		{
			if (activeCoroutine != null)
			{
				StopCoroutine(activeCoroutine);
			}
		}

		private void EnsureDelayedCanvasIsTopmost()
		{
			if (!(delayedCanvas == null))
			{
				delayedCanvas.overrideSorting = true;
				delayedCanvas.sortingOrder = 2000;
			}
		}
	}
}
