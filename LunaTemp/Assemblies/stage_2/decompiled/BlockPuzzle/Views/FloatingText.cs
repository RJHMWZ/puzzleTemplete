using System;
using DG.Tweening;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class FloatingText : MonoBehaviour
	{
		[Header("组件引用")]
		[SerializeField]
		private SpriteRenderer spriteRenderer;

		private float floatDistance = 0.5f;

		private float duration = 1f;

		private Ease moveEase = Ease.OutQuad;

		private Ease fadeEase = Ease.InQuad;

		private float startScale = 0.5f;

		private float maxScale = 1.2f;

		private float endScale = 1f;

		private float scaleDurationRatio = 0.3f;

		private Sequence animationSequence;

		private Action onComplete;

		private Vector3 startPosition;

		private Vector3 originalScale;

		public SpriteRenderer SpriteRendererComponent => spriteRenderer;

		private void Awake()
		{
			if (spriteRenderer == null)
			{
				spriteRenderer = GetComponent<SpriteRenderer>();
				if (spriteRenderer == null)
				{
					spriteRenderer = base.gameObject.AddComponent<SpriteRenderer>();
				}
			}
			originalScale = base.transform.localScale;
		}

		public void SetAnimationParams(float distance, float animDuration, Ease movementEase, Ease fadeOutEase, float scaleStart, float scaleMax, float scaleEnd, float scaleRatio)
		{
			floatDistance = distance;
			duration = animDuration;
			moveEase = movementEase;
			fadeEase = fadeOutEase;
			startScale = scaleStart;
			maxScale = scaleMax;
			endScale = scaleEnd;
			scaleDurationRatio = scaleRatio;
		}

		public void SetSprite(Sprite sprite)
		{
			if (spriteRenderer != null)
			{
				spriteRenderer.sprite = sprite;
			}
		}

		public void SetColor(Color color)
		{
			if (spriteRenderer != null)
			{
				spriteRenderer.color = color;
			}
		}

		public void Play(Action onAnimationComplete = null)
		{
			onComplete = onAnimationComplete;
			startPosition = base.transform.position;
			Stop();
			if (spriteRenderer != null)
			{
				Color c = spriteRenderer.color;
				c.a = 1f;
				spriteRenderer.color = c;
			}
			base.transform.localScale = originalScale * startScale;
			Vector3 targetPosition = startPosition + new Vector3(0f, floatDistance, 0f);
			float scaleDuration = duration * scaleDurationRatio;
			float fadeStartTime = duration * 0.5f;
			animationSequence = DOTween.Sequence();
			Sequence scaleSequence = DOTween.Sequence();
			scaleSequence.Append(base.transform.DOScale(originalScale * maxScale, scaleDuration * 0.5f).SetEase(Ease.OutBack));
			scaleSequence.Append(base.transform.DOScale(originalScale * endScale, scaleDuration * 0.5f).SetEase(Ease.InOutQuad));
			Tween moveTween = base.transform.DOMove(targetPosition, duration).SetEase(moveEase);
			animationSequence.Join(scaleSequence);
			animationSequence.Join(moveTween);
			if (spriteRenderer != null)
			{
				Tween fadeTween = spriteRenderer.DOFade(0f, duration - fadeStartTime).SetEase(fadeEase).SetDelay(fadeStartTime);
				animationSequence.Join(fadeTween);
			}
			animationSequence.OnComplete(delegate
			{
				OnAnimationComplete();
			});
		}

		public void Stop()
		{
			if (animationSequence != null && animationSequence.IsActive())
			{
				animationSequence.Kill();
				animationSequence = null;
			}
		}

		private void OnAnimationComplete()
		{
			animationSequence = null;
			onComplete?.Invoke();
			onComplete = null;
		}

		public void Reset()
		{
			Stop();
			if (spriteRenderer != null)
			{
				spriteRenderer.sprite = null;
				spriteRenderer.color = Color.white;
			}
			base.transform.localPosition = Vector3.zero;
			base.transform.localScale = originalScale;
		}

		private void OnDestroy()
		{
			Stop();
		}
	}
}
