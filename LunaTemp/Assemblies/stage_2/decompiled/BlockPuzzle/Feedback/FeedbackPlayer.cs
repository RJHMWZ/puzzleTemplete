using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public abstract class FeedbackPlayer : MonoBehaviour
	{
		[Header("触发设置")]
		[Tooltip("触发此反馈的事件类型")]
		[SerializeField]
		protected GameEventType triggerEvent;

		[Tooltip("播放延迟（秒）")]
		[SerializeField]
		protected float delay = 0f;

		public GameEventType TriggerEvent => triggerEvent;

		public float Delay => delay;

		public virtual bool CanPlay(FeedbackContext context)
		{
			if (context == null)
			{
				return false;
			}
			if (context.EventType != triggerEvent)
			{
				return false;
			}
			return true;
		}

		public abstract void Play(FeedbackContext context);

		protected virtual void OnEnable()
		{
			FeedbackDispatcher.Register(this);
		}

		protected virtual void OnDisable()
		{
			FeedbackDispatcher.Unregister(this);
		}
	}
}
