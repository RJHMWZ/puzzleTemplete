using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Configs;
using DG.Tweening;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// 收集目标显示组件 - 显示收集目标的进度
    /// 支持多个目标同时显示，每个目标显示：图标 + 剩余数量
    /// </summary>
    public class CollectionGoalDisplay : MonoBehaviour
    {
        [Header("UI 引用")]
        [SerializeField] private Transform goalsContainer;
        [SerializeField] private GameObject goalItemPrefab;
        
        [Header("布局设置")]
        [Tooltip("目标项之间的间距")]
        [SerializeField] private float itemSpacing = 80f;
        
        [Tooltip("布局方向")]
        [SerializeField] private LayoutDirection layoutDirection = LayoutDirection.Horizontal;

        [Tooltip("整体布局偏移")]
        [SerializeField] private Vector2 layoutOffset = Vector2.zero;
        
        public enum LayoutDirection
        {
            Horizontal,     // 水平排列
            Vertical        // 垂直排列
        }
        
        [Header("显示设置")]
        [Tooltip("显示模式：剩余数量 或 已收集/目标")]
        [SerializeField] private DisplayMode displayMode = DisplayMode.Remaining;
        
        [Tooltip("目标完成时是否隐藏")]
        [SerializeField] private bool hideCompletedGoals = false;
        
        [Tooltip("延迟更新模式：等待飞行动画完成后再更新数字")]
        [SerializeField] private bool delayedUpdateMode = true;
        
        public enum DisplayMode
        {
            Remaining,      // 显示剩余数量：5
            Progress,       // 显示进度：3/10
            Collected       // 显示已收集：3
        }
        
        [Header("完成状态")]
        [Tooltip("目标完成时显示的对钩图标")]
        [SerializeField] private Sprite completedCheckmarkSprite;
        
        [Tooltip("对钩出现动画时长")]
        [SerializeField] private float checkmarkAnimDuration = 0.3f;
        
        [Tooltip("对钩缩放峰值")]
        [SerializeField] private float checkmarkScalePeak = 1.4f;
        
        [Header("渲染层级")]
        [Tooltip("Canvas 的 sorting order")]
        [SerializeField] private int sortingOrder = 100;
        
        [Header("调试")]
        [SerializeField] private bool showDebugLog = false;
        
        [Header("到达动画")]
        [Tooltip("图标弹跳缩放")]
        [SerializeField] private float bounceScale = 1.3f;
        
        [Tooltip("图标弹跳时间")]
        [SerializeField] private float bounceDuration = 0.15f;
        
        [Header("到达特效")]
        [Tooltip("到达特效预制体（带 Animator 的帧动画）")]
        [SerializeField] private GameObject arriveEffectPrefab;
        
        [Tooltip("特效最大同时存在数量")]
        [SerializeField] private int maxEffectCount = 3;
        
        [Tooltip("特效持续时间（自动销毁）")]
        [SerializeField] private float effectDuration = 0.5f;
        
        private IEventBus eventBus;
        private LevelConfig levelConfig;
        private BlockTypeCollection blockTypeCollection;
        private Dictionary<string, GoalItemUI> goalItems = new Dictionary<string, GoalItemUI>();
        private readonly List<GoalItemUI> orderedGoalItems = new List<GoalItemUI>();
        private bool finalTickShowPlaying;
        private System.Action finalTickShowCompleted;
        
        /// <summary>
        /// 单个目标项的UI引用
        /// </summary>
        private class GoalItemUI
        {
            public GameObject Root;
            public Image Icon;
            public Image CheckmarkImage;    // 对钩图标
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
        
        // 特效对象池
        private Queue<GameObject> effectPool = new Queue<GameObject>();
        private List<GameObject> activeEffects = new List<GameObject>();
        
        private void Start()
        {
            // 自动从 SceneInitializer 获取依赖
            if (SceneInitializer.Instance != null)
            {
                Initialize(
                    SceneInitializer.Instance.EventBus,
                    SceneInitializer.Instance.LevelConfig,
                    SceneInitializer.Instance.LevelConfig?.BlockTypeCollection
                );
            }
        }
        
        /// <summary>
        /// 初始化收集目标显示
        /// </summary>
        public void Initialize(IEventBus eventBus, LevelConfig levelConfig, BlockTypeCollection blockTypeCollection)
        {
            // SceneInitializer and MechanicPreviewBridge can both initialize this
            // component during one startup. Remove the previous subscriptions before
            // rebinding so a goal progress event updates each UI item exactly once.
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
                Debug.Log($"[CollectionGoalDisplay] Initialize - LevelConfig: {levelConfig?.name}, Goals: {levelConfig?.CollectionGoals?.Length ?? 0}");
            }
            
            // 订阅事件
            if (eventBus != null)
            {
                eventBus.Subscribe<CollectionProgressChangedEvent>(OnProgressChanged);
                eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
            
            // 创建目标UI
            CreateGoalItems();
        }
        
        /// <summary>
        /// 创建所有目标项的UI
        /// </summary>
        private void CreateGoalItems()
        {
            // 清除现有项
            ClearGoalItems();
            
            if (levelConfig?.CollectionGoals == null || levelConfig.CollectionGoals.Length == 0)
            {
                if (showDebugLog)
                    Debug.Log("[CollectionGoalDisplay] No collection goals, hiding container");
                    
                // 没有收集目标，隐藏整个容器
                if (goalsContainer != null)
                    goalsContainer.gameObject.SetActive(false);
                return;
            }
            
            if (goalsContainer != null)
                goalsContainer.gameObject.SetActive(true);
            
            if (showDebugLog)
                Debug.Log($"[CollectionGoalDisplay] Creating {levelConfig.CollectionGoals.Length} goal items");
            
            for (int i = 0; i < levelConfig.CollectionGoals.Length; i++)
            {
                var goal = levelConfig.CollectionGoals[i];
                if (goal == null)
                {
                    if (showDebugLog)
                        Debug.LogWarning($"[CollectionGoalDisplay] Goal at index {i} is null");
                    continue;
                }
                
                if (string.IsNullOrEmpty(goal.BlockTypeId))
                {
                    if (showDebugLog)
                        Debug.LogWarning($"[CollectionGoalDisplay] Goal at index {i} has empty BlockTypeId");
                    continue;
                }
                
                if (showDebugLog)
                    Debug.Log($"[CollectionGoalDisplay] Creating goal item: {goal.BlockTypeId}, required: {goal.RequiredCount}");
                
                CreateGoalItem(goal.BlockTypeId, goal.RequiredCount, goalItems.Count);
            }

            // Match the original client layout: center the active goal items around
            // the GoalsBG container instead of accumulating a one-sided offset.
            ApplyGoalItemLayout();
            
            if (showDebugLog)
                Debug.Log($"[CollectionGoalDisplay] Created {goalItems.Count} goal items");
        }
        
        /// <summary>
        /// 创建单个目标项UI
        /// </summary>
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
            
            // 使用索引作为 key，避免重复 BlockTypeId 的问题
            string key = $"{blockTypeId}_{index}";
            if (goalItems.ContainsKey(key))
            {
                if (showDebugLog)
                    Debug.LogWarning($"[CollectionGoalDisplay] Goal item with key {key} already exists");
                return;
            }
            
            GameObject itemObj = Instantiate(goalItemPrefab, goalsContainer);
            itemObj.name = $"GoalItem_{blockTypeId}";
            itemObj.SetActive(true);
            
            // 设置 Canvas 的 sorting order
            Canvas itemCanvas = itemObj.GetComponent<Canvas>();
            if (itemCanvas == null)
            {
                itemCanvas = itemObj.AddComponent<Canvas>();
            }
            itemCanvas.overrideSorting = true;
            itemCanvas.sortingOrder = sortingOrder;
            
            // 确保有 GraphicRaycaster（如果需要交互）
            if (itemObj.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            {
                itemObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }
            
            RectTransform rectTransform = itemObj.GetComponent<RectTransform>();
            
            // 查找 Icon 组件
            Image icon = itemObj.GetComponentInChildren<Image>();
            
            // 查找 Text 组件
            Text countText = itemObj.GetComponentInChildren<Text>();
            
            // 创建对钩图标（初始隐藏）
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
                
                // 设置大小与文本区域相近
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
            
            var item = new GoalItemUI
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
                OriginalScale = icon != null ? icon.transform.localScale : Vector3.one,
                RectTransform = rectTransform,
                OriginalAnchoredPosition = rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero,
                OriginalLocalPosition = itemObj.transform.localPosition
            };
            
            // 设置图标（优先使用目标配置中的自定义图片，否则使用方块类型的贴图）
            if (item.Icon != null)
            {
                Sprite targetSprite = null;
                
                // 获取当前目标的配置。特殊关卡桥接会把目标图标写入
                // GoalIconSprite/FlyIconSprite；必须优先使用这两个运行时字段，
                // 否则只在模板 BlockTypeCollection 中查找会得到空图标（白色方块）。
                if (levelConfig != null && levelConfig.CollectionGoals != null)
                {
                    foreach (var goal in levelConfig.CollectionGoals)
                    {
                        if (goal.BlockTypeId == blockTypeId)
                        {
                            targetSprite = goal.GetGoalIconSprite(blockTypeCollection);
                            break;
                        }
                    }
                }
                
                // 如果没有自定义图片，使用方块类型的贴图
                if (targetSprite == null && blockTypeCollection != null)
                {
                    var blockType = blockTypeCollection.GetType(blockTypeId);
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
                Debug.Log($"[CollectionGoalDisplay] Created goal item: {key}, Icon: {icon != null}, Text: {countText != null}");
        }

        private void ApplyGoalItemLayout()
        {
            int activeCount = 0;
            foreach (var item in orderedGoalItems)
            {
                if (item?.Root != null && item.Root.activeSelf)
                    activeCount++;
            }

            if (activeCount <= 0)
                return;

            int activeIndex = 0;
            float centerOffset = (activeCount - 1) * 0.5f;
            foreach (var item in orderedGoalItems)
            {
                if (item?.Root == null || !item.Root.activeSelf)
                    continue;

                float centeredIndex = activeIndex - centerOffset;
                if (item.RectTransform != null)
                {
                    Vector2 offset = layoutDirection == LayoutDirection.Horizontal
                        ? new Vector2(centeredIndex * itemSpacing, 0f)
                        : new Vector2(0f, -centeredIndex * itemSpacing);
                    item.RectTransform.anchoredPosition = item.OriginalAnchoredPosition + offset + layoutOffset;
                }
                else
                {
                    Vector3 offset = layoutDirection == LayoutDirection.Horizontal
                        ? new Vector3(centeredIndex * itemSpacing, 0f, 0f)
                        : new Vector3(0f, -centeredIndex * itemSpacing, 0f);
                    item.Root.transform.localPosition = item.OriginalLocalPosition
                        + offset + new Vector3(layoutOffset.x, layoutOffset.y, 0f);
                }

                activeIndex++;
            }
        }
        
        /// <summary>
        /// 更新目标项显示
        /// </summary>
        private void UpdateGoalItemDisplay(GoalItemUI item)
        {
            if (item == null) return;
            
            // 计算剩余数量
            int remaining = Mathf.Max(0, item.RequiredCount - item.CurrentCount);
            bool wasCompleted = item.IsCompleted;
            item.IsCompleted = remaining <= 0;
            
            // 完成状态：显示对钩，隐藏数字
            if (item.IsCompleted)
            {
                if (item.CountText != null)
                    item.CountText.gameObject.SetActive(false);
                
                if (item.CheckmarkImage != null)
                {
                    // 刚刚完成时播放动画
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
                // 未完成：显示数字，隐藏对钩
                if (item.CheckmarkImage != null)
                    item.CheckmarkImage.gameObject.SetActive(false);
                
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
            
            // 处理完成后隐藏
            if (hideCompletedGoals && item.Root != null)
            {
                item.Root.SetActive(!item.IsCompleted);
            }
        }
        
        /// <summary>
        /// 播放对钩出现动画
        /// </summary>
        private void PlayCheckmarkAnimation(GoalItemUI item)
        {
            if (item?.CheckmarkImage == null) return;

            bool completesAllGoals = IsAllCompleted() && !hideCompletedGoals;
            if (completesAllGoals)
            {
                finalTickShowPlaying = true;
            }
            
            var checkmark = item.CheckmarkImage;
            checkmark.gameObject.SetActive(true);
            
            // 初始状态：缩放为0，透明
            checkmark.transform.localScale = Vector3.zero;
            var color = checkmark.color;
            color.a = 0f;
            checkmark.color = color;
            
            // 动画序列：弹出 + 淡入
            var seq = DOTween.Sequence();
            seq.Append(checkmark.transform.DOScale(checkmarkScalePeak, checkmarkAnimDuration * 0.5f).SetEase(Ease.OutBack));
            seq.Join(checkmark.DOFade(1f, checkmarkAnimDuration * 0.3f));
            seq.Append(checkmark.transform.DOScale(1f, checkmarkAnimDuration * 0.5f).SetEase(Ease.OutBounce));
            seq.OnComplete(() =>
            {
                if (!completesAllGoals)
                {
                    return;
                }

                finalTickShowPlaying = false;
                System.Action callbacks = finalTickShowCompleted;
                finalTickShowCompleted = null;
                callbacks?.Invoke();
            });
        }
        
        /// <summary>
        /// 处理进度变化事件
        /// </summary>
        private void OnProgressChanged(CollectionProgressChangedEvent e)
        {
            if (string.IsNullOrEmpty(e.BlockTypeId)) return;
            
            // 延迟更新模式下，不立即更新显示，等待飞行动画完成后调用 UpdateGoalProgress
            if (delayedUpdateMode) return;
            
            // 立即更新模式
            UpdateGoalProgressInternal(e.BlockTypeId, e.CurrentCount, e.RequiredCount);
        }
        
        /// <summary>
        /// 内部更新进度显示
        /// </summary>
        private void UpdateGoalProgressInternal(string blockTypeId, int currentCount, int requiredCount)
        {
            foreach (var kvp in goalItems)
            {
                if (kvp.Value.BlockTypeId == blockTypeId)
                {
                    kvp.Value.CurrentCount = currentCount;
                    kvp.Value.RequiredCount = requiredCount;
                    UpdateGoalItemDisplay(kvp.Value);
                }
            }
        }
        
        /// <summary>
        /// 手动更新目标进度（供飞行动画完成后调用）
        /// </summary>
        public void UpdateGoalProgress(string blockTypeId)
        {
            // 从 CollectionTracker 获取最新进度
            var session = SceneInitializer.Instance?.Session;
            if (session?.CollectionTracker == null) return;
            
            var (current, required) = session.CollectionTracker.GetProgress(blockTypeId);
            UpdateGoalProgressInternal(blockTypeId, current, required);
        }
        
        /// <summary>
        /// 是否启用延迟更新模式
        /// </summary>
        public bool DelayedUpdateMode => delayedUpdateMode;
        
        /// <summary>
        /// 处理游戏状态变化
        /// </summary>
        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            // 游戏重新开始时重置显示
            if (e.NewState == GameState.Playing && e.OldState != GameState.Paused)
            {
                ResetDisplay();
            }
        }
        
        /// <summary>
        /// 重置显示
        /// </summary>
        public void ResetDisplay()
        {
            foreach (var item in goalItems.Values)
            {
                item.CurrentCount = 0;
                item.IsCompleted = false;
                
                // 重置对钩和数字显示状态
                if (item.CheckmarkImage != null)
                    item.CheckmarkImage.gameObject.SetActive(false);
                if (item.CountText != null)
                    item.CountText.gameObject.SetActive(true);
                    
                UpdateGoalItemDisplay(item);
            }
        }
        
        /// <summary>
        /// 清除所有目标项
        /// </summary>
        private void ClearGoalItems()
        {
            foreach (var item in goalItems.Values)
            {
                if (item.Root != null)
                    Destroy(item.Root);
            }
            goalItems.Clear();
            orderedGoalItems.Clear();
        }
        
        /// <summary>
        /// 获取指定目标的剩余数量
        /// </summary>
        public int GetRemainingCount(string blockTypeId)
        {
            foreach (var item in goalItems.Values)
            {
                if (item.BlockTypeId == blockTypeId)
                    return Mathf.Max(0, item.RequiredCount - item.CurrentCount);
            }
            return 0;
        }
        
        /// <summary>
        /// 获取所有目标的总剩余数量
        /// </summary>
        public int GetTotalRemainingCount()
        {
            int total = 0;
            foreach (var item in goalItems.Values)
            {
                total += Mathf.Max(0, item.RequiredCount - item.CurrentCount);
            }
            return total;
        }
        
        /// <summary>
        /// 检查是否所有目标都已完成
        /// </summary>
        public void RunAfterFinalTickShow(System.Action callback)
        {
            if (callback == null)
            {
                return;
            }

            if (!finalTickShowPlaying)
            {
                callback();
                return;
            }

            finalTickShowCompleted += callback;
        }

        public bool IsAllCompleted()
        {
            foreach (var item in goalItems.Values)
            {
                if (!item.IsCompleted) return false;
            }
            return goalItems.Count > 0;
        }
        
        /// <summary>
        /// 获取指定方块类型的目标图标世界位置
        /// </summary>
        public Vector3 GetGoalIconWorldPosition(string blockTypeId)
        {
            foreach (var item in goalItems.Values)
            {
                if (item.BlockTypeId == blockTypeId && item.Icon != null)
                {
                    return item.Icon.transform.position;
                }
            }
            return Vector3.zero;
        }
        
        /// <summary>
        /// 检查指定方块类型是否是收集目标
        /// </summary>
        public bool IsCollectionTarget(string blockTypeId)
        {
            foreach (var item in goalItems.Values)
            {
                if (item.BlockTypeId == blockTypeId)
                    return true;
            }
            return false;
        }
        
        /// <summary>
        /// 播放目标图标的到达动画（方块飞入时调用）
        /// 支持多个方块同时飞入，会叠加弹跳效果
        /// </summary>
        public void PlayArriveAnimation(string blockTypeId)
        {
            foreach (var item in goalItems.Values)
            {
                if (item.BlockTypeId == blockTypeId && item.Icon != null)
                {
                    PlayItemBounce(item);
                    break;
                }
            }
        }
        
        /// <summary>
        /// 播放单个目标项的弹跳动画
        /// </summary>
        private void PlayItemBounce(GoalItemUI item)
        {
            if (item?.Icon == null) return;
            
            Transform iconTransform = item.Icon.transform;
            
            // 如果有正在播放的弹跳动画，先停止并重置
            if (item.CurrentBounceTween != null && item.CurrentBounceTween.IsActive())
            {
                item.CurrentBounceTween.Kill();
            }
            
            // 从当前缩放开始（可能已经在弹跳中），叠加新的弹跳
            Vector3 currentScale = iconTransform.localScale;
            Vector3 targetScale = item.OriginalScale * bounceScale;
            
            // 如果当前缩放已经大于目标，使用当前缩放作为峰值
            if (currentScale.x > targetScale.x)
            {
                targetScale = currentScale * 1.1f;
            }
            
            // 创建弹跳序列：放大 -> 恢复原始大小
            var seq = DOTween.Sequence();
            seq.Append(iconTransform.DOScale(targetScale, bounceDuration * 0.4f).SetEase(Ease.OutQuad));
            seq.Append(iconTransform.DOScale(item.OriginalScale, bounceDuration * 0.6f).SetEase(Ease.OutBounce));
            
            item.CurrentBounceTween = seq;
            
            // 播放到达特效
            PlayArriveEffect(iconTransform.position);
        }
        
        /// <summary>
        /// 播放到达特效（帧动画）
        /// </summary>
        private void PlayArriveEffect(Vector3 position)
        {
            if (arriveEffectPrefab == null) return;
            
            // 检查是否超过最大数量，如果超过则复用最早的
            if (activeEffects.Count >= maxEffectCount)
            {
                // 复用最早的特效
                var oldest = activeEffects[0];
                activeEffects.RemoveAt(0);
                
                if (oldest != null)
                {
                    oldest.transform.position = position;
                    oldest.SetActive(true);
                    
                    // 重新播放动画
                    var animator = oldest.GetComponent<Animator>();
                    if (animator != null)
                    {
                        animator.Play(0, 0, 0f);
                    }
                    
                    activeEffects.Add(oldest);
                    
                    // 重新计时销毁
                    StartCoroutine(ReturnEffectToPool(oldest, effectDuration));
                    return;
                }
            }
            
            // 从对象池获取或创建新的
            GameObject effect;
            if (effectPool.Count > 0)
            {
                effect = effectPool.Dequeue();
                effect.transform.position = position;
                effect.SetActive(true);
                
                // 重新播放动画
                var animator = effect.GetComponent<Animator>();
                if (animator != null)
                {
                    animator.Play(0, 0, 0f);
                }
            }
            else
            {
                effect = Instantiate(arriveEffectPrefab, position, Quaternion.identity, transform);
            }
            
            activeEffects.Add(effect);
            StartCoroutine(ReturnEffectToPool(effect, effectDuration));
        }
        
        /// <summary>
        /// 延迟回收特效到对象池
        /// </summary>
        private System.Collections.IEnumerator ReturnEffectToPool(GameObject effect, float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (effect != null)
            {
                activeEffects.Remove(effect);
                effect.SetActive(false);
                effectPool.Enqueue(effect);
            }
        }
        
        /// <summary>
        /// 获取实例（供 FeedbackPlayer 使用）
        /// </summary>
        public static CollectionGoalDisplay Instance { get; private set; }
        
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
