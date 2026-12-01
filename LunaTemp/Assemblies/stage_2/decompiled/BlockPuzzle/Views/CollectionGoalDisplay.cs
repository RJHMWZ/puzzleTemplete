using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Views
{
	public class CollectionGoalDisplay : MonoBehaviour
	{
		public enum LayoutDirection
		{
			Horizontal,
			Vertical
		}

		public enum DisplayMode
		{
			Remaining,
			Progress,
			Collected
		}

		private class GoalItemUI
		{
			public GameObject Root;

			public Image Icon;

			public Image CheckmarkImage;

			public Text CountText;

			public string BlockTypeId;

			public int RequiredCount;

			public int CurrentCount;

			public bool IsCompleted;

			public Tween CurrentBounceTween;

			public Vector3 OriginalScale;

			public RectTransform RectTransform;

			public Vector2 OriginalAnchoredPosition;

			public Vector3 OriginalLocalPosition;
		}

		[Header("UI 引用")]
		[SerializeField]
		private Transform goalsContainer;

		[SerializeField]
		private GameObject goalItemPrefab;

		[Header("布局设置")]
		[Tooltip("目标项之间的间距")]
		[SerializeField]
		private float itemSpacing = 80f;

		[Tooltip("布局方向")]
		[SerializeField]
		private LayoutDirection layoutDirection = LayoutDirection.Horizontal;

		[Tooltip("整体布局偏移")]
		[SerializeField]
		private Vector2 layoutOffset = Vector2.zero;

		[Header("显示设置")]
		[Tooltip("显示模式：剩余数量 或 已收集/目标")]
		[SerializeField]
		private DisplayMode displayMode = DisplayMode.Remaining;

		[Tooltip("目标完成时是否隐藏")]
		[SerializeField]
		private bool hideCompletedGoals = false;

		[Tooltip("延迟更新模式：等待飞行动画完成后再更新数字")]
		[SerializeField]
		private bool delayedUpdateMode = true;

		[Header("完成状态")]
		[Tooltip("目标完成时显示的对钩图标")]
		[SerializeField]
		private Sprite completedCheckmarkSprite;

		[Tooltip("对钩出现动画时长")]
		[SerializeField]
		private float checkmarkAnimDuration = 0.3f;

		[Tooltip("对钩缩放峰值")]
		[SerializeField]
		private float checkmarkScalePeak = 1.4f;

		[Header("渲染层级")]
		[Tooltip("Canvas 的 sorting order")]
		[SerializeField]
		private int sortingOrder = 100;

		[Header("调试")]
		[SerializeField]
		private bool showDebugLog = false;

		[Header("到达动画")]
		[Tooltip("图标弹跳缩放")]
		[SerializeField]
		private float bounceScale = 1.3f;

		[Tooltip("图标弹跳时间")]
		[SerializeField]
		private float bounceDuration = 0.15f;

		[Header("到达特效")]
		[Tooltip("到达特效预制体（带 Animator 的帧动画）")]
		[SerializeField]
		private GameObject arriveEffectPrefab;

		[Tooltip("特效最大同时存在数量")]
		[SerializeField]
		private int maxEffectCount = 3;

		[Tooltip("特效持续时间（自动销毁）")]
		[SerializeField]
		private float effectDuration = 0.5f;

		private IEventBus eventBus;

		private LevelConfig levelConfig;

		private BlockTypeCollection blockTypeCollection;

		private Dictionary<string, GoalItemUI> goalItems = new Dictionary<string, GoalItemUI>();

		private readonly List<GoalItemUI> orderedGoalItems = new List<GoalItemUI>();

		private bool finalTickShowPlaying;

		private Action finalTickShowCompleted;

		private Queue<GameObject> effectPool = new Queue<GameObject>();

		private List<GameObject> activeEffects = new List<GameObject>();

		public bool DelayedUpdateMode => delayedUpdateMode;

		public static CollectionGoalDisplay Instance { get; private set; }

		private void Start()
		{
			if (SceneInitializer.Instance != null)
			{
				Initialize(SceneInitializer.Instance.EventBus, SceneInitializer.Instance.LevelConfig, SceneInitializer.Instance.LevelConfig?.BlockTypeCollection);
			}
		}

		public void Initialize(IEventBus eventBus, LevelConfig levelConfig, BlockTypeCollection blockTypeCollection)
		{
			if (this.eventBus != null)
			{
				this.eventBus.Unsubscribe<CollectionProgressChangedEvent>(OnProgressChanged);
				this.eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
			}
			this.eventBus = eventBus;
			this.levelConfig = levelConfig;
			this.blockTypeCollection = blockTypeCollection;
			if (showDebugLog)
			{
				Debug.Log($"[CollectionGoalDisplay] Initialize - LevelConfig: {levelConfig?.name}, Goals: {(levelConfig?.CollectionGoals?.Length).GetValueOrDefault()}");
			}
			if (eventBus != null)
			{
				eventBus.Subscribe<CollectionProgressChangedEvent>(OnProgressChanged);
				eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
			}
			CreateGoalItems();
		}

		private void CreateGoalItems()
		{
			ClearGoalItems();
			if (levelConfig?.CollectionGoals == null || levelConfig.CollectionGoals.Length == 0)
			{
				if (showDebugLog)
				{
					Debug.Log("[CollectionGoalDisplay] No collection goals, hiding container");
				}
				if (goalsContainer != null)
				{
					goalsContainer.gameObject.SetActive(false);
				}
				return;
			}
			if (goalsContainer != null)
			{
				goalsContainer.gameObject.SetActive(true);
			}
			if (showDebugLog)
			{
				Debug.Log($"[CollectionGoalDisplay] Creating {levelConfig.CollectionGoals.Length} goal items");
			}
			for (int i = 0; i < levelConfig.CollectionGoals.Length; i++)
			{
				CollectionGoal goal = levelConfig.CollectionGoals[i];
				if (goal == null)
				{
					if (showDebugLog)
					{
						Debug.LogWarning($"[CollectionGoalDisplay] Goal at index {i} is null");
					}
					continue;
				}
				if (string.IsNullOrEmpty(goal.BlockTypeId))
				{
					if (showDebugLog)
					{
						Debug.LogWarning($"[CollectionGoalDisplay] Goal at index {i} has empty BlockTypeId");
					}
					continue;
				}
				if (showDebugLog)
				{
					Debug.Log($"[CollectionGoalDisplay] Creating goal item: {goal.BlockTypeId}, required: {goal.RequiredCount}");
				}
				CreateGoalItem(goal.BlockTypeId, goal.RequiredCount, goalItems.Count);
			}
			ApplyGoalItemLayout();
			if (showDebugLog)
			{
				Debug.Log($"[CollectionGoalDisplay] Created {goalItems.Count} goal items");
			}
		}

		private void CreateGoalItem(string blockTypeId, int requiredCount, int index)
		{
			if (goalItemPrefab == null)
			{
				Debug.LogError("[CollectionGoalDisplay] goalItemPrefab is null!");
				return;
			}
			if (goalsContainer == null)
			{
				Debug.LogError("[CollectionGoalDisplay] goalsContainer is null!");
				return;
			}
			string key = $"{blockTypeId}_{index}";
			if (goalItems.ContainsKey(key))
			{
				if (showDebugLog)
				{
					Debug.LogWarning("[CollectionGoalDisplay] Goal item with key " + key + " already exists");
				}
				return;
			}
			GameObject itemObj = UnityEngine.Object.Instantiate(goalItemPrefab, goalsContainer);
			itemObj.name = "GoalItem_" + blockTypeId;
			itemObj.SetActive(true);
			Canvas itemCanvas = itemObj.GetComponent<Canvas>();
			if (itemCanvas == null)
			{
				itemCanvas = itemObj.AddComponent<Canvas>();
			}
			itemCanvas.overrideSorting = true;
			itemCanvas.sortingOrder = sortingOrder;
			if (itemObj.GetComponent<GraphicRaycaster>() == null)
			{
				itemObj.AddComponent<GraphicRaycaster>();
			}
			RectTransform rectTransform = itemObj.GetComponent<RectTransform>();
			Image icon = itemObj.GetComponentInChildren<Image>();
			Text countText = itemObj.GetComponentInChildren<Text>();
			Image checkmarkImage = null;
			if (completedCheckmarkSprite != null && countText != null)
			{
				GameObject checkmarkObj = new GameObject("Checkmark");
				checkmarkObj.transform.SetParent(countText.transform.parent);
				checkmarkObj.transform.localPosition = countText.transform.localPosition;
				checkmarkObj.transform.localScale = Vector3.one;
				checkmarkImage = checkmarkObj.AddComponent<Image>();
				checkmarkImage.sprite = completedCheckmarkSprite;
				checkmarkImage.preserveAspect = true;
				RectTransform checkmarkRect = checkmarkObj.GetComponent<RectTransform>();
				RectTransform textRect = countText.GetComponent<RectTransform>();
				if (checkmarkRect != null && textRect != null)
				{
					checkmarkRect.sizeDelta = textRect.sizeDelta;
					checkmarkRect.anchorMin = textRect.anchorMin;
					checkmarkRect.anchorMax = textRect.anchorMax;
					checkmarkRect.anchoredPosition = textRect.anchoredPosition;
				}
				checkmarkObj.SetActive(false);
			}
			GoalItemUI item = new GoalItemUI
			{
				Root = itemObj,
				Icon = icon,
				CheckmarkImage = checkmarkImage,
				CountText = countText,
				BlockTypeId = blockTypeId,
				RequiredCount = requiredCount,
				CurrentCount = 0,
				IsCompleted = false,
				CurrentBounceTween = null,
				OriginalScale = ((icon != null) ? icon.transform.localScale : Vector3.one),
				RectTransform = rectTransform,
				OriginalAnchoredPosition = ((rectTransform != null) ? rectTransform.anchoredPosition : Vector2.zero),
				OriginalLocalPosition = itemObj.transform.localPosition
			};
			if (item.Icon != null)
			{
				Sprite targetSprite = null;
				if (levelConfig != null && levelConfig.CollectionGoals != null)
				{
					CollectionGoal[] collectionGoals = levelConfig.CollectionGoals;
					foreach (CollectionGoal goal in collectionGoals)
					{
						if (goal.BlockTypeId == blockTypeId)
						{
							targetSprite = goal.GetGoalIconSprite(blockTypeCollection);
							break;
						}
					}
				}
				if (targetSprite == null && blockTypeCollection != null)
				{
					BlockTypeData blockType = blockTypeCollection.GetType(blockTypeId);
					if (blockType != null)
					{
						targetSprite = blockType.Sprite;
					}
				}
				if (targetSprite != null)
				{
					item.Icon.sprite = targetSprite;
				}
			}
			goalItems[key] = item;
			orderedGoalItems.Add(item);
			UpdateGoalItemDisplay(item);
			if (showDebugLog)
			{
				Debug.Log($"[CollectionGoalDisplay] Created goal item: {key}, Icon: {icon != null}, Text: {countText != null}");
			}
		}

		private void ApplyGoalItemLayout()
		{
			int activeCount = 0;
			foreach (GoalItemUI item in orderedGoalItems)
			{
				if (item?.Root != null && item.Root.activeSelf)
				{
					activeCount++;
				}
			}
			if (activeCount <= 0)
			{
				return;
			}
			int activeIndex = 0;
			float centerOffset = (float)(activeCount - 1) * 0.5f;
			foreach (GoalItemUI item2 in orderedGoalItems)
			{
				if (!(item2?.Root == null) && item2.Root.activeSelf)
				{
					float centeredIndex = (float)activeIndex - centerOffset;
					if (item2.RectTransform != null)
					{
						Vector2 offset2 = ((layoutDirection == LayoutDirection.Horizontal) ? new Vector2(centeredIndex * itemSpacing, 0f) : new Vector2(0f, (0f - centeredIndex) * itemSpacing));
						item2.RectTransform.anchoredPosition = item2.OriginalAnchoredPosition + offset2 + layoutOffset;
					}
					else
					{
						Vector3 offset = ((layoutDirection == LayoutDirection.Horizontal) ? new Vector3(centeredIndex * itemSpacing, 0f, 0f) : new Vector3(0f, (0f - centeredIndex) * itemSpacing, 0f));
						item2.Root.transform.localPosition = item2.OriginalLocalPosition + offset + new Vector3(layoutOffset.x, layoutOffset.y, 0f);
					}
					activeIndex++;
				}
			}
		}

		private void UpdateGoalItemDisplay(GoalItemUI item)
		{
			if (item == null)
			{
				return;
			}
			int remaining = Mathf.Max(0, item.RequiredCount - item.CurrentCount);
			bool wasCompleted = item.IsCompleted;
			item.IsCompleted = remaining <= 0;
			if (item.IsCompleted)
			{
				if (item.CountText != null)
				{
					item.CountText.gameObject.SetActive(false);
				}
				if (item.CheckmarkImage != null)
				{
					if (!wasCompleted)
					{
						PlayCheckmarkAnimation(item);
					}
					else
					{
						item.CheckmarkImage.gameObject.SetActive(true);
					}
				}
			}
			else
			{
				if (item.CheckmarkImage != null)
				{
					item.CheckmarkImage.gameObject.SetActive(false);
				}
				if (item.CountText != null)
				{
					item.CountText.gameObject.SetActive(true);
					switch (displayMode)
					{
					case DisplayMode.Remaining:
						item.CountText.text = remaining.ToString();
						break;
					case DisplayMode.Progress:
						item.CountText.text = $"{item.CurrentCount}/{item.RequiredCount}";
						break;
					case DisplayMode.Collected:
						item.CountText.text = item.CurrentCount.ToString();
						break;
					}
				}
			}
			if (hideCompletedGoals && item.Root != null)
			{
				item.Root.SetActive(!item.IsCompleted);
			}
		}

		private void PlayCheckmarkAnimation(GoalItemUI item)
		{
			if (item?.CheckmarkImage == null)
			{
				return;
			}
			bool completesAllGoals = IsAllCompleted() && !hideCompletedGoals;
			if (completesAllGoals)
			{
				finalTickShowPlaying = true;
			}
			Image checkmark = item.CheckmarkImage;
			checkmark.gameObject.SetActive(true);
			checkmark.transform.localScale = Vector3.zero;
			Color color = checkmark.color;
			color.a = 0f;
			checkmark.color = color;
			Sequence seq = DOTween.Sequence();
			seq.Append(checkmark.transform.DOScale(checkmarkScalePeak, checkmarkAnimDuration * 0.5f).SetEase(Ease.OutBack));
			seq.Join(checkmark.DOFade(1f, checkmarkAnimDuration * 0.3f));
			seq.Append(checkmark.transform.DOScale(1f, checkmarkAnimDuration * 0.5f).SetEase(Ease.OutBounce));
			seq.OnComplete(delegate
			{
				if (completesAllGoals)
				{
					finalTickShowPlaying = false;
					Action action = finalTickShowCompleted;
					finalTickShowCompleted = null;
					action?.Invoke();
				}
			});
		}

		private void OnProgressChanged(CollectionProgressChangedEvent e)
		{
			if (!string.IsNullOrEmpty(e.BlockTypeId) && !delayedUpdateMode)
			{
				UpdateGoalProgressInternal(e.BlockTypeId, e.CurrentCount, e.RequiredCount);
			}
		}

		private void UpdateGoalProgressInternal(string blockTypeId, int currentCount, int requiredCount)
		{
			foreach (KeyValuePair<string, GoalItemUI> kvp in goalItems)
			{
				if (kvp.Value.BlockTypeId == blockTypeId)
				{
					kvp.Value.CurrentCount = currentCount;
					kvp.Value.RequiredCount = requiredCount;
					UpdateGoalItemDisplay(kvp.Value);
				}
			}
		}

		public void UpdateGoalProgress(string blockTypeId)
		{
			GameSession session = SceneInitializer.Instance?.Session;
			if (session?.CollectionTracker != null)
			{
				var (current, required) = session.CollectionTracker.GetProgress(blockTypeId);
				UpdateGoalProgressInternal(blockTypeId, current, required);
			}
		}

		private void OnGameStateChanged(GameStateChangedEvent e)
		{
			if (e.NewState == GameState.Playing && e.OldState != GameState.Paused)
			{
				ResetDisplay();
			}
		}

		public void ResetDisplay()
		{
			foreach (GoalItemUI item in goalItems.Values)
			{
				item.CurrentCount = 0;
				item.IsCompleted = false;
				if (item.CheckmarkImage != null)
				{
					item.CheckmarkImage.gameObject.SetActive(false);
				}
				if (item.CountText != null)
				{
					item.CountText.gameObject.SetActive(true);
				}
				UpdateGoalItemDisplay(item);
			}
		}

		private void ClearGoalItems()
		{
			foreach (GoalItemUI item in goalItems.Values)
			{
				if (item.Root != null)
				{
					UnityEngine.Object.Destroy(item.Root);
				}
			}
			goalItems.Clear();
			orderedGoalItems.Clear();
		}

		public int GetRemainingCount(string blockTypeId)
		{
			foreach (GoalItemUI item in goalItems.Values)
			{
				if (item.BlockTypeId == blockTypeId)
				{
					return Mathf.Max(0, item.RequiredCount - item.CurrentCount);
				}
			}
			return 0;
		}

		public int GetTotalRemainingCount()
		{
			int total = 0;
			foreach (GoalItemUI item in goalItems.Values)
			{
				total += Mathf.Max(0, item.RequiredCount - item.CurrentCount);
			}
			return total;
		}

		public void RunAfterFinalTickShow(Action callback)
		{
			if (callback != null)
			{
				if (!finalTickShowPlaying)
				{
					callback();
				}
				else
				{
					finalTickShowCompleted = (Action)Delegate.Combine(finalTickShowCompleted, callback);
				}
			}
		}

		public bool IsAllCompleted()
		{
			foreach (GoalItemUI item in goalItems.Values)
			{
				if (!item.IsCompleted)
				{
					return false;
				}
			}
			return goalItems.Count > 0;
		}

		public Vector3 GetGoalIconWorldPosition(string blockTypeId)
		{
			foreach (GoalItemUI item in goalItems.Values)
			{
				if (item.BlockTypeId == blockTypeId && item.Icon != null)
				{
					return item.Icon.transform.position;
				}
			}
			return Vector3.zero;
		}

		public bool IsCollectionTarget(string blockTypeId)
		{
			foreach (GoalItemUI item in goalItems.Values)
			{
				if (item.BlockTypeId == blockTypeId)
				{
					return true;
				}
			}
			return false;
		}

		public void PlayArriveAnimation(string blockTypeId)
		{
			foreach (GoalItemUI item in goalItems.Values)
			{
				if (item.BlockTypeId == blockTypeId && item.Icon != null)
				{
					PlayItemBounce(item);
					break;
				}
			}
		}

		private void PlayItemBounce(GoalItemUI item)
		{
			if (!(item?.Icon == null))
			{
				Transform iconTransform = item.Icon.transform;
				if (item.CurrentBounceTween != null && item.CurrentBounceTween.IsActive())
				{
					item.CurrentBounceTween.Kill();
				}
				Vector3 currentScale = iconTransform.localScale;
				Vector3 targetScale = item.OriginalScale * bounceScale;
				if (currentScale.x > targetScale.x)
				{
					targetScale = currentScale * 1.1f;
				}
				Sequence seq = DOTween.Sequence();
				seq.Append(iconTransform.DOScale(targetScale, bounceDuration * 0.4f).SetEase(Ease.OutQuad));
				seq.Append(iconTransform.DOScale(item.OriginalScale, bounceDuration * 0.6f).SetEase(Ease.OutBounce));
				item.CurrentBounceTween = seq;
				PlayArriveEffect(iconTransform.position);
			}
		}

		private void PlayArriveEffect(Vector3 position)
		{
			if (arriveEffectPrefab == null)
			{
				return;
			}
			if (activeEffects.Count >= maxEffectCount)
			{
				GameObject oldest = activeEffects[0];
				activeEffects.RemoveAt(0);
				if (oldest != null)
				{
					oldest.transform.position = position;
					oldest.SetActive(true);
					Animator animator2 = oldest.GetComponent<Animator>();
					if (animator2 != null)
					{
						animator2.Play(0, 0, 0f);
					}
					activeEffects.Add(oldest);
					StartCoroutine(ReturnEffectToPool(oldest, effectDuration));
					return;
				}
			}
			GameObject effect;
			if (effectPool.Count > 0)
			{
				effect = effectPool.Dequeue();
				effect.transform.position = position;
				effect.SetActive(true);
				Animator animator = effect.GetComponent<Animator>();
				if (animator != null)
				{
					animator.Play(0, 0, 0f);
				}
			}
			else
			{
				effect = UnityEngine.Object.Instantiate(arriveEffectPrefab, position, Quaternion.identity, base.transform);
			}
			activeEffects.Add(effect);
			StartCoroutine(ReturnEffectToPool(effect, effectDuration));
		}

		private IEnumerator ReturnEffectToPool(GameObject effect, float delay)
		{
			yield return new WaitForSeconds(delay);
			if (effect != null)
			{
				activeEffects.Remove(effect);
				effect.SetActive(false);
				effectPool.Enqueue(effect);
			}
		}

		private void Awake()
		{
			Instance = this;
		}

		private void OnDestroy()
		{
			finalTickShowPlaying = false;
			finalTickShowCompleted = null;
			if (eventBus != null)
			{
				eventBus.Unsubscribe<CollectionProgressChangedEvent>(OnProgressChanged);
				eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
			}
			ClearGoalItems();
		}
	}
}
