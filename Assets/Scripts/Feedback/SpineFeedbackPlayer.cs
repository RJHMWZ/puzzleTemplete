using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Spine.Unity;
using BlockPuzzle.Views;
using BlockPuzzle.Systems;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 方块类型到 Spine Skin 的映射
    /// </summary>
    [Serializable]
    public class BlockSkinMapping
    {
        public string BlockTypeId;
        
        [SpineSkin(dataField: "skeletonDataAsset", fallbackToTextField: true)]
        public string SkinName;
    }
    
    /// <summary>
    /// Spine 动画匹配模式
    /// </summary>
    public enum SpineSkinMatchMode
    {
        Unified,        // 统一使用同一种 Skin
        ByBlockType     // 根据方块类型匹配不同的 Skin
    }

    /// <summary>
    /// Spine 消除特效播放器 - 自动根据方块类型和方向播放 Spine 动画
    /// </summary>
    public class SpineFeedbackPlayer : FeedbackPlayer
    {
        [Header("方块类型过滤")]
        [Tooltip("方块类型过滤（为空表示不过滤）")]
        [SerializeField] private List<string> blockTypeFilter = new List<string>();

        [Header("Spine 特效配置")]
        [Tooltip("包含 SkeletonAnimation 组件的 Spine 预制体")]
        [SerializeField] private GameObject spinePrefab;
        [Tooltip("行特效的偏移量")]
        [SerializeField] private Vector3 rowOffset = Vector3.zero;
        [Tooltip("列特效的偏移量")]
        [SerializeField] private Vector3 columnOffset = Vector3.zero;

        [Header("Editor 辅助配置")]
        [Tooltip("放入与上述预制体对应的 SkeletonDataAsset，用于在下方 Inspector 面板中提供动画和 Skin 的下拉列表")]
        [SerializeField] private SkeletonDataAsset skeletonDataAsset;

        [Header("Skin 匹配规则")]
        [SerializeField] private SpineSkinMatchMode skinMatchMode = SpineSkinMatchMode.Unified;
        
        [Tooltip("统一使用的 Skin 名称（Unified 模式下生效）")]
        [SpineSkin(dataField: "skeletonDataAsset", fallbackToTextField: true)]
        [SerializeField] private string unifiedSkinName = "default";
        
        [Tooltip("方块类型到 Skin 的精确映射。支持填写 normal_图片名字，例如 normal_k1 -> hong；精确映射优先于自动分配。")]
        [SerializeField] private List<BlockSkinMapping> skinMappings = new List<BlockSkinMapping>();

        [Header("动画名称配置")]
        [Tooltip("横向消除时播放的动画名称")]
        [SpineAnimation(dataField: "skeletonDataAsset", fallbackToTextField: true)]
        [SerializeField] private string horizontalAnimName = "clear_horizontal";
        
        [Tooltip("竖向消除时播放的动画名称")]
        [SpineAnimation(dataField: "skeletonDataAsset", fallbackToTextField: true)]
        [SerializeField] private string verticalAnimName = "clear_vertical";

        [Header("逐个方块特效 (图案播放)")]
        [Tooltip("是否启用行/列消除时的逐个方块特效")]
        [SerializeField] private bool enableSequentialEffect = false;

        [Header("Collect模式")]
        [Tooltip("开启后，消除时以放置的方块为起点，向两端计算剩余方块数并播放 show_数量 动画")]
        [SerializeField] private bool enableCollectMode = false;

        [Tooltip("逐个生成的特效动画名称")]
        [SpineAnimation(dataField: "skeletonDataAsset", fallbackToTextField: true)]
        [SerializeField] private string sequentialAnimName = "pattern_anim";

        [Tooltip("依次生成的间隔时间(秒)")]
        [SerializeField] private float sequentialDelay = 0.05f;

        [Header("旋转设置")]
        [Tooltip("对于横向消除，如果预制体默认是竖向的，是否需要程序强制旋转90度？\n（注：Spine中若已分好横竖版动画，通常不勾选，保持 Quaternion.identity 即可）")]
        [SerializeField] private bool rotate90ForHorizontal = false;
        
        [Tooltip("对于竖向消除，是否需要程序强制旋转90度？")]
        [SerializeField] private bool rotate90ForVertical = false;

        [Header("缩放配置")]
        [SerializeField] private bool scaleWithCell = true;
        [SerializeField] private float baseScale = 1f;
        [SerializeField] private float baseCellSize = 50f;
        [SerializeField] private int baseLineCellCount = 8;
        [SerializeField] private bool stretchToLineLength = true;

        [Header("性能优化")]
        [Tooltip("最大同时播放的特效数量（0=不限制）")]
        [SerializeField] private int maxConcurrentEffects = 15;
        
        [Tooltip("对象池预热数量")]
        [SerializeField] private int poolWarmupCount = 10;

        // 对象池
        private Queue<GameObject> effectPool = new Queue<GameObject>();
        private int currentActiveEffects = 0;
        
        // 缓存的协程等待对象
        private Dictionary<float, WaitForSeconds> cachedWaits = new Dictionary<float, WaitForSeconds>();

        // Collect模式相关的缓存
        private Vector2Int lastPlacedGridPosition;
        private Shape lastPlacedShape;
        private IEventBus cachedEventBus;
        private readonly Dictionary<Chessboard, Dictionary<Vector2Int, Block>> pendingDestroyedBlocks =
            new Dictionary<Chessboard, Dictionary<Vector2Int, Block>>();

        private void Start()
        {
            if (spinePrefab != null && poolWarmupCount > 0)
            {
                WarmupPool(poolWarmupCount);
            }
            StartCoroutine(SubscribeToEventBus());
        }

        private IEnumerator SubscribeToEventBus()
        {
            yield return null; // 等待一帧以确保 SceneInitializer 已完成初始化
            if (SceneInitializer.Instance != null)
            {
                cachedEventBus = SceneInitializer.Instance.EventBus;
                if (cachedEventBus != null)
                {
                    cachedEventBus.Subscribe<ShapePlacedEvent>(OnShapePlacedLocally);
                    cachedEventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyedLocally);
                }
            }
        }

        private void OnShapePlacedLocally(ShapePlacedEvent e)
        {
            if (enableSequentialEffect)
            {
                // The next line clear belongs to the newly placed shape. Do
                // not let positions cached by the previous clear be reused.
                pendingDestroyedBlocks.Clear();
            }

            lastPlacedGridPosition = e.Position;
            lastPlacedShape = e.Shape;
        }

        private void OnBlockDestroyedLocally(BlockDestroyedEvent e)
        {
            if (!enableSequentialEffect
                || e == null
                || e.Chessboard == null
                || !e.Block.IsValid
                || e.Block.Type == null)
            {
                return;
            }

            if (!pendingDestroyedBlocks.TryGetValue(e.Chessboard, out Dictionary<Vector2Int, Block> blocks))
            {
                blocks = new Dictionary<Vector2Int, Block>();
                pendingDestroyedBlocks[e.Chessboard] = blocks;
            }

            blocks[e.Position] = e.Block;
        }

        private bool PublishBlockClearVisualReached(GridView gridView, Vector2Int position)
        {
            if (!enableSequentialEffect
                || cachedEventBus == null
                || gridView == null
                || gridView.Chessboard == null
                || !pendingDestroyedBlocks.TryGetValue(gridView.Chessboard, out Dictionary<Vector2Int, Block> blocks)
                || !blocks.TryGetValue(position, out Block block))
            {
                return false;
            }

            // A cell can be present in both a cleared row and column. Consume
            // the cached source exactly once so one block cannot damage a
            // matching curtain twice in the same clear.
            blocks.Remove(position);
            var reachedEvent = new BlockClearVisualReachedEvent(
                block,
                gridView.Chessboard,
                position);
            cachedEventBus.Publish(reachedEvent);
            return reachedEvent.SnapshotClaimed;
        }

        public override bool CanPlay(FeedbackContext context)
        {
            if (!base.CanPlay(context)) 
            {
                return false;
            }
            
            // 方块类型过滤
            if (blockTypeFilter != null && blockTypeFilter.Count > 0)
            {
                string blockTypeId = context.BlockTypeId;
                if (string.IsNullOrEmpty(blockTypeId) && !string.IsNullOrEmpty(context.SourceShapeMainBlockTypeId))
                {
                    blockTypeId = context.SourceShapeMainBlockTypeId;
                }

                // 如果是 LinesCleared 等全局消除事件，可能根本无法提供单一的 BlockTypeId
                // 此时如果是 Unified 模式且我们不强制要求匹配方块，或者有其他的降级逻辑，可以选择放行。
                // 但当前逻辑是：如果配置了过滤器（blockTypeFilter），就必须匹配成功才放行。
                if (!string.IsNullOrEmpty(blockTypeId))
                {
                    bool isDynamicExternalType = IsExtendedRuntimeType(blockTypeId);
                    if (!isDynamicExternalType && !blockTypeFilter.Contains(blockTypeId))
                    {
                        return false;
                    }
                }
                else
                {
                     // 【补丁】：如果触发事件是 LinesCleared 或 MatchCleared 这种全局事件，
                     // 且没有任何源方块类型被传递，但玩家配置了 Unified 模式，我们应该允许通过过滤（或视作例外放行）
                     // 否则配置了 Filter 的情况下，普通消除会永远触发不了特效。
                     if (skinMatchMode == SpineSkinMatchMode.Unified && 
                         (context.EventType == GameEventType.LinesCleared || context.EventType == GameEventType.MatchCleared))
                     {
                         return true;
                     }

                     return false;
                }
            }
            
            return true;
        }

        public override void Play(FeedbackContext context)
        {
            if (spinePrefab == null) 
            {
                return;
            }

            // 优化：限制同时播放的特效数量
            if (maxConcurrentEffects > 0 && currentActiveEffects >= maxConcurrentEffects)
            {
                return;
            }
            
            // 对于行/列消除事件，我们需要分别在对应的行/列中心生成特效
            if (context.EventType == GameEventType.LinesCleared && context.GridView != null && context.GridView.Chessboard != null)
            {
                if (context.ClearedRows != null)
                {
                    foreach (int row in context.ClearedRows)
                    {
                        if (enableCollectMode)
                        {
                            PlayCollectModeRow(context, row);
                        }
                        else
                        {
                            Vector3 rowPos = GetRowCenterPosition(context.GridView, row) + rowOffset;
                            SpawnSpineEffect(rowPos, context, true, null, 0f, true);
                            
                            if (enableSequentialEffect)
                            {
                                StartCoroutine(SpawnSingleLineSequentialEffect(context.GridView, row, true, context));
                            }
                        }
                    }
                }
                
                if (context.ClearedColumns != null)
                {
                    foreach (int col in context.ClearedColumns)
                    {
                        if (enableCollectMode)
                        {
                            PlayCollectModeCol(context, col);
                        }
                        else
                        {
                            Vector3 colPos = GetColumnCenterPosition(context.GridView, col) + columnOffset;
                            SpawnSpineEffect(colPos, context, false, null, 0f, true);
                            
                            if (enableSequentialEffect)
                            {
                                StartCoroutine(SpawnSingleLineSequentialEffect(context.GridView, col, false, context));
                            }
                        }
                    }
                }
            }
            else
            {
                // 普通情况（比如单点销毁，或是其他规则的消除），在发生事件的中心点生成一次
                bool isHorizontal = DetermineIfHorizontal(context);
                Vector3 currentOffset = isHorizontal ? rowOffset : columnOffset;
                Vector3 position = context.WorldPosition + currentOffset;
                SpawnSpineEffect(position, context, isHorizontal);
            }
        }

        private Vector3 GetRowCenterPosition(GridView gridView, int row)
        {
            var boardConfig = gridView.Chessboard.Config;
            float step = gridView.CellSize + gridView.CellSpacing;
            
            int width = boardConfig.Width;
            int height = boardConfig.Height;
            
            float offsetX = (width - 1) * step / 2f;
            float offsetY = (height - 1) * step / 2f;
            
            // 行中心位置：X在棋盘中心，Y在该行位置
            float centerX = 0; 
            float centerY = row * step - offsetY;
            
            Vector3 localPos = new Vector3(centerX, centerY, 0);
            return gridView.transform.TransformPoint(localPos);
        }

        private Vector3 GetColumnCenterPosition(GridView gridView, int col)
        {
            var boardConfig = gridView.Chessboard.Config;
            float step = gridView.CellSize + gridView.CellSpacing;
            
            int width = boardConfig.Width;
            int height = boardConfig.Height;
            
            float offsetX = (width - 1) * step / 2f;
            float offsetY = (height - 1) * step / 2f;
            
            // 列中心位置：X在该列位置，Y在棋盘中心
            float centerX = col * step - offsetX;
            float centerY = 0; 
            
            Vector3 localPos = new Vector3(centerX, centerY, 0);
            return gridView.transform.TransformPoint(localPos);
        }

        private Vector3 GetCellCenterPosition(GridView gridView, int col, int row)
        {
            var boardConfig = gridView.Chessboard.Config;
            float step = gridView.CellSize + gridView.CellSpacing;
            
            float offsetX = (boardConfig.Width - 1) * step / 2f;
            float offsetY = (boardConfig.Height - 1) * step / 2f;
            
            float posX = col * step - offsetX;
            float posY = row * step - offsetY;
            
            return gridView.transform.TransformPoint(new Vector3(posX, posY, 0));
        }

        private void PlayCollectModeRow(FeedbackContext context, int row)
        {
            var gridView = context.GridView;
            var boardConfig = gridView.Chessboard.Config;
            int width = boardConfig.Width;

            int minCol = int.MaxValue;
            int maxCol = int.MinValue;

            if (lastPlacedShape != null)
            {
                Vector2Int[] offsets = lastPlacedShape.GetRotatedOffsets();
                for (int i = 0; i < offsets.Length; i++)
                {
                    if (lastPlacedGridPosition.y + offsets[i].y == row)
                    {
                        int col = lastPlacedGridPosition.x + offsets[i].x;
                        if (col < minCol) minCol = col;
                        if (col > maxCol) maxCol = col;
                    }
                }
            }

            if (minCol == int.MaxValue)
            {
                minCol = width / 2;
                maxCol = width / 2;
            }

            int leftCount = minCol;
            int rightCount = width - 1 - maxCol;

            if (leftCount > 0)
            {
                Vector3 leftPos = GetCellCenterPosition(gridView, minCol, row) + rowOffset;
                SpawnSpineEffect(leftPos, context, true, $"show_{leftCount}", 180f);
            }
            if (rightCount > 0)
            {
                Vector3 rightPos = GetCellCenterPosition(gridView, maxCol, row) + rowOffset;
                SpawnSpineEffect(rightPos, context, true, $"show_{rightCount}", 0f);
            }

            if (enableSequentialEffect)
            {
                // Collect mode's expanding animation starts outside the newly
                // placed span. Publish the cells inside that span first so the
                // mechanic bridge also receives the clear event for purple
                // blocks that were part of the placed shape.
                PublishCollectModeSpan(gridView, row, minCol, maxCol, true);
                StartCoroutine(SpawnCollectSequentialEffect(gridView, row, true, minCol, maxCol, context));
            }
        }

        private void PlayCollectModeCol(FeedbackContext context, int col)
        {
            var gridView = context.GridView;
            var boardConfig = gridView.Chessboard.Config;
            int height = boardConfig.Height;

            int minRow = int.MaxValue;
            int maxRow = int.MinValue;

            if (lastPlacedShape != null)
            {
                Vector2Int[] offsets = lastPlacedShape.GetRotatedOffsets();
                for (int i = 0; i < offsets.Length; i++)
                {
                    if (lastPlacedGridPosition.x + offsets[i].x == col)
                    {
                        int rowIdx = lastPlacedGridPosition.y + offsets[i].y;
                        if (rowIdx < minRow) minRow = rowIdx;
                        if (rowIdx > maxRow) maxRow = rowIdx;
                    }
                }
            }

            if (minRow == int.MaxValue)
            {
                minRow = height / 2;
                maxRow = height / 2;
            }

            int bottomCount = minRow;
            int topCount = height - 1 - maxRow;

            if (bottomCount > 0)
            {
                Vector3 bottomPos = GetCellCenterPosition(gridView, col, minRow) + columnOffset;
                SpawnSpineEffect(bottomPos, context, false, $"show_{bottomCount}", 180f);
            }
            if (topCount > 0)
            {
                Vector3 topPos = GetCellCenterPosition(gridView, col, maxRow) + columnOffset;
                SpawnSpineEffect(topPos, context, false, $"show_{topCount}", 0f);
            }

            if (enableSequentialEffect)
            {
                PublishCollectModeSpan(gridView, col, minRow, maxRow, false);
                StartCoroutine(SpawnCollectSequentialEffect(gridView, col, false, minRow, maxRow, context));
            }
        }

        private void PublishCollectModeSpan(
            GridView gridView,
            int lineIndex,
            int minIndex,
            int maxIndex,
            bool isRow)
        {
            if (!enableSequentialEffect || gridView == null)
            {
                return;
            }

            int start = Mathf.Min(minIndex, maxIndex);
            int end = Mathf.Max(minIndex, maxIndex);
            for (int index = start; index <= end; index++)
            {
                Vector2Int position = isRow
                    ? new Vector2Int(index, lineIndex)
                    : new Vector2Int(lineIndex, index);
                PublishBlockClearVisualReached(gridView, position);
            }
        }

        private IEnumerator SpawnCollectSequentialEffect(GridView gridView, int lineIndex, bool isRow, int minIndex, int maxIndex, FeedbackContext context)
        {
            var boardConfig = gridView.Chessboard.Config;
            float step = gridView.CellSize + gridView.CellSpacing;
            float offsetX = (boardConfig.Width - 1) * step / 2f;
            float offsetY = (boardConfig.Height - 1) * step / 2f;

            WaitForSeconds wait = sequentialDelay > 0 ? new WaitForSeconds(sequentialDelay) : null;

            int maxSteps = 0;
            if (isRow)
            {
                maxSteps = Mathf.Max(minIndex, boardConfig.Width - 1 - maxIndex);
            }
            else
            {
                maxSteps = Mathf.Max(minIndex, boardConfig.Height - 1 - maxIndex);
            }

            for (int i = 1; i <= maxSteps; i++)
            {
                bool spawned = false;
                if (isRow)
                {
                    int leftCol = minIndex - i;
                    int rightCol = maxIndex + i;

                    if (leftCol >= 0)
                    {
                        Vector3 pos = gridView.transform.TransformPoint(new Vector3(leftCol * step - offsetX, lineIndex * step - offsetY, 0));
                        if (!PublishBlockClearVisualReached(gridView, new Vector2Int(leftCol, lineIndex)))
                        {
                            SpawnSpineEffect(pos, context, true, sequentialAnimName, 0f);
                        }
                        spawned = true;
                    }
                    if (rightCol < boardConfig.Width)
                    {
                        Vector3 pos = gridView.transform.TransformPoint(new Vector3(rightCol * step - offsetX, lineIndex * step - offsetY, 0));
                        if (!PublishBlockClearVisualReached(gridView, new Vector2Int(rightCol, lineIndex)))
                        {
                            SpawnSpineEffect(pos, context, true, sequentialAnimName, 0f);
                        }
                        spawned = true;
                    }
                }
                else
                {
                    int bottomRow = minIndex - i;
                    int topRow = maxIndex + i;

                    if (bottomRow >= 0)
                    {
                        Vector3 pos = gridView.transform.TransformPoint(new Vector3(lineIndex * step - offsetX, bottomRow * step - offsetY, 0));
                        if (!PublishBlockClearVisualReached(gridView, new Vector2Int(lineIndex, bottomRow)))
                        {
                            SpawnSpineEffect(pos, context, false, sequentialAnimName, 0f);
                        }
                        spawned = true;
                    }
                    if (topRow < boardConfig.Height)
                    {
                        Vector3 pos = gridView.transform.TransformPoint(new Vector3(lineIndex * step - offsetX, topRow * step - offsetY, 0));
                        if (!PublishBlockClearVisualReached(gridView, new Vector2Int(lineIndex, topRow)))
                        {
                            SpawnSpineEffect(pos, context, false, sequentialAnimName, 0f);
                        }
                        spawned = true;
                    }
                }

                if (spawned && wait != null) yield return wait;
            }
        }

        private IEnumerator SpawnSingleLineSequentialEffect(GridView gridView, int lineIndex, bool isRow, FeedbackContext context)
        {
            var boardConfig = gridView.Chessboard.Config;
            float step = gridView.CellSize + gridView.CellSpacing;
            int width = boardConfig.Width;
            int height = boardConfig.Height;
            
            float offsetX = (width - 1) * step / 2f;
            float offsetY = (height - 1) * step / 2f;

            WaitForSeconds wait = sequentialDelay > 0 ? new WaitForSeconds(sequentialDelay) : null;

            if (isRow)
            {
                // 行消除：从左到右 (col 从 0 到 width-1)
                for (int col = 0; col < width; col++)
                {
                    float posX = col * step - offsetX;
                    float posY = lineIndex * step - offsetY;
                    Vector3 localPos = new Vector3(posX, posY, 0);
                    Vector3 worldPos = gridView.transform.TransformPoint(localPos);
                    
                    if (!PublishBlockClearVisualReached(gridView, new Vector2Int(col, lineIndex)))
                    {
                        SpawnSpineEffect(worldPos, context, true, sequentialAnimName);
                    }
                    
                    if (wait != null) yield return wait;
                }
            }
            else
            {
                // 列消除：从下到上 (row 从 0 到 height-1)
                for (int row = 0; row < height; row++)
                {
                    float posX = lineIndex * step - offsetX;
                    float posY = row * step - offsetY;
                    Vector3 localPos = new Vector3(posX, posY, 0);
                    Vector3 worldPos = gridView.transform.TransformPoint(localPos);
                    
                    if (!PublishBlockClearVisualReached(gridView, new Vector2Int(lineIndex, row)))
                    {
                        SpawnSpineEffect(worldPos, context, false, sequentialAnimName);
                    }
                    
                    if (wait != null) yield return wait;
                }
            }
        }

        private void SpawnSpineEffect(Vector3 position, FeedbackContext context, bool isHorizontal, string overrideAnimName = null, float additionalRotationZ = 0f, bool stretchFullLine = false)
        {
            var effectObj = GetFromPool();
            if (effectObj == null) 
            {
                return;
            }
            
            currentActiveEffects++;
            
            // 修复预制体偏移：由于对象池在复用对象时，可能会受到父节点在之前运行中被动画修改后的影响。
            // 因此我们需要确保特效被激活时，先将其挂载到正确的父节点，并明确给定位置。
            effectObj.transform.SetParent(transform, true);
            effectObj.transform.position = position;
            
            // 处理旋转：如果项目需要代码强制旋转，则应用；否则强制重置为默认值，防止对象池污染
            Quaternion targetRotation = Quaternion.identity;
            if (isHorizontal && rotate90ForHorizontal)
            {
                targetRotation = Quaternion.Euler(0, 0, 90f);
            }
            else if (!isHorizontal && rotate90ForVertical)
            {
                targetRotation = Quaternion.Euler(0, 0, 90f);
            }
            
            // 重要：获取 Spine 预制体本身的初始旋转，避免预制体上挂载的原本就存在的旋转被覆盖
            if (spinePrefab != null && targetRotation == Quaternion.identity)
            {
                targetRotation = spinePrefab.transform.rotation;
            }

            if (additionalRotationZ != 0f)
            {
                targetRotation *= Quaternion.Euler(0, 0, additionalRotationZ);
            }

            effectObj.transform.rotation = targetRotation;
            
            float cellScale = GetEffectScale(context);
            Vector3 effectScale = Vector3.one * cellScale;
            if (stretchFullLine && stretchToLineLength && context.GridView?.Chessboard?.Config != null)
            {
                int lineCellCount = isHorizontal
                    ? context.GridView.Chessboard.Config.Width
                    : context.GridView.Chessboard.Config.Height;
                int count = Mathf.Max(1, lineCellCount);
                int referenceCount = Mathf.Max(1, baseLineCellCount);
                float cellSize = Mathf.Max(0.0001f, context.GridView.CellSize);
                float spacing = Mathf.Max(0f, context.GridView.CellSpacing);
                float targetSpan = count * cellSize + (count - 1) * spacing;
                float lengthScale = targetSpan / (referenceCount * cellSize);

                // Horizontal/vertical Spine animations normally use local X/Y respectively.
                // A forced 90-degree rotation swaps the authored length axis.
                bool stretchLocalY = isHorizontal ? rotate90ForHorizontal : !rotate90ForVertical;
                if (stretchLocalY)
                {
                    effectScale.y *= lengthScale;
                }
                else
                {
                    effectScale.x *= lengthScale;
                }
            }
            effectObj.transform.localScale = effectScale;
            // Spine renderers have no reliable Z-order relationship with the
            // board after Luna export. Match the client and force the complete
            // hierarchy above board blocks on every pooled activation.
            GameplaySortingOrders.ApplyToHierarchy(effectObj, GameplaySortingOrders.BoardEffect);
            effectObj.SetActive(true);

            // 获取 Spine 组件
            var skeletonAnimation = effectObj.GetComponent<SkeletonAnimation>();
            if (skeletonAnimation == null)
            {
                Debug.LogError("[SpineFeedbackPlayer] 预制体上缺少 SkeletonAnimation 组件！", this);
                ReturnToPool(effectObj);
                return;
            }

            // --- [修复核心] 彻底清理 Spine 的残留状态 ---
            // 偶然出现的旋转，99%是因为对象池复用时，上一个动画改变了根骨骼的旋转角度，
            // 且新的动画在第0帧没有对其进行关键帧覆盖（Keyframe），导致上一个动画的骨骼旋转"泄露"到了这一次播放中。
            skeletonAnimation.AnimationState.ClearTracks();
            skeletonAnimation.Skeleton.SetToSetupPose(); // 这行代码会同时重置骨骼(Bones)和插槽(Slots)的状态，而不仅是Slots。

            // 【关键修复1：解决一开始是列特效然后变回行特效的残影问题】
            // 当我们从对象池激活对象时，Spine组件可能还会进行一次 LateUpdate 来渲染上一帧的状态。
            // 我们需要强制让它立刻更新骨骼和网格，确保在渲染这一帧时，它已经是正确的SetupPose和正确的动画了。
            skeletonAnimation.Update(0);
            skeletonAnimation.LateUpdate();
            // Spine may recreate/update its mesh renderer during initialization;
            // reapply the explicit order after that update as well.
            GameplaySortingOrders.ApplyToHierarchy(effectObj, GameplaySortingOrders.BoardEffect);

            string blockTypeId = context.BlockTypeId;
            if (string.IsNullOrEmpty(blockTypeId) && !string.IsNullOrEmpty(context.SourceShapeMainBlockTypeId))
            {
                blockTypeId = context.SourceShapeMainBlockTypeId;
            }

            // 1. 设置 Skin
            string targetSkin = GetTargetSkin(blockTypeId);
            if (!string.IsNullOrEmpty(targetSkin))
            {
                try 
                {
                    skeletonAnimation.Skeleton.SetSkin(targetSkin);
                    skeletonAnimation.Skeleton.SetSlotsToSetupPose(); // 切换Skin后再次刷新Slot
                }
                catch (Exception e)
                {
                    Debug.LogError($"[SpineFeedbackPlayer] Failed to set skin: {targetSkin}. Error: {e.Message}");
                }
            }

            // 2. 确定播放方向（横向 / 竖向）已在 Play 中确定，直接使用传入的 isHorizontal
            string animToPlay = string.IsNullOrEmpty(overrideAnimName) 
                ? (isHorizontal ? horizontalAnimName : verticalAnimName) 
                : overrideAnimName;

            // 3. 播放动画
            var trackEntry = skeletonAnimation.AnimationState.SetAnimation(0, animToPlay, false);
            
            if (trackEntry != null)
            {
                // 【关键修复1续：确保设置动画后立即应用骨骼变换】
                skeletonAnimation.Update(0);
                skeletonAnimation.LateUpdate();
                
                float duration = trackEntry.Animation.Duration;
                StartCoroutine(ReturnToPoolDelayed(effectObj, duration));
            }
            else
            {
                ReturnToPool(effectObj);
            }
        }

        /// <summary>
        /// 获取目标 Skin 名称
        /// </summary>
        private string GetTargetSkin(string blockTypeId)
        {
            if (skinMatchMode == SpineSkinMatchMode.Unified)
            {
                return unifiedSkinName;
            }
            else
            {
                if (!string.IsNullOrEmpty(blockTypeId))
                {
                    foreach (var mapping in skinMappings)
                    {
                        if (mapping != null &&
                            string.Equals(mapping.BlockTypeId, blockTypeId, StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrEmpty(mapping.SkinName))
                        {
                            return mapping.SkinName;
                        }
                    }

                    if (IsExtendedRuntimeType(blockTypeId) &&
                        skinMappings != null && skinMappings.Count > 0)
                    {
                        int stableIndex = 0;
                        for (int i = 0; i < blockTypeId.Length; i++)
                            stableIndex = (stableIndex * 31 + blockTypeId[i]) & 0x7fffffff;
                        int startIndex = stableIndex % skinMappings.Count;
                        for (int i = 0; i < skinMappings.Count; i++)
                        {
                            var fallbackMapping = skinMappings[(startIndex + i) % skinMappings.Count];
                            if (fallbackMapping != null && !string.IsNullOrEmpty(fallbackMapping.SkinName))
                                return fallbackMapping.SkinName;
                        }
                    }
                }
                return unifiedSkinName; // 找不到映射时的默认降级
            }
        }

        private static bool IsExtendedRuntimeType(string blockTypeId)
        {
            return !string.IsNullOrEmpty(blockTypeId) &&
                   (blockTypeId.StartsWith("External_", StringComparison.OrdinalIgnoreCase) ||
                    blockTypeId.StartsWith("Extra", StringComparison.OrdinalIgnoreCase) ||
                    blockTypeId.StartsWith("normal_", StringComparison.OrdinalIgnoreCase));
        }

        public void SetSkinMapping(string blockTypeId, string skinName)
        {
            if (string.IsNullOrEmpty(blockTypeId) || string.IsNullOrEmpty(skinName)) return;
            if (skinMappings == null) skinMappings = new List<BlockSkinMapping>();
            foreach (var mapping in skinMappings)
            {
                if (mapping == null ||
                    !string.Equals(mapping.BlockTypeId, blockTypeId, StringComparison.OrdinalIgnoreCase)) continue;
                mapping.SkinName = skinName;
                return;
            }
            skinMappings.Add(new BlockSkinMapping { BlockTypeId = blockTypeId, SkinName = skinName });
        }

        /// <summary>
        /// 根据上下文判断摆放/消除方向是否为横向
        /// </summary>
        private bool DetermineIfHorizontal(FeedbackContext context)
        {
            // 默认横向
            bool isHorizontal = true;

            // 1. 如果是行列消除事件，直接判断 ClearedRows/ClearedColumns
            if (context.EventType == GameEventType.LinesCleared)
            {
                if (context.ClearedColumns != null && context.ClearedColumns.Count > 0 && 
                    (context.ClearedRows == null || context.ClearedRows.Count == 0))
                {
                    isHorizontal = false;
                }
            }
            // 2. 如果是 MatchCleared，尝试通过源形状类型推断
            else if (context.EventType == GameEventType.MatchCleared)
            {
                // 可以从自定义传入的上下文方向进行判定，如果都没有使用默认的横向
            }
            
            // 特别注意：针对单点 BlockDestroyed 或其他事件的 fallback 处理
            else if (!string.IsNullOrEmpty(context.BlockTypeId))
            {
                if (context.BlockTypeId.EndsWith("_V", StringComparison.OrdinalIgnoreCase) || 
                    context.BlockTypeId.EndsWith("Vertical", StringComparison.OrdinalIgnoreCase))
                {
                    isHorizontal = false;
                }
            }

            return isHorizontal;
        }

        private float GetEffectScale(FeedbackContext context)
        {
            if (!scaleWithCell) return baseScale;
            
            float currentCellSize = baseCellSize;
            if (context.GridView != null)
            {
                currentCellSize = context.GridView.CellSize * 100f;
            }
            
            float baseCellSizeValue = baseCellSize > 0 ? baseCellSize : 50f;
            return baseScale * (currentCellSize / baseCellSizeValue);
        }

        private IEnumerator ReturnToPoolDelayed(GameObject instance, float delay)
        {
            // 确保如果 delay 是 0 时也能正常等待至少一帧
            if (delay <= 0)
            {
                yield return null;
            }
            else
            {
                if (!cachedWaits.TryGetValue(delay, out var wait))
                {
                    wait = new WaitForSeconds(delay);
                    if (cachedWaits.Count < 10)
                    {
                        cachedWaits[delay] = wait;
                    }
                }
                yield return wait;
            }
            
            ReturnToPool(instance);
        }

        #region 对象池管理

        private GameObject GetFromPool()
        {
            if (effectPool.Count > 0)
            {
                var obj = effectPool.Dequeue();
                if (obj != null) return obj;
            }
            return Instantiate(spinePrefab, transform);
        }

        private void ReturnToPool(GameObject instance)
        {
            if (instance == null) return;
            
            // 【关键修复2：解决偶然不触发的问题】
            // 在隐藏对象前，清理当前网格渲染数据。
            // 否则下一次复用激活 (SetActive(true)) 的第一帧，Unity 会渲染上一帧的脏网格数据。
            var skeletonAnimation = instance.GetComponent<SkeletonAnimation>();
            if (skeletonAnimation != null)
            {
                skeletonAnimation.ClearState();
            }

            instance.SetActive(false);
            effectPool.Enqueue(instance);
            currentActiveEffects--;
            
            // 防御性扣减，防止负数
            if (currentActiveEffects < 0) currentActiveEffects = 0;
        }

        public void WarmupPool(int count)
        {
            if (spinePrefab == null || count <= 0) return;

            for (int i = 0; i < count; i++)
            {
                var instance = Instantiate(spinePrefab, transform);
                instance.SetActive(false);
                effectPool.Enqueue(instance);
            }
        }

        public void ClearPool()
        {
            while (effectPool.Count > 0)
            {
                var obj = effectPool.Dequeue();
                if (obj != null) Destroy(obj);
            }
            effectPool.Clear();
            currentActiveEffects = 0;
        }

        #endregion

        private void OnDestroy()
        {
            if (cachedEventBus != null)
            {
                cachedEventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlacedLocally);
                cachedEventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyedLocally);
            }
            pendingDestroyedBlocks.Clear();
            ClearPool();
        }
    }
}
