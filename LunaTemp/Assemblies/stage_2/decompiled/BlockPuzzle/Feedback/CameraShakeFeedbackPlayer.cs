using DG.Tweening;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class CameraShakeFeedbackPlayer : FeedbackPlayer
	{
		[Header("震动设置")]
		[Tooltip("震动持续时间（秒）")]
		[SerializeField]
		private float shakeDuration = 0.3f;

		[Tooltip("震动强度（Vector3）")]
		[SerializeField]
		private Vector3 shakeStrength = new Vector3(0.2f, 0.2f, 0f);

		[Tooltip("震动频率（Vibrato）")]
		[SerializeField]
		private int shakeVibrato = 10;

		[Tooltip("随机性（Randomness）")]
		[SerializeField]
		private float shakeRandomness = 90f;

		[Tooltip("是否在震动结束时平滑淡出")]
		[SerializeField]
		private bool fadeOut = true;

		[Tooltip("当连续消除时是否叠加震动")]
		[SerializeField]
		private bool accumulateShake = false;

		private Camera mainCamera;

		private Vector3 originalLocalPosition;

		private Tween currentShakeTween;

		private bool isOriginalPosCached = false;

		private void Awake()
		{
			if (triggerEvent == GameEventType.None)
			{
				triggerEvent = GameEventType.MatchCleared;
			}
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			if (mainCamera == null)
			{
				mainCamera = Camera.main;
			}
		}

		public override void Play(FeedbackContext context)
		{
			if (context == null || context.EventType != triggerEvent)
			{
				return;
			}
			if (mainCamera == null)
			{
				mainCamera = Camera.main;
				if (mainCamera == null)
				{
					return;
				}
			}
			if (!isOriginalPosCached)
			{
				originalLocalPosition = mainCamera.transform.localPosition;
				isOriginalPosCached = true;
			}
			if (currentShakeTween != null && currentShakeTween.IsActive())
			{
				if (!accumulateShake)
				{
					currentShakeTween.Kill();
					mainCamera.transform.localPosition = originalLocalPosition;
				}
				else
				{
					currentShakeTween.Complete();
				}
			}
			currentShakeTween = mainCamera.transform.DOShakePosition(shakeDuration, shakeStrength, shakeVibrato, shakeRandomness, false, fadeOut).OnComplete(delegate
			{
				mainCamera.transform.localPosition = originalLocalPosition;
				isOriginalPosCached = false;
			});
		}

		private void OnDestroy()
		{
			if (currentShakeTween != null && currentShakeTween.IsActive())
			{
				currentShakeTween.Kill();
			}
			if (mainCamera != null && isOriginalPosCached)
			{
				mainCamera.transform.localPosition = originalLocalPosition;
			}
		}
	}
}
