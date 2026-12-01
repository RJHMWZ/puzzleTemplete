using System;
using System.Collections;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class AnimatorEffectPlayer : MonoBehaviour
	{
		[SerializeField]
		private Animator animator;

		[SerializeField]
		private string playTriggerName = "Play";

		[SerializeField]
		private string playStateName = "Play";

		private Action onComplete;

		private bool isPlaying;

		private Coroutine checkCompleteCoroutine;

		public bool IsPlaying => isPlaying;

		public Animator Animator
		{
			get
			{
				return animator;
			}
			set
			{
				animator = value;
			}
		}

		public string PlayTriggerName
		{
			get
			{
				return playTriggerName;
			}
			set
			{
				playTriggerName = value;
			}
		}

		public string PlayStateName
		{
			get
			{
				return playStateName;
			}
			set
			{
				playStateName = value;
			}
		}

		private void Awake()
		{
			if (animator == null)
			{
				animator = GetComponent<Animator>();
			}
		}

		public void Play(Action onComplete = null)
		{
			this.onComplete = onComplete;
			isPlaying = true;
			if (animator == null)
			{
				Debug.LogWarning("AnimatorEffectPlayer: Animator is null, cannot play animation");
				CompleteAnimation();
				return;
			}
			animator.Rebind();
			animator.Update(0f);
			animator.Play(playStateName, 0, 0f);
			animator.Update(0f);
			if (checkCompleteCoroutine != null)
			{
				StopCoroutine(checkCompleteCoroutine);
			}
			checkCompleteCoroutine = StartCoroutine(CheckAnimationComplete());
		}

		public void Stop()
		{
			isPlaying = false;
			if (checkCompleteCoroutine != null)
			{
				StopCoroutine(checkCompleteCoroutine);
				checkCompleteCoroutine = null;
			}
			if (animator != null)
			{
				animator.Rebind();
			}
			onComplete = null;
		}

		public void OnAnimationComplete()
		{
			if (isPlaying)
			{
				CompleteAnimation();
			}
		}

		private void CompleteAnimation()
		{
			isPlaying = false;
			if (checkCompleteCoroutine != null)
			{
				StopCoroutine(checkCompleteCoroutine);
				checkCompleteCoroutine = null;
			}
			Action callback = onComplete;
			onComplete = null;
			callback?.Invoke();
		}

		private IEnumerator CheckAnimationComplete()
		{
			yield return null;
			if (animator == null)
			{
				CompleteAnimation();
				yield break;
			}
			float waitTime = 0f;
			while (!animator.GetCurrentAnimatorStateInfo(0).IsName(playStateName))
			{
				waitTime += Time.deltaTime;
				if (waitTime > 2f)
				{
					Debug.LogWarning("AnimatorEffectPlayer: Timeout waiting for state '" + playStateName + "'");
					CompleteAnimation();
					yield break;
				}
				yield return null;
			}
			while (animator.GetCurrentAnimatorStateInfo(0).IsName(playStateName) && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
			{
				yield return null;
			}
			CompleteAnimation();
		}
	}
}
