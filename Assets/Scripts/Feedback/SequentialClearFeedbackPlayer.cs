using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using BlockPuzzle.Views;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 顺序消除特效播放器 - 行列消除时逐个方块播放消失动画
    /// 列：从上到下
    /// 行：从左到右
    /// 每行/列之间有延迟
    /// 
    /// 工作原理：
    /// 1. 监听 BlockDestroyedEvent 收集方块信息（在数据清除前）
    /// 2. 监听 LinesClearedEvent 触发动画播放
    /// 
    /// Luna/WebGL 优化：
    /// - 限制同时播放的动画数量
    /// - 使用批量动画处理减少 Tween 创建
    /// - 优化协程数量
    /// </summary>
    public class SequentialClearFeedbackPlayer : MonoBehaviour
    {
        [Header("触发设置")]
        [SerializeField] private float delay = 0f;
        
        [Header("消除延迟设置")]
        [Tooltip("每个方块消除之间的延迟（秒）")]
        [SerializeField] private float removeInterval = 0.05f;
        
        [Tooltip("每行/列之间的延迟（秒）")]
        [SerializeField] private float lineDelay = 0.1f;
        
        [Header("消除动画设置")]
        [Tooltip("单个方块消除动画时长（秒）")]
        [SerializeField] private float clearDuration = 0.15f;
        
        [Tooltip("消除时的缩放值")]
        [SerializeField] private float clearScale = 0f;
        
        [Tooltip("缩放动画曲线")]
        [SerializeField] private Ease scaleEase = Ease.InBack;
        
        [Header("淡出动画")]
        [Tooltip("是否启用淡出")]
        [SerializeField] private bool enableFade = true;
        
        [Tooltip("淡出动画曲线")]
        [SerializeField] private Ease fadeEase = Ease.InQuad;
        
        [Header("特效")]
        [Tooltip("方块消除时的特效预制体")]
        [SerializeField] private GameObject clearEffectPrefab;
        
        [Tooltip("特效持续时间")]
        [SerializeField] private float effectDuration = 0.5f;
        
        [Header("Luna/WebGL 性能优化")]
        [Tooltip("最大同时播放的动画数量（0=不限制）")]
        [SerializeField] private int maxConcurrentAnimations = 0;
        
        [Tooltip("是否启用简化模式（大量方块时自动启用）")]
        [SerializeField] private bool enableSimplifiedMode = true;
        
        [Tooltip("触发简化模式的方块数量阈值")]
        [SerializeField] private int simplifiedModeThreshold = 80;
        
        // 保存的方块信息（在数据清除前收集）
        private struct BlockInfo
        {
            public Vector2Int Position;
            public Block Block;
            public BlockTypeData BlockType;
            public Chessboard Chessboard;
            public SpriteRenderer SnapshotRenderer;
        }
        
        // 缓存的方块信息（按棋盘分组）
        private Dictionary<Chessboard, List<BlockInfo>> pendingBlocks = new Dictionary<Chessboard, List<BlockInfo>>();
        
        // 对象池
        private Queue<GameObject> effectPool = new Queue<GameObject>();
        
        // 活动的动画（使用固定大小列表避免频繁扩容）
        private List<Tween> activeTweens = new List<Tween>(32);
        
        // 记录正在进行的消除协程数量
        private int activeRemoveCoroutines = 0;
        
        // 当前活动动画计数
        private int currentAnimationCount = 0;
        
        // 事件总线引用
        private IEventBus eventBus;
        
        // 缓存的 WaitForSeconds 对象，避免每次协程都创建新的
        private WaitForSeconds cachedRemoveIntervalWait;
        private WaitForSeconds cachedLineDelayWait;
        private WaitForSeconds cachedDelayWait;
        
        private bool isInitialized = false;
        private bool isSubscriptionPending = false;
        
        private void Start()
        {
            // 初始化缓存的 WaitForSeconds 对象
            InitializeCachedWaits();
            
            // 尝试订阅事件
            TrySubscribeToEvents();
            
            // 如果订阅失败，启动延迟订阅协程
            if (!isInitialized)
            {
                isSubscriptionPending = true;
                StartCoroutine(DelayedSubscription());
            }
        }
        
        private void OnEnable()
        {
            // 如果 Start 时没订阅成功，在 OnEnable 时再试一次
            if (!isInitialized)
            {
                TrySubscribeToEvents();
            }
        }
        
        /// <summary>
        /// 延迟订阅协程 - 等待 SceneInitializer 初始化完成
        /// </summary>
        private System.Collections.IEnumerator DelayedSubscription()
        {
            // 最多等待 10 帧
            int maxFrames = 10;
            int frame = 0;
            
            while (!isInitialized && frame < maxFrames)
            {
                yield return null;
                frame++;
                TrySubscribeToEvents();
            }
            
            isSubscriptionPending = false;
            
            if (!isInitialized)
            {
                Debug.LogWarning("[SequentialClearFeedbackPlayer] 无法订阅事件：SceneInitializer 或 EventBus 未初始化");
            }
            else
            {
                Debug.Log("[SequentialClearFeedbackPlayer] 延迟订阅成功");
            }
        }
        
        /// <summary>
        /// 尝试订阅事件
        /// </summary>
        private void TrySubscribeToEvents()
        {
            if (isInitialized) return;  // 已经订阅过了
            
            // 从 SceneInitializer 获取 EventBus
            if (SceneInitializer.Instance != null && SceneInitializer.Instance.EventBus != null)
            {
                eventBus = SceneInitializer.Instance.EventBus;
                SubscribeToEvents();
                isInitialized = true;
                Debug.Log("[SequentialClearFeedbackPlayer] 事件订阅成功");
            }
        }
        
        /// <summary>
        /// 初始化缓存的等待对象
        /// </summary>
        private void InitializeCachedWaits()
        {
            if (removeInterval > 0)
                cachedRemoveIntervalWait = new WaitForSeconds(removeInterval);
            if (lineDelay > 0)
                cachedLineDelayWait = new WaitForSeconds(lineDelay);
            if (delay > 0)
                cachedDelayWait = new WaitForSeconds(delay);
        }
        
        private void SubscribeToEvents()
        {
            if (eventBus == null) return;
            
            // 监听方块销毁事件（在数据清除前触发）
            eventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyed);
            
            // 监听行列消除事件（在数据清除后触发）
            eventBus.Subscribe<LinesClearedEvent>(OnLinesCleared);
        }
        
        private void UnsubscribeFromEvents()
        {
            if (eventBus == null) return;
            
            eventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyed);
            eventBus.Unsubscribe<LinesClearedEvent>(OnLinesCleared);
        }
        
        /// <summary>
        /// 方块销毁事件处理 - 收集方块信息
        /// </summary>
        private void OnBlockDestroyed(BlockDestroyedEvent e)
        {
            if (e == null || e.Chessboard == null) return;
            if (!e.Block.IsValid || e.Block.Type == null) return;
            
            // 添加到待处理列表
            if (!pendingBlocks.ContainsKey(e.Chessboard))
            {
                pendingBlocks[e.Chessboard] = new List<BlockInfo>();
            }
            
            pendingBlocks[e.Chessboard].Add(new BlockInfo
            {
                Position = e.Position,
                Block = e.Block,
                BlockType = e.Block.Type,
                Chessboard = e.Chessboard,
                SnapshotRenderer = CreateBlockSnapshot(e.Chessboard, e.Position)
            });
            
            Debug.Log($"[SequentialClearFeedbackPlayer] OnBlockDestroyed: 收集方块 {e.Position}, 当前总数={pendingBlocks[e.Chessboard].Count}");
        }
        
        /// <summary>
        /// 行列消除事件处理 - 播放动画
        /// </summary>
        private void OnLinesCleared(LinesClearedEvent e)
        {
            if (e == null || e.Chessboard == null) return;
            
            var clearedRows = e.ClearedRows;
            var clearedColumns = e.ClearedColumns;
            
            if ((clearedRows == null || clearedRows.Count == 0) && 
                (clearedColumns == null || clearedColumns.Count == 0))
            {
                DestroyPendingSnapshots(e.Chessboard);
                pendingBlocks[e.Chessboard]?.Clear();
                Debug.Log("[SequentialClearFeedbackPlayer] OnLinesCleared: 没有消除的行列");
                return;
            }
            
            Debug.Log($"[SequentialClearFeedbackPlayer] OnLinesCleared: 行={clearedRows?.Count ?? 0}, 列={clearedColumns?.Count ?? 0}");
            
            // 获取该棋盘的待处理方块
            if (!pendingBlocks.TryGetValue(e.Chessboard, out var blocks) || blocks.Count == 0)
            {
                Debug.LogWarning("[SequentialClearFeedbackPlayer] OnLinesCleared: pendingBlocks 为空，可能 BlockDestroyedEvent 未被处理");
                return;
            }
            
            Debug.Log($"[SequentialClearFeedbackPlayer] OnLinesCleared: 待处理方块数={blocks.Count}");
            
            // 获取 GridView
            GridView gridView = null;
            if (SceneInitializer.Instance != null)
            {
                foreach (var gv in SceneInitializer.Instance.GridViews)
                {
                    if (gv.Chessboard == e.Chessboard)
                    {
                        gridView = gv;
                        break;
                    }
                }
            }
            
            if (gridView == null)
            {
                Debug.LogWarning("[SequentialClearFeedbackPlayer] OnLinesCleared: 找不到 GridView");
                DestroyPendingSnapshots(e.Chessboard);
                pendingBlocks[e.Chessboard].Clear();
                return;
            }
            
            // 转换为字典便于查找
            var blockDict = new Dictionary<Vector2Int, BlockInfo>();
            foreach (var block in blocks)
            {
                blockDict[block.Position] = block;
            }
            
            // 清除待处理列表
            pendingBlocks[e.Chessboard].Clear();
            
            // 启动动画协程
            if (delay > 0)
            {
                StartCoroutine(PlayDelayed(gridView, clearedRows, clearedColumns, blockDict));
            }
            else
            {
                StartCoroutine(RemoveSequentially(gridView, clearedRows, clearedColumns, blockDict));
            }
        }
        
        private IEnumerator PlayDelayed(GridView gridView, List<int> clearedRows, List<int> clearedColumns, 
            Dictionary<Vector2Int, BlockInfo> blockDict)
        {
            if (cachedDelayWait != null)
                yield return cachedDelayWait;
            else if (delay > 0)
                yield return new WaitForSeconds(delay);
            StartCoroutine(RemoveSequentially(gridView, clearedRows, clearedColumns, blockDict));
        }
        
        /// <summary>
        /// 逐个消除方块的协程 - 保持多行/列并行消除
        /// </summary>
        private IEnumerator RemoveSequentially(GridView gridView, List<int> clearedRows, List<int> clearedColumns,
            Dictionary<Vector2Int, BlockInfo> blockDict)
        {
            if (gridView == null || gridView.Chessboard == null) yield break;
            
            int width = gridView.Chessboard.Config.Width;
            int height = gridView.Chessboard.Config.Height;
            
            // 记录已处理的坐标（避免重复）
            HashSet<Vector2Int> processed = new HashSet<Vector2Int>();
            
            // 检查是否需要使用简化模式
            int totalBlocks = blockDict.Count;
            bool useSimplifiedMode = enableSimplifiedMode && totalBlocks >= simplifiedModeThreshold;
            
            if (useSimplifiedMode)
            {
                // 简化模式：批量处理所有方块，减少动画数量
                yield return StartCoroutine(RemoveAllSimplified(gridView, blockDict));
                yield break;
            }
            
            activeRemoveCoroutines = 0;
            
            // 启动列消除协程（从上到下）- 并行启动所有列
            if (clearedColumns != null && clearedColumns.Count > 0)
            {
                List<int> sortedColumns = new List<int>(clearedColumns);
                sortedColumns.Sort();
                
                for (int i = 0; i < sortedColumns.Count; i++)
                {
                    int col = sortedColumns[i];
                    float colDelay = i * lineDelay;
                    StartCoroutine(RemoveColumnSequentially(gridView, col, height, blockDict, processed, colDelay));
                    activeRemoveCoroutines++;
                }
            }
            
            // 启动行消除协程（从左到右）- 并行启动所有行
            if (clearedRows != null && clearedRows.Count > 0)
            {
                List<int> sortedRows = new List<int>(clearedRows);
                sortedRows.Sort();
                
                int columnCount = clearedColumns?.Count ?? 0;
                for (int i = 0; i < sortedRows.Count; i++)
                {
                    int row = sortedRows[i];
                    float rowDelay = (columnCount + i) * lineDelay;
                    StartCoroutine(RemoveRowSequentially(gridView, row, width, blockDict, processed, rowDelay));
                    activeRemoveCoroutines++;
                }
            }
            
            // 等待所有消除协程完成
            while (activeRemoveCoroutines > 0)
            {
                yield return null;
            }
        }
        
        /// <summary>
        /// 简化模式：批量处理所有方块
        /// </summary>
        private IEnumerator RemoveAllSimplified(GridView gridView, Dictionary<Vector2Int, BlockInfo> blockDict)
        {
            // 等待一帧确保在 UpdateDirtyCells 之后执行
            yield return null;
            
            int processedCount = 0;
            int batchSize = Mathf.Max(5, maxConcurrentAnimations / 2);
            
            foreach (var kvp in blockDict)
            {
                var coord = kvp.Key;
                var blockInfo = kvp.Value;
                
                PlayBlockClearAtWaveArrival(gridView, blockInfo, simplified: true);
                processedCount++;

                // 每处理一批方块后等待一帧，避免卡顿
                if (processedCount % batchSize == 0)
                {
                    yield return null;
                }
            }
        }
        
        /// <summary>
        /// 单列逐个消除协程（从上到下）
        /// </summary>
        private IEnumerator RemoveColumnSequentially(GridView gridView, int col, int height, 
            Dictionary<Vector2Int, BlockInfo> blockDict, 
            HashSet<Vector2Int> processed, float initialDelay)
        {
            // 等待一帧确保在 UpdateDirtyCells 之后执行
            yield return null;
            
            if (initialDelay > 0)
            {
                yield return new WaitForSeconds(initialDelay);
            }
            
            // 从上到下（height-1 到 0）
            for (int row = height - 1; row >= 0; row--)
            {
                Vector2Int coord = new Vector2Int(col, row);
                
                // 跳过已处理的
                if (processed.Contains(coord)) continue;
                
                if (blockDict.TryGetValue(coord, out var blockInfo))
                {
                    processed.Add(coord);
                    
                    // 检查动画数量限制（放宽限制，设为0时不限制）
                    if (maxConcurrentAnimations > 0)
                    {
                        while (currentAnimationCount >= maxConcurrentAnimations)
                        {
                            yield return null;
                        }
                    }
                    
                    PlayBlockClearAtWaveArrival(gridView, blockInfo, simplified: false);
                    
                    if (cachedRemoveIntervalWait != null)
                        yield return cachedRemoveIntervalWait;
                    else if (removeInterval > 0)
                        yield return new WaitForSeconds(removeInterval);
                }
            }
            
            activeRemoveCoroutines--;
        }
        
        /// <summary>
        /// 单行逐个消除协程（从左到右）
        /// </summary>
        private IEnumerator RemoveRowSequentially(GridView gridView, int row, int width, 
            Dictionary<Vector2Int, BlockInfo> blockDict, 
            HashSet<Vector2Int> processed, float initialDelay)
        {
            // 等待一帧确保在 UpdateDirtyCells 之后执行
            yield return null;
            
            if (initialDelay > 0)
            {
                yield return new WaitForSeconds(initialDelay);
            }
            
            // 从左到右（0 到 width-1）
            for (int col = 0; col < width; col++)
            {
                Vector2Int coord = new Vector2Int(col, row);
                
                // 跳过已处理的
                if (processed.Contains(coord)) continue;
                
                if (blockDict.TryGetValue(coord, out var blockInfo))
                {
                    processed.Add(coord);
                    
                    // 检查动画数量限制（放宽限制，设为0时不限制）
                    if (maxConcurrentAnimations > 0)
                    {
                        while (currentAnimationCount >= maxConcurrentAnimations)
                        {
                            yield return null;
                        }
                    }
                    
                    PlayBlockClearAtWaveArrival(gridView, blockInfo, simplified: false);
                    
                    if (cachedRemoveIntervalWait != null)
                        yield return cachedRemoveIntervalWait;
                    else if (removeInterval > 0)
                        yield return new WaitForSeconds(removeInterval);
                }
            }
            
            activeRemoveCoroutines--;
        }
        
        /// <summary>
        /// 与原客户端一致：消除波到达某个格子的同一时刻，先把该格子的
        /// 快照交给机制层（例如窗帘收集飞行动画），只有机制层没有接管
        /// 时才播放普通方块消除动画。
        /// </summary>
        private void PlayBlockClearAtWaveArrival(GridView gridView, BlockInfo blockInfo, bool simplified)
        {
            var reachedEvent = new BlockClearVisualReachedEvent(
                blockInfo.Block,
                blockInfo.Chessboard,
                blockInfo.Position);
            eventBus?.Publish(reachedEvent);

            if (reachedEvent.SnapshotClaimed)
            {
                if (blockInfo.SnapshotRenderer != null)
                {
                    ConsumeSnapshotAtWaveArrival(blockInfo.SnapshotRenderer);
                }
                else
                {
                    gridView?.GetCellView(blockInfo.Position)?.SetBlockVisualVisible(false);
                }
                return;
            }

            if (blockInfo.SnapshotRenderer != null)
            {
                Destroy(blockInfo.SnapshotRenderer.gameObject);
                blockInfo.SnapshotRenderer = null;
            }

            CellView cellView = gridView != null ? gridView.GetCellView(blockInfo.Position) : null;
            if (cellView == null)
            {
                return;
            }

            if (simplified)
            {
                PlayBlockClearAnimationSimplified(cellView, blockInfo.BlockType);
            }
            else
            {
                PlayBlockClearAnimation(cellView, blockInfo.BlockType);
            }
        }

        private SpriteRenderer CreateBlockSnapshot(Chessboard chessboard, Vector2Int position)
        {
            GridView gridView = FindGridView(chessboard);
            CellView cellView = gridView != null ? gridView.GetCellView(position) : null;
            SpriteRenderer source = cellView != null ? cellView.GetBlockRenderer() : null;
            if (source == null || !source.enabled || source.sprite == null)
            {
                return null;
            }

            GameObject snapshotObject = new GameObject($"ClearSnapshot_{position.x}_{position.y}");
            snapshotObject.transform.SetParent(source.transform.parent, false);
            snapshotObject.transform.localPosition = source.transform.localPosition;
            snapshotObject.transform.localRotation = source.transform.localRotation;
            snapshotObject.transform.localScale = source.transform.localScale;

            SpriteRenderer snapshot = snapshotObject.AddComponent<SpriteRenderer>();
            snapshot.sprite = source.sprite;
            snapshot.color = source.color;
            snapshot.sharedMaterial = source.sharedMaterial;
            snapshot.sortingLayerID = source.sortingLayerID;
            snapshot.sortingOrder = GameplaySortingOrders.DestroyEffect;
            snapshot.flipX = source.flipX;
            snapshot.flipY = source.flipY;
            snapshot.drawMode = source.drawMode;
            snapshot.size = source.size;
            snapshot.maskInteraction = source.maskInteraction;
            return snapshot;
        }

        private void DestroyPendingSnapshots(Chessboard chessboard)
        {
            if (chessboard == null || !pendingBlocks.TryGetValue(chessboard, out List<BlockInfo> blocks))
            {
                return;
            }

            for (int i = 0; i < blocks.Count; i++)
            {
                SpriteRenderer snapshot = blocks[i].SnapshotRenderer;
                if (snapshot != null)
                {
                    Destroy(snapshot.gameObject);
                }
            }
        }

        private GridView FindGridView(Chessboard chessboard)
        {
            if (chessboard == null || SceneInitializer.Instance == null)
            {
                return null;
            }

            if (SceneInitializer.Instance.GridViews == null)
            {
                return null;
            }

            foreach (GridView gridView in SceneInitializer.Instance.GridViews)
            {
                if (gridView != null && gridView.Chessboard == chessboard)
                {
                    return gridView;
                }
            }

            return null;
        }

        private void ConsumeSnapshotAtWaveArrival(SpriteRenderer renderer)
        {
            if (renderer == null)
            {
                return;
            }

            if (clearEffectPrefab != null)
            {
                SpawnClearEffect(renderer.transform.position);
            }

            Destroy(renderer.gameObject);
        }

        /// <summary>
        /// 播放单个方块的消除动画
        /// </summary>
        private void PlayBlockClearAnimation(CellView cellView, BlockTypeData blockType)
        {
            if (cellView == null || blockType == null) return;
            
            var renderer = cellView.GetBlockRenderer();
            if (renderer == null) return;
            
            currentAnimationCount++;
            
            Transform target = renderer.transform;
            Vector3 originalScale = target.localScale;
            
            // 恢复方块的视觉状态
            if (blockType.Sprite != null)
            {
                renderer.sprite = blockType.Sprite;
                renderer.color = Color.white;
            }
            else
            {
                renderer.color = blockType.Color;
            }
            renderer.enabled = true;
            
            Color originalColor = renderer.color;
            
            // 播放特效
            if (clearEffectPrefab != null)
            {
                SpawnClearEffect(target.position);
            }
            
            // 创建动画序列
            var seq = DOTween.Sequence();
            
            // 缩放动画
            seq.Append(target.DOScale(originalScale * clearScale, clearDuration).SetEase(scaleEase));
            
            // 淡出动画（并行）
            if (enableFade)
            {
                seq.Join(renderer.DOFade(0f, clearDuration).SetEase(fadeEase));
            }
            
            // 动画完成后禁用渲染器并恢复状态
            seq.OnComplete(() =>
            {
                renderer.enabled = false;
                target.localScale = originalScale;
                renderer.color = originalColor;
                currentAnimationCount--;
            });
            
            activeTweens.Add(seq);
        }
        
        /// <summary>
        /// 简化版消除动画（用于大量方块时）
        /// </summary>
        private void PlayBlockClearAnimationSimplified(CellView cellView, BlockTypeData blockType)
        {
            if (cellView == null || blockType == null) return;
            
            var renderer = cellView.GetBlockRenderer();
            if (renderer == null) return;
            
            // 恢复方块的视觉状态
            if (blockType.Sprite != null)
            {
                renderer.sprite = blockType.Sprite;
                renderer.color = Color.white;
            }
            else
            {
                renderer.color = blockType.Color;
            }
            renderer.enabled = true;
            
            Transform target = renderer.transform;
            Vector3 originalScale = target.localScale;
            Color originalColor = renderer.color;
            
            // 简化动画：只做快速淡出，不做缩放
            var tween = renderer.DOFade(0f, clearDuration * 0.5f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    renderer.enabled = false;
                    target.localScale = originalScale;
                    renderer.color = originalColor;
                });
            
            activeTweens.Add(tween);
        }
        
        private void SpawnClearEffect(Vector3 position)
        {
            if (clearEffectPrefab == null) return;
            
            var effect = GetFromPool();
            if (effect == null) return;
            
            // 修复预制体偏移：设置正确的父节点、位置、旋转及本地缩放
            effect.transform.SetParent(transform, false);
            effect.transform.position = position;
            effect.transform.rotation = Quaternion.identity;
            effect.transform.localScale = Vector3.one;
            GameplaySortingOrders.ApplyToHierarchy(effect, GameplaySortingOrders.DestroyEffect);
            
            effect.SetActive(true);
            
            StartCoroutine(ReturnToPoolDelayed(effect, effectDuration));
        }
        
        private IEnumerator ReturnToPoolDelayed(GameObject obj, float delay)
        {
            yield return new WaitForSeconds(delay);
            ReturnToPool(obj);
        }
        
        #region 对象池
        
        private GameObject GetFromPool()
        {
            if (clearEffectPrefab == null) return null;
            
            if (effectPool.Count > 0)
            {
                var obj = effectPool.Dequeue();
                if (obj != null) return obj;
            }
            
            return Instantiate(clearEffectPrefab, transform);
        }
        
        private void ReturnToPool(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            effectPool.Enqueue(obj);
        }
        
        private void ClearPool()
        {
            while (effectPool.Count > 0)
            {
                var obj = effectPool.Dequeue();
                if (obj != null) Destroy(obj);
            }
        }
        
        #endregion
        
        public void StopAllAnimations()
        {
            foreach (var tween in activeTweens)
            {
                if (tween?.IsActive() == true) tween.Kill();
            }
            activeTweens.Clear();
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            StopAllAnimations();
            ClearPool();
        }
    }
}
