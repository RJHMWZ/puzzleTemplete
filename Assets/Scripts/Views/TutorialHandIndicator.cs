using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;

using Manager;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// 位置来源类型
    /// </summary>
    public enum PositionSourceType
    {
        Transform,      // 使用Transform
        WorldPosition,  // 使用世界坐标
        GridCell        // 使用Grid中的格子坐标
    }
    
    /// <summary>
    /// 教程手指示器 - 显示拖动方块的引导动画
    /// 自动从形状槽读取形状和颜色，当玩家拿起方块时消失，放置成功后切换到下一步
    /// </summary>
    public class TutorialHandIndicator : MonoBehaviour
    {
        [Serializable]
        public class GuidanceStep
        {
            [Header("起点设置")]
            [Tooltip("起点位置来源类型")]
            public PositionSourceType startSourceType = PositionSourceType.Transform;
            [Tooltip("使用Transform作为起点")]
            public Transform startTransform;
            [Tooltip("使用坐标作为起点")]
            public Vector3 startPosition;
            [Tooltip("起点Grid索引（用于GridCell模式）")]
            public int startGridIndex = 0;
            [Tooltip("起点格子坐标（用于GridCell模式）")]
            public Vector2Int startCellPosition;
            [Tooltip("起点偏移")]
            public Vector3 startOffset;
            
            [Header("终点设置")]
            [Tooltip("终点位置来源类型")]
            public PositionSourceType endSourceType = PositionSourceType.Transform;
            [Tooltip("使用Transform作为终点")]
            public Transform endTransform;
            [Tooltip("使用坐标作为终点")]
            public Vector3 endPosition;
            [Tooltip("终点Grid索引（用于GridCell模式）")]
            public int endGridIndex = 0;
            [Tooltip("终点格子坐标（用于GridCell模式）")]
            public Vector2Int endCellPosition;
            [Tooltip("终点偏移")]
            public Vector3 endOffset;
            
            /// <summary>
            /// 获取实际起点位置
            /// </summary>
            public Vector3 GetStartPosition()
            {
                return GetPositionByType(startSourceType, startTransform, startPosition, 
                    startGridIndex, startCellPosition) + startOffset;
            }
            
            /// <summary>
            /// 获取实际终点位置
            /// </summary>
            public Vector3 GetEndPosition()
            {
                return GetPositionByType(endSourceType, endTransform, endPosition,
                    endGridIndex, endCellPosition) + endOffset;
            }
            
            /// <summary>
            /// 根据类型获取位置
            /// </summary>
            private Vector3 GetPositionByType(PositionSourceType sourceType, Transform trans, 
                Vector3 worldPos, int gridIndex, Vector2Int cellPos)
            {
                switch (sourceType)
                {
                    case PositionSourceType.Transform:
                        return trans != null ? trans.position : worldPos;
                    
                    case PositionSourceType.WorldPosition:
                        return worldPos;
                    
                    case PositionSourceType.GridCell:
                        return GetGridCellWorldPosition(gridIndex, cellPos);
                    
                    default:
                        return worldPos;
                }
            }
            
            /// <summary>
            /// 获取Grid中格子的世界坐标
            /// </summary>
            private Vector3 GetGridCellWorldPosition(int gridIndex, Vector2Int cellPos)
            {
                if (SceneInitializer.Instance == null) return Vector3.zero;
                
                var gridViews = SceneInitializer.Instance.GridViews;
                if (gridViews == null || gridIndex < 0 || gridIndex >= gridViews.Count)
                    return Vector3.zero;
                
                var gridView = gridViews[gridIndex];
                if (gridView == null) return Vector3.zero;
                
                // 获取格子的本地坐标并转换为世界坐标
                Vector3 localPos = gridView.GetCellWorldPosition(cellPos);
                return gridView.transform.TransformPoint(localPos);
            }
        }
        
        [Header("引导步骤")]
        [SerializeField] private GuidanceStep[] guidanceSteps;
        
        [Header("手指设置")]
        [SerializeField] private Sprite handSprite;
        [SerializeField] private Vector3 handOffset = new Vector3(0.3f, -0.3f, 0);
        [SerializeField] private int handSortingOrder = 100;
        
        [Header("形状虚影设置")]
        [SerializeField] private float ghostAlpha = 0.5f;
        [SerializeField] private float ghostScale = 0.9f;
        [SerializeField] private int shapeSortingOrder = 99;
        [SerializeField] private int backgroundSortingOrder = 98;
        
        [Header("动画设置")]
        [SerializeField] private float moveDuration = 1.5f;
        [SerializeField] private float pauseAtStart = 0.5f;
        [SerializeField] private float pauseAtEnd = 0.3f;
        [SerializeField] private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] [Tooltip("到达终点时是否触发预览消除/虚影特效")] private bool showPreviewEffectAtEnd = true;
        
        [Header("显示设置")]
        [SerializeField] private float reappearDelay = 3f;
        [SerializeField] private bool autoStart = true;
        
        [Header("目标线框设置")]
        [SerializeField] private bool enableTargetOutline = true;
        [SerializeField] private float framePadding = 0.02f;
        [SerializeField] private float dashLength = 0.08f;
        [SerializeField] private float dashGap = 0.04f;
        [SerializeField] private float dashThickness = 0.033f;
        [SerializeField] private float innerDashLengthMultiplier = 1.5f;
        [SerializeField] private float flowSpeed = 0.8f;
        [SerializeField] private int frameSortingOrder = 60;
        
        
        
        // 运行时创建的手指渲染器
        private SpriteRenderer handRenderer;
        
        // 内部状态
        private int currentStepIndex;
        private bool isPlaying;
        private bool isHidden;
        private Coroutine animationCoroutine;
        private Coroutine reappearCoroutine;
        private int currentPlacedSteps = 0;
        
        // 用于预览效果清理的记录
        private GridView lastPreviewGridView;
        private Chessboard lastPreviewChessboard;
        
        // 形状虚影渲染器
        private List<SpriteRenderer> shapeRenderers = new List<SpriteRenderer>();
        private List<SpriteRenderer> backgroundRenderers = new List<SpriteRenderer>();
        private Transform shapeContainer;
        
        // 当前形状数据
        private Vector2Int[] currentShapeOffsets;
        private float currentCellSize;
        private float currentCellSpacing;
        private Shape currentShapeData;
        
        // 目标线框相关
        private Transform dashRoot;
        private readonly List<SpriteRenderer> dashRenderers = new List<SpriteRenderer>(64);
        private readonly List<(Vector3 start, Vector3 end)> outlineSegments = new List<(Vector3 start, Vector3 end)>(128);
        private readonly List<float> segmentCumulativeLengths = new List<float>(128);
        private float totalSegmentLength;
        private float flowOffset;
        
        // 事件总线
        private IEventBus eventBus;
        
        /// <summary>
        /// 当前步骤索引
        /// </summary>
        public int CurrentStepIndex => currentStepIndex;
        
        /// <summary>
        /// 总步骤数
        /// </summary>
        public int TotalSteps => guidanceSteps?.Length ?? 0;
        
        /// <summary>
        /// 是否正在播放
        /// </summary>
        public bool IsPlaying => isPlaying;

        private void Awake()
        {
            CreateHandRenderer();
            CreateShapeContainer();
            CreateDashRoot();
        }

        private void Update()
        {
            // The scene and candidate boards can finish initializing after the
            // tutorial starts. Retry the same board lookup until a real shape
            // is available instead of leaving a hand with no ghost forever.
            if (isPlaying && !isHidden && currentShapeOffsets == null)
            {
                UpdateShapeFromSlot();
            }

            if (isPlaying && enableTargetOutline)
            {
                AnimateDashedOutline();
            }

            
        }

        private void Start()
        {
            Initialize(SceneInitializer.Instance != null ? SceneInitializer.Instance.EventBus : null);
            if (autoStart && guidanceSteps != null && guidanceSteps.Length > 0)
            {
                Play();
            }
        }

        private void OnDestroy()
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<ShapePickedUpEvent>(OnShapePickedUp);
                eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
            }
            
            StopAllCoroutines();
        }

        /// <summary>
        /// 初始化（可选，用于代码设置事件总线）
        /// </summary>
        public void Initialize(IEventBus bus)
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<ShapePickedUpEvent>(OnShapePickedUp);
                eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
            }
            
            eventBus = bus;
            
            if (eventBus != null)
            {
                eventBus.Subscribe<ShapePickedUpEvent>(OnShapePickedUp);
                eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
            }
        }

        /// <summary>
        /// 开始播放引导动画
        /// </summary>
        public void Play()
        {
            if (guidanceSteps == null || guidanceSteps.Length == 0)
            {
                Debug.LogWarning("TutorialHandIndicator: 没有设置引导步骤");
                return;
            }
            
            isPlaying = true;
            isHidden = false;
            SetVisible(true);
            StartAnimation();
        }

        private void ClearPreviewEffects()
        {
            if (lastPreviewGridView != null)
            {
                lastPreviewGridView.ClearAllPreviews();
                lastPreviewGridView = null;
            }

            if (eventBus != null && lastPreviewChessboard != null)
            {
                // 必须携带原棋盘；FeedbackDispatcher 会丢弃 Chessboard 为 null 的事件，
                // 导致 MatchPreviewFeedbackPlayer 收不到清理通知并残留高亮。
                eventBus.Publish(new ShapeDragPreviewEvent(null, lastPreviewChessboard, Vector2Int.zero, false, null));
                eventBus.Publish(new LineClearPreviewEvent(new List<int>(), new List<int>(), lastPreviewChessboard, null));
                lastPreviewChessboard = null;
            }
        }

        /// <summary>
        /// 停止播放
        /// </summary>
        public void Stop()
        {
            isPlaying = false;
            StopAnimation();
            SetVisible(false);
            if (dashRoot != null)
            {
                dashRoot.gameObject.SetActive(false);
            }

            // 确保在停止时清理可能残留的预览效果
            ClearPreviewEffects();
        }

        /// <summary>
        /// 暂时隐藏（玩家拿起方块时）
        /// </summary>
        public void Hide()
        {
            isHidden = true;
            StopAnimation();
            SetVisible(false);

            // 隐藏时同样清理可能残留的预览效果
            ClearPreviewEffects();
        }

        /// <summary>
        /// 重新显示（延迟后）
        /// </summary>
        public void ShowAfterDelay(float delay = -1)
        {
            if (!isPlaying) return;
            
            if (reappearCoroutine != null)
                StopCoroutine(reappearCoroutine);
            
            float actualDelay = delay >= 0 ? delay : reappearDelay;
            reappearCoroutine = StartCoroutine(ReappearAfterDelay(actualDelay));
        }

        /// <summary>
        /// 立即显示
        /// </summary>
        public void Show()
        {
            if (!isPlaying) return;
            
            if (reappearCoroutine != null)
            {
                StopCoroutine(reappearCoroutine);
                reappearCoroutine = null;
            }
            
            isHidden = false;
            SetVisible(true);
            StartAnimation();
        }

        /// <summary>
        /// 切换到下一步
        /// </summary>
        public void NextStep()
        {
            if (guidanceSteps == null || guidanceSteps.Length == 0) return;
            
            currentStepIndex++;
            if (currentStepIndex >= guidanceSteps.Length)
            {
                // 没有下一步了，停止播放
                Stop();
                return;
            }
            
            if (isPlaying && !isHidden)
                StartAnimation();
        }

        /// <summary>
        /// 跳转到指定步骤
        /// </summary>
        public void GoToStep(int stepIndex)
        {
            if (guidanceSteps == null || stepIndex < 0 || stepIndex >= guidanceSteps.Length)
                return;
            
            currentStepIndex = stepIndex;
            
            if (isPlaying && !isHidden)
                StartAnimation();
        }

        /// <summary>
        /// 设置引导步骤（运行时动态修改）
        /// </summary>
        public void SetGuidanceSteps(GuidanceStep[] steps)
        {
            guidanceSteps = steps;
            currentStepIndex = 0;
        }

        #region 私有方法

        private void CreateHandRenderer()
        {
            GameObject handObj = new GameObject("Hand");
            handObj.transform.SetParent(transform);
            handObj.transform.localPosition = Vector3.zero;
            handRenderer = handObj.AddComponent<SpriteRenderer>();
            
            if (handSprite != null)
                handRenderer.sprite = handSprite;
            handRenderer.sortingOrder = Mathf.Max(handSortingOrder, GameplaySortingOrders.TutorialHand);
        }

        private void CreateShapeContainer()
        {
            GameObject container = new GameObject("ShapeGhost");
            container.transform.SetParent(transform);
            container.transform.localPosition = Vector3.zero;
            shapeContainer = container.transform;
        }
        
        private void CreateDashRoot()
        {
            GameObject rootObj = new GameObject("TargetDashOutline");
            rootObj.transform.SetParent(transform);
            rootObj.transform.localPosition = Vector3.zero;
            dashRoot = rootObj.transform;
            dashRoot.gameObject.SetActive(false);
        }

        /// <summary>
        /// 从形状槽读取形状数据并创建虚影（通过起点坐标自动识别）
        /// </summary>
        private void UpdateShapeFromSlot()
        {
            ClearShapeRenderers();

            if (shapeContainer != null)
            {
                shapeContainer.gameObject.SetActive(true);
            }
            
            if (guidanceSteps == null || currentStepIndex >= guidanceSteps.Length)
                return;
            
            var step = guidanceSteps[currentStepIndex];
            Vector3 startPos = step.GetStartPosition();
            Vector3 endPos = step.GetEndPosition();
            
            // 从SceneInitializer获取GridView列表
            if (SceneInitializer.Instance == null) return;
            
            var gridViews = SceneInitializer.Instance.GridViews;
            if (gridViews == null || gridViews.Count == 0) return;
            
            // 通过起点坐标找到对应的GridView和Chessboard（用于获取形状数据）
            GridView sourceGridView = null;
            Chessboard sourceChessboard = null;
            Vector2Int clickGridPos = Vector2Int.zero;
            
            foreach (var gv in gridViews)
            {
                if (gv?.Chessboard == null || gv.Chessboard.IsEmpty()
                    || gv.Chessboard.Config == null
                    || !gv.Chessboard.Config.AllowRemoveShape) continue;
                
                Vector2Int gridPos = gv.WorldToGridPosition(startPos);
                if (gv.Chessboard.IsValidPosition(gridPos))
                {
                    sourceGridView = gv;
                    sourceChessboard = gv.Chessboard;
                    clickGridPos = gridPos;
                    break;
                }
            }

            // A hand can be placed just outside the visible candidate cells.
            // Use the nearest populated source slot while retaining the
            // authored hand position and animation path.
            if (sourceChessboard == null)
            {
                float nearestDistance = float.PositiveInfinity;
                foreach (var gv in gridViews)
                {
                    if (gv?.Chessboard == null || gv.Chessboard.IsEmpty()
                        || gv.Chessboard.Config == null
                        || !gv.Chessboard.Config.AllowRemoveShape) continue;

                    float distance = (gv.transform.position - startPos).sqrMagnitude;
                    if (distance >= nearestDistance) continue;
                    nearestDistance = distance;
                    sourceGridView = gv;
                    sourceChessboard = gv.Chessboard;
                    clickGridPos = FindFirstBlockPosition(sourceChessboard);
                }
            }
            
            if (sourceGridView == null || sourceChessboard == null) return;
            
            // 通过终点坐标找到目标GridView（用于获取虚影大小）
            GridView targetGridView = null;
            Chessboard targetChessboard = null;
            
            foreach (var gv in gridViews)
            {
                if (gv?.Chessboard == null) continue;
                
                Vector2Int gridPos = gv.WorldToGridPosition(endPos);
                if (gv.Chessboard.IsValidPosition(gridPos))
                {
                    targetGridView = gv;
                    targetChessboard = gv.Chessboard;
                    break;
                }
            }
            
            // 如果找不到目标Grid，使用第一个GridView的大小（与鼠标拖动保持一致）
            if (targetGridView == null && gridViews.Count > 0)
            {
                targetGridView = gridViews[0];
                targetChessboard = gridViews[0].Chessboard;
            }
            
            if (targetChessboard == null)
            {
                targetChessboard = sourceChessboard;
            }
            
            // 使用源Grid(形状槽)的cellSize，使虚影大小与形状槽内的方块相同
            currentCellSize = sourceGridView != null ? sourceGridView.CellSize : sourceChessboard.ActualCellSize / 100f;
            currentCellSpacing = sourceChessboard.Config.CellSpacing / 100f;
            
            var shapeData = ExtractShapeAtPosition(sourceChessboard, clickGridPos);
            if (shapeData.offsets == null || shapeData.offsets.Length == 0) return;
            
            currentShapeOffsets = shapeData.offsets;
            currentShapeData = shapeData.shape;
            
            // 构建目标线框
            if (enableTargetOutline && targetGridView != null)
            {
                Vector2Int endGridPos = targetGridView.WorldToGridPosition(endPos);
                List<Vector2Int> targetCells = new List<Vector2Int>();
                for (int i = 0; i < currentShapeOffsets.Length; i++)
                {
                    targetCells.Add(endGridPos + currentShapeOffsets[i]);
                }
                BuildOutlineSegments(targetGridView, targetCells);
            }
            else if (!enableTargetOutline && dashRoot != null)
            {
                dashRoot.gameObject.SetActive(false);
            }
            
            // 设置整体虚影容器的缩放
            shapeContainer.localScale = new Vector3(ghostScale, ghostScale, 1f);
            
            // 解析真实的方块大小（应用 GridConfig 中的 BlockFillRatio 等设置）
            float resolvedBlockSize = currentCellSize;
            if (sourceChessboard != null && sourceChessboard.Config != null)
            {
                float cellPixelSize = currentCellSize * SpriteUtils.DefaultPixelsPerUnit;
                Vector2 resolvedSize = sourceChessboard.Config.GetResolvedBlockPixelSize(cellPixelSize);
                resolvedBlockSize = resolvedSize.x / SpriteUtils.DefaultPixelsPerUnit;
            }
            
            // 创建虚影渲染器
            for (int i = 0; i < shapeData.offsets.Length; i++)
            {
                var block = i < shapeData.blocks.Length ? shapeData.blocks[i] : default;
                float currentTargetSize = resolvedBlockSize; // 方块尺寸保持与 GridConfig 中定义的一致
                
                // 创建背景渲染器（如果有背景sprite）
                SpriteRenderer bgRenderer = null;
                if (block.IsValid && block.Type != null && block.Type.HasBackground)
                {
                    GameObject bgObj = new GameObject($"BlockBg_{i}");
                    bgObj.transform.SetParent(shapeContainer);
                    bgRenderer = bgObj.AddComponent<SpriteRenderer>();
                    bgRenderer.sprite = block.Type.BackgroundSprite;
                    bgRenderer.sortingOrder = Mathf.Max(backgroundSortingOrder, GameplaySortingOrders.TutorialShape - 1);
                    
                    Color bgColor = Color.white;
                    bgColor.a = ghostAlpha;
                    bgRenderer.color = bgColor;
                    
                    float bgScaleX = currentTargetSize;
                    float bgScaleY = currentTargetSize;
                    if (bgRenderer.sprite != null && bgRenderer.sprite.bounds.size.x > 0 && bgRenderer.sprite.bounds.size.y > 0)
                    {
                        bgScaleX = currentTargetSize / bgRenderer.sprite.bounds.size.x;
                        bgScaleY = currentTargetSize / bgRenderer.sprite.bounds.size.y;
                    }
                    bgObj.transform.localScale = new Vector3(bgScaleX, bgScaleY, 1f);
                }
                backgroundRenderers.Add(bgRenderer);
                
                // 创建前景渲染器
                GameObject blockObj = new GameObject($"Block_{i}");
                blockObj.transform.SetParent(shapeContainer);
                
                var renderer = blockObj.AddComponent<SpriteRenderer>();
                
                // 使用实际方块的Sprite和颜色
                if (block.IsValid && block.Type != null)
                {
                    if (block.Type.Sprite != null)
                    {
                        renderer.sprite = block.Type.Sprite;
                        Color c = Color.white;
                        c.a = ghostAlpha;
                        renderer.color = c;
                    }
                    else
                    {
                        renderer.sprite = SpriteUtils.GetSquareSprite();
                        Color c = block.Type.Color;
                        c.a = ghostAlpha;
                        renderer.color = c;
                    }
                }
                else
                {
                    renderer.sprite = SpriteUtils.GetSquareSprite();
                    renderer.color = new Color(1f, 1f, 1f, ghostAlpha);
                }
                
                renderer.sortingOrder = Mathf.Max(shapeSortingOrder, GameplaySortingOrders.TutorialShape);
                
                float scaleX = currentTargetSize;
                float scaleY = currentTargetSize;
                if (renderer.sprite != null && renderer.sprite.bounds.size.x > 0 && renderer.sprite.bounds.size.y > 0)
                {
                    scaleX = currentTargetSize / renderer.sprite.bounds.size.x;
                    scaleY = currentTargetSize / renderer.sprite.bounds.size.y;
                }
                blockObj.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                
                shapeRenderers.Add(renderer);
            }
            
            UpdateShapePositions(Vector3.zero);
        }

        /// <summary>
        /// 从指定位置提取形状数据（根据ShapeId获取同组方块）
        /// </summary>
        private (Vector2Int[] offsets, Block[] blocks, Shape shape) ExtractShapeAtPosition(Chessboard board, Vector2Int clickPos)
        {
            if (board == null || board.IsEmpty())
                return (null, null, null);
            
            // 如果点击位置没有方块，找到棋盘上第一个有方块的位置
            Vector2Int startPos = clickPos;
            if (!board.HasBlockAt(startPos))
            {
                startPos = FindFirstBlockPosition(board);
                if (startPos.x < 0) return (null, null, null);
            }
            
            // 获取该位置的ShapeId
            int shapeId = board.GetShapeIdAt(startPos);
            
            var positions = new List<Vector2Int>();
            var blocks = new List<Block>();
            
            if (shapeId > 0)
            {
                // 有ShapeId，收集同组的所有方块
                for (int y = 0; y < board.Config.Height; y++)
                {
                    for (int x = 0; x < board.Config.Width; x++)
                    {
                        Vector2Int pos = new Vector2Int(x, y);
                        if (board.GetShapeIdAt(pos) == shapeId)
                        {
                            var cell = board.GetCell(pos);
                            if (cell?.CurrentBlock != null && cell.CurrentBlock.Value.IsValid)
                            {
                                positions.Add(pos);
                                blocks.Add(cell.CurrentBlock.Value);
                            }
                        }
                    }
                }
            }
            else
            {
                // ShapeId为0，只返回这一个方块
                var cell = board.GetCell(startPos);
                if (cell?.CurrentBlock != null && cell.CurrentBlock.Value.IsValid)
                {
                    positions.Add(startPos);
                    blocks.Add(cell.CurrentBlock.Value);
                }
            }
            
            if (positions.Count == 0)
                return (null, null, null);
            
            // 转换为相对偏移（以第一个方块为锚点）
            Vector2Int anchor = positions[0];
            Vector2Int[] offsets = new Vector2Int[positions.Count];
            for (int i = 0; i < positions.Count; i++)
            {
                offsets[i] = positions[i] - anchor;
            }
            
            // 构建 Shape 对象以便于预览事件使用
            Shape extractedShape = null;
            if (blocks.Count > 0)
            {
                extractedShape = new Shape(blocks.ToArray(), offsets);
            }

            return (offsets, blocks.ToArray(), extractedShape);
        }

        /// <summary>
        /// 找到棋盘上第一个有方块的位置
        /// </summary>
        private Vector2Int FindFirstBlockPosition(Chessboard board)
        {
            for (int y = 0; y < board.Config.Height; y++)
            {
                for (int x = 0; x < board.Config.Width; x++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    if (board.HasBlockAt(pos))
                        return pos;
                }
            }
            return new Vector2Int(-1, -1);
        }

        private void ClearShapeRenderers()
        {
            foreach (var renderer in shapeRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            shapeRenderers.Clear();
            
            foreach (var renderer in backgroundRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            backgroundRenderers.Clear();
            
            currentShapeOffsets = null;
            
            // 如果是在清除形状，则同时清除线框，因为步骤改变了
            if (dashRoot != null)
            {
                dashRoot.gameObject.SetActive(false);
            }
            outlineSegments.Clear();
            segmentCumulativeLengths.Clear();
            totalSegmentLength = 0f;
        }

        private void UpdateShapePositions(Vector3 basePosition)
        {
            if (shapeRenderers == null || currentShapeOffsets == null)
                return;
            
            float spacing = currentCellSize + currentCellSpacing;
            shapeContainer.position = basePosition;
            
            for (int i = 0; i < shapeRenderers.Count && i < currentShapeOffsets.Length; i++)
            {
                var offset = currentShapeOffsets[i];
                Vector3 localPos = new Vector3(offset.x * spacing, offset.y * spacing, 0);
                shapeRenderers[i].transform.localPosition = localPos;
                
                // 更新背景位置
                if (i < backgroundRenderers.Count && backgroundRenderers[i] != null)
                {
                    Vector3 bgLocalPos = localPos;
                    bgLocalPos.z = 0.01f;
                    backgroundRenderers[i].transform.localPosition = bgLocalPos;
                }
            }
        }

        private void SetVisible(bool visible)
        {
            if (handRenderer != null)
                handRenderer.enabled = visible;
            
            foreach (var renderer in shapeRenderers)
            {
                if (renderer != null)
                    renderer.enabled = visible;
            }
            
            foreach (var renderer in backgroundRenderers)
            {
                if (renderer != null)
                    renderer.enabled = visible;
            }
            
            // 目标线框的显示由 isPlaying 和 enableTargetOutline 控制，不受 isHidden 影响
            if (!visible && !isPlaying && dashRoot != null)
            {
                dashRoot.gameObject.SetActive(false);
            }
        }

        private void StartAnimation()
        {
            StopAnimation();
            
            if (guidanceSteps == null || currentStepIndex >= guidanceSteps.Length)
                return;
            
            UpdateShapeFromSlot();
            animationCoroutine = StartCoroutine(AnimationLoop());
        }

        private void StopAnimation()
        {
            if (animationCoroutine != null)
            {
                StopCoroutine(animationCoroutine);
                animationCoroutine = null;
            }
        }

        private IEnumerator AnimationLoop()
        {
            while (isPlaying && !isHidden)
            {
                var step = guidanceSteps[currentStepIndex];
                Vector3 startPos = step.GetStartPosition();
                Vector3 endPos = step.GetEndPosition();
                
                // 起点暂停
                UpdatePositions(startPos);
                yield return new WaitForSeconds(pauseAtStart);
                
                if (!isPlaying || isHidden) yield break;
                
                // 移动动画
                float elapsed = 0f;
                while (elapsed < moveDuration)
                {
                    if (!isPlaying || isHidden) yield break;
                    
                    float t = moveCurve.Evaluate(elapsed / moveDuration);
                    Vector3 currentPos = Vector3.Lerp(startPos, endPos, t);
                    UpdatePositions(currentPos);
                    
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                
                // 终点暂停
                UpdatePositions(endPos);
                
                // 到达终点时，如果开启了配置，触发预览事件模拟被拖拽的效果
                if (showPreviewEffectAtEnd && eventBus != null && currentShapeData != null && SceneInitializer.Instance != null)
                {
                    var gridViews = SceneInitializer.Instance.GridViews;
                    GridView targetGridView = null;
                    Chessboard targetChessboard = null;
                    Vector2Int endGridPos = Vector2Int.zero;
                    
                    foreach (var gv in gridViews)
                    {
                        if (gv?.Chessboard == null) continue;
                        Vector2Int gridPos = gv.WorldToGridPosition(endPos);
                        if (gv.Chessboard.IsValidPosition(gridPos))
                        {
                            targetGridView = gv;
                            targetChessboard = gv.Chessboard;
                            endGridPos = gridPos;
                            break;
                        }
                    }

                    if (targetChessboard != null && targetGridView != null)
                    {
                        bool isValid = targetChessboard.CanPlaceShape(currentShapeData, endGridPos);
                        
                        lastPreviewGridView = targetGridView;
                        lastPreviewChessboard = targetChessboard;

                        // 1. 在网格上显示半透明预览虚影
                        Vector2Int[] offsets = currentShapeData.GetRotatedOffsets();
                        Block[] blocks = currentShapeData.Blocks;

                        // 尝试根据 ThemeManager 获取当前主题的目标方块类型
                        BlockPuzzle.Configs.BlockTypeData targetBlockType = null;
                        if (SceneInitializer.Instance.ThemeManager != null && SceneInitializer.Instance.ThemeManager.CurrentTheme != null)
                        {
                            var theme = SceneInitializer.Instance.ThemeManager.CurrentTheme;
                            if (!string.IsNullOrEmpty(theme.BlockTypeId) && SceneInitializer.Instance.LevelConfig != null && SceneInitializer.Instance.LevelConfig.BlockTypeCollection != null)
                            {
                                targetBlockType = SceneInitializer.Instance.LevelConfig.BlockTypeCollection.GetType(theme.BlockTypeId);
                            }
                        }

                        for (int i = 0; i < offsets.Length; i++)
                        {
                            Vector2Int cellPos = endGridPos + offsets[i];
                            if (targetGridView.IsValidCellPosition(cellPos))
                            {
                                CellView cellView = targetGridView.GetCellView(cellPos);
                                if (cellView != null && i < blocks.Length && blocks[i].Type != null)
                                {
                                    if (!targetChessboard.HasBlockAt(cellPos))
                                    {
                                        // 优先使用主题色类型，否则使用原方块类型
                                        cellView.ShowPreview(targetBlockType != null ? targetBlockType : blocks[i].Type);
                                    }
                                }
                            }
                        }

                        // 2. 检测会消除的行列
                        List<int> previewRows = new List<int>();
                        List<int> previewColumns = new List<int>();
                        
                        int width = targetChessboard.Config.Width;
                        int height = targetChessboard.Config.Height;
                        
                        Dictionary<int, int> rowAdditions = new Dictionary<int, int>();
                        Dictionary<int, int> colAdditions = new Dictionary<int, int>();
                        
                        foreach (var offset in offsets)
                        {
                            Vector2Int cellPos = endGridPos + offset;
                            if (targetChessboard.IsValidPosition(cellPos) && !targetChessboard.HasBlockAt(cellPos))
                            {
                                if (!rowAdditions.ContainsKey(cellPos.y)) rowAdditions[cellPos.y] = 0;
                                rowAdditions[cellPos.y]++;
                                
                                if (!colAdditions.ContainsKey(cellPos.x)) colAdditions[cellPos.x] = 0;
                                colAdditions[cellPos.x]++;
                            }
                        }
                        
                        foreach (var kvp in rowAdditions)
                        {
                            if (targetChessboard.GetRowBlockCount(kvp.Key) + kvp.Value >= width)
                                previewRows.Add(kvp.Key);
                        }
                        foreach (var kvp in colAdditions)
                        {
                            if (targetChessboard.GetColumnBlockCount(kvp.Key) + kvp.Value >= height)
                                previewColumns.Add(kvp.Key);
                        }

                        // 创建一个临时用于预览的 Shape 副本并应用主题颜色
                        Block[] previewBlocks = new Block[blocks.Length];
                        for (int i = 0; i < blocks.Length; i++)
                        {
                            previewBlocks[i] = blocks[i];
                            if (targetBlockType != null)
                            {
                                previewBlocks[i].Type = targetBlockType;
                            }
                        }
                        Shape previewShape = new Shape(previewBlocks, offsets);
                        
                        // 此时 LineClearPreviewEvent 已经直接携带了 previewShape，可以不需要这段无用的注释
                        
                        // 先派发 Shape 拖拽预览事件（确保通用反馈逻辑正确处理虚影高亮等）
                        eventBus.Publish(new ShapeDragPreviewEvent(previewShape, targetChessboard, endGridPos, isValid, null));
                        
                        // 再派发 行列消除预览事件（LineClearPreviewFeedbackPlayer 会去读取 CurrentShape 来决定是否同步颜色）
                        if (isValid)
                        {
                            eventBus.Publish(new LineClearPreviewEvent(previewRows, previewColumns, targetChessboard, previewShape));
                        }
                    }
                }

                yield return new WaitForSeconds(pauseAtEnd);
                
                // 动画准备重新循环，清除预览
                if (showPreviewEffectAtEnd)
                {
                    // 在循环移开重置时，清理由于特效变色的格子，将其变回去
                    ClearPreviewEffects();
                }
                
                // 单步动画循环播放，直到被隐藏或停止
            }
        }

        private void UpdatePositions(Vector3 position)
        {
            UpdateShapePositions(position);
            
            if (handRenderer != null)
                handRenderer.transform.position = position + handOffset;
        }

        #region 目标线框相关
        
        private void BuildOutlineSegments(GridView targetView, List<Vector2Int> cells)
        {
            outlineSegments.Clear();
            segmentCumulativeLengths.Clear();
            totalSegmentLength = 0f;

            if (targetView == null || cells == null || cells.Count == 0)
                return;

            float halfCell = targetView.CellSize * 0.5f + framePadding;
            var occupied = new HashSet<Vector2Int>(cells);

            for (int i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                Vector3 localCenter = targetView.GetCellWorldPosition(cell);
                Vector3 c = targetView.transform.TransformPoint(localCenter);

                Vector3 bl = new Vector3(c.x - halfCell, c.y - halfCell, -0.4f);
                Vector3 br = new Vector3(c.x + halfCell, c.y - halfCell, -0.4f);
                Vector3 tr = new Vector3(c.x + halfCell, c.y + halfCell, -0.4f);
                Vector3 tl = new Vector3(c.x - halfCell, c.y + halfCell, -0.4f);

                // 只保留暴露边，确保形状内部不会出现线段
                if (!occupied.Contains(cell + Vector2Int.up)) outlineSegments.Add((tl, tr));
                if (!occupied.Contains(cell + Vector2Int.right)) outlineSegments.Add((tr, br));
                if (!occupied.Contains(cell + Vector2Int.down)) outlineSegments.Add((br, bl));
                if (!occupied.Contains(cell + Vector2Int.left)) outlineSegments.Add((bl, tl));
            }
            
            OrderConnectedSegments(outlineSegments);

            float cumulative = 0f;
            for (int i = 0; i < outlineSegments.Count; i++)
            {
                cumulative += Vector3.Distance(outlineSegments[i].start, outlineSegments[i].end);
                segmentCumulativeLengths.Add(cumulative);
            }

            totalSegmentLength = cumulative;
            
            if (totalSegmentLength > Mathf.Epsilon)
            {
                dashRoot.gameObject.SetActive(true);
                RefreshDashRenderers();
            }
        }

        private static void OrderConnectedSegments(List<(Vector3 start, Vector3 end)> segments)
        {
            if (segments == null || segments.Count <= 1) return;
            
            var ordered = new List<(Vector3 start, Vector3 end)>(segments.Count);
            var used = new bool[segments.Count];
            int remaining = segments.Count;
            
            while (remaining > 0)
            {
                int idx = -1;
                for (int i = 0; i < segments.Count; i++)
                {
                    if (!used[i])
                    {
                        idx = i;
                        break;
                    }
                }
                
                if (idx < 0) break;
                
                used[idx] = true;
                remaining--;
                ordered.Add(segments[idx]);
                Vector3 tail = segments[idx].end;
                
                bool linked = true;
                while (linked)
                {
                    linked = false;
                    for (int i = 0; i < segments.Count; i++)
                    {
                        if (used[i]) continue;
                        if (!ApproximatelyPoint(segments[i].start, tail)) continue;
                        
                        used[i] = true;
                        remaining--;
                        ordered.Add(segments[i]);
                        tail = segments[i].end;
                        linked = true;
                        break;
                    }
                }
            }
            
            segments.Clear();
            segments.AddRange(ordered);
        }
        
        private static bool ApproximatelyPoint(Vector3 a, Vector3 b)
        {
            return Mathf.Abs(a.x - b.x) < 0.0001f && Mathf.Abs(a.y - b.y) < 0.0001f;
        }

        private void AnimateDashedOutline()
        {
            if (dashRoot == null || !dashRoot.gameObject.activeSelf) return;
            if (totalSegmentLength <= Mathf.Epsilon) return;
            if (Mathf.Approximately(flowSpeed, 0f)) return;

            flowOffset = Mathf.Repeat(flowOffset + flowSpeed * Time.deltaTime, totalSegmentLength);
            RefreshDashRenderers();
        }

        private void RefreshDashRenderers()
        {
            if (totalSegmentLength <= Mathf.Epsilon) return;

            float dl = Mathf.Max(0.01f, dashLength);
            float dg = Mathf.Max(0.005f, dashGap);
            float dt = Mathf.Max(0.003f, dashThickness);
            float period = dl + dg;
            int dashCount = Mathf.Max(1, Mathf.CeilToInt(totalSegmentLength / period) + 2);

            EnsureDashRendererCount(dashCount);

            for (int i = 0; i < dashCount; i++)
            {
                float midDistance = Mathf.Repeat(i * period + flowOffset, totalSegmentLength);
                SamplePointAndDirection(midDistance, out Vector3 position, out Vector3 direction, out float segLen, out float localDist);
                float targetLength = ((i & 1) == 1)
                    ? dl * Mathf.Max(1f, innerDashLengthMultiplier)
                    : dl;
                float halfAvailable = Mathf.Min(localDist, segLen - localDist);
                float clippedLength = Mathf.Min(targetLength, Mathf.Max(0f, halfAvailable * 2f));
                if (clippedLength <= 0.002f)
                {
                    dashRenderers[i].enabled = false;
                    continue;
                }

                var renderer = dashRenderers[i];
                renderer.enabled = true;
                renderer.color = (i & 1) == 0 ? Color.black : Color.white;
                renderer.transform.position = position;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                renderer.transform.localScale = new Vector3(clippedLength, dt, 1f);
            }

            for (int i = dashCount; i < dashRenderers.Count; i++)
            {
                dashRenderers[i].enabled = false;
            }
        }

        private void EnsureDashRendererCount(int targetCount)
        {
            while (dashRenderers.Count < targetCount)
            {
                var edgeObj = new GameObject($"Dash_{dashRenderers.Count}");
                edgeObj.transform.SetParent(dashRoot, false);
                var sr = edgeObj.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteUtils.GetSquareSprite();
                sr.sortingOrder = Mathf.Max(frameSortingOrder, GameplaySortingOrders.TutorialOutline);
                sr.color = (dashRenderers.Count & 1) == 0 ? Color.black : Color.white;
                sr.enabled = false;
                dashRenderers.Add(sr);
            }
        }

        private void SamplePointAndDirection(float distance, out Vector3 point, out Vector3 direction, out float segmentLength, out float localDistance)
        {
            point = Vector3.zero;
            direction = Vector3.right;
            segmentLength = 0f;
            localDistance = 0f;

            if (outlineSegments.Count == 0) return;

            float d = Mathf.Clamp(distance, 0f, totalSegmentLength);
            for (int i = 0; i < segmentCumulativeLengths.Count; i++)
            {
                float segEnd = segmentCumulativeLengths[i];
                if (d > segEnd) continue;

                float segStart = i == 0 ? 0f : segmentCumulativeLengths[i - 1];
                float segLen = Mathf.Max(0.0001f, segEnd - segStart);
                float t = Mathf.Clamp01((d - segStart) / segLen);

                var seg = outlineSegments[i];
                Vector3 a = seg.start;
                Vector3 b = seg.end;
                point = Vector3.Lerp(a, b, t);
                direction = (b - a).normalized;
                segmentLength = segLen;
                localDistance = d - segStart;
                return;
            }

            var last = outlineSegments[outlineSegments.Count - 1];
            point = last.end;
            direction = (last.end - last.start).normalized;
            segmentLength = Vector3.Distance(last.start, last.end);
            localDistance = segmentLength;
        }
        
        #endregion

        private IEnumerator ReappearAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (isPlaying)
            {
                isHidden = false;
                SetVisible(true);
                StartAnimation();
            }
            
            reappearCoroutine = null;
        }

        #endregion

        #region 事件处理

        private void OnShapePickedUp(ShapePickedUpEvent evt)
        {
            Hide();
            // 玩家拿起方块后，启动延迟重新显示计时器
            // 如果玩家放下方块但未成功放置，或者一直没有操作，引导会自动重新出现
            ShowAfterDelay();
        }

        private void OnShapePlaced(ShapePlacedEvent evt)
        {
            // 取消之前的重新显示计时器
            if (reappearCoroutine != null)
            {
                StopCoroutine(reappearCoroutine);
                reappearCoroutine = null;
            }
            
            currentPlacedSteps++;
            
            NextStep();
            ShowAfterDelay();
        }

        #endregion

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (guidanceSteps == null) return;
            
            for (int i = 0; i < guidanceSteps.Length; i++)
            {
                var step = guidanceSteps[i];
                Vector3 start = step.GetStartPosition();
                Vector3 end = step.GetEndPosition();
                
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(start, 0.2f);
                
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(end, 0.2f);
                
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(start, end);
                
                UnityEditor.Handles.Label(start + Vector3.up * 0.3f, $"Step {i} Start");
                UnityEditor.Handles.Label(end + Vector3.up * 0.3f, $"Step {i} End");
            }
        }
#endif
    }
}
