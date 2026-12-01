using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class ActivateObjectFeedbackPlayer : MonoBehaviour
	{
		[Header("事件配置列表")]
		[Tooltip("配置不同事件触发时激活/关闭的物体")]
		[SerializeField]
		private List<ActivateObjectConfig> configs = new List<ActivateObjectConfig>();

		private Dictionary<GameEventType, List<ActivateObjectConfig>> configsByEvent;

		private Dictionary<int, Coroutine> revertCoroutines = new Dictionary<int, Coroutine>();

		private List<Coroutine> actionDelayCoroutines = new List<Coroutine>();

		private void Awake()
		{
			BuildIndex();
		}

		private void OnEnable()
		{
			FeedbackDispatcher.Register(this);
		}

		private void OnDisable()
		{
			FeedbackDispatcher.Unregister(this);
			CancelAllDelayedActions();
			CancelAllReverts();
		}

		private void BuildIndex()
		{
			configsByEvent = new Dictionary<GameEventType, List<ActivateObjectConfig>>();
			foreach (ActivateObjectConfig config in configs)
			{
				if (config != null && !(config.targetObject == null))
				{
					if (!configsByEvent.ContainsKey(config.eventType))
					{
						configsByEvent[config.eventType] = new List<ActivateObjectConfig>();
					}
					configsByEvent[config.eventType].Add(config);
				}
			}
		}

		public IEnumerable<GameEventType> GetListenedEventTypes()
		{
			if (configsByEvent == null)
			{
				BuildIndex();
			}
			return configsByEvent.Keys;
		}

		public bool CanPlay(FeedbackContext context)
		{
			if (context == null)
			{
				return false;
			}
			if (configsByEvent == null)
			{
				BuildIndex();
			}
			return configsByEvent.ContainsKey(context.EventType);
		}

		public void Play(FeedbackContext context)
		{
			if (context == null)
			{
				return;
			}
			if (configsByEvent == null)
			{
				BuildIndex();
			}
			if (!configsByEvent.TryGetValue(context.EventType, out var matchedConfigs))
			{
				return;
			}
			foreach (ActivateObjectConfig config in matchedConfigs)
			{
				if (!(config.targetObject == null))
				{
					if (config.actionDelay > 0f)
					{
						Coroutine coroutine = StartCoroutine(ApplyActionDelayed(config));
						actionDelayCoroutines.Add(coroutine);
					}
					else
					{
						ApplyAction(config);
					}
				}
			}
		}

		private IEnumerator ApplyActionDelayed(ActivateObjectConfig config)
		{
			yield return new WaitForSeconds(config.actionDelay);
			if (config.targetObject != null)
			{
				ApplyAction(config);
			}
		}

		private void CancelAllDelayedActions()
		{
			foreach (Coroutine coroutine in actionDelayCoroutines)
			{
				if (coroutine != null)
				{
					StopCoroutine(coroutine);
				}
			}
			actionDelayCoroutines.Clear();
		}

		private void ApplyAction(ActivateObjectConfig config)
		{
			GameObject target = config.targetObject;
			int targetKey = target.GetInstanceID();
			bool previousState = target.activeSelf;
			switch (config.action)
			{
			case ActivateAction.Activate:
				target.SetActive(true);
				break;
			case ActivateAction.Deactivate:
				target.SetActive(false);
				break;
			case ActivateAction.Toggle:
				target.SetActive(!target.activeSelf);
				break;
			}
			if (config.autoRevert && config.revertDelay > 0f)
			{
				if (revertCoroutines.TryGetValue(targetKey, out var existingCoroutine) && existingCoroutine != null)
				{
					StopCoroutine(existingCoroutine);
				}
				Coroutine coroutine = StartCoroutine(RevertAfterDelay(target, targetKey, previousState, config.revertDelay));
				revertCoroutines[targetKey] = coroutine;
			}
		}

		private IEnumerator RevertAfterDelay(GameObject target, int targetKey, bool previousState, float delay)
		{
			yield return new WaitForSeconds(delay);
			if (target != null)
			{
				target.SetActive(previousState);
			}
			revertCoroutines.Remove(targetKey);
		}

		private void CancelAllReverts()
		{
			foreach (Coroutine coroutine in revertCoroutines.Values)
			{
				if (coroutine != null)
				{
					StopCoroutine(coroutine);
				}
			}
			revertCoroutines.Clear();
		}

		public void AddConfig(ActivateObjectConfig config)
		{
			if (config == null)
			{
				return;
			}
			configs.Add(config);
			if (configsByEvent != null && config.targetObject != null)
			{
				if (!configsByEvent.ContainsKey(config.eventType))
				{
					configsByEvent[config.eventType] = new List<ActivateObjectConfig>();
				}
				configsByEvent[config.eventType].Add(config);
			}
		}

		public void RemoveConfig(ActivateObjectConfig config)
		{
			if (config != null)
			{
				configs.Remove(config);
				if (configsByEvent != null && configsByEvent.TryGetValue(config.eventType, out var list))
				{
					list.Remove(config);
				}
			}
		}
	}
}
