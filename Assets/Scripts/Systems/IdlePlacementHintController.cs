using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 无操作自动提示控制器
    /// 独立解耦的模块化设计，只有在 Inspector 中挂载并初始化后才会生效。
    /// </summary>
    public class IdlePlacementHintController : MonoBehaviour
    {
        [Header("提示设置")]
        [SerializeField] private float idleHintDelay = 4f;                // 无操作多久后开始提示
        [SerializeField] private float idleHintRefreshInterval = 0.8f;    // 无操作提示的刷新频率
        [SerializeField] private float idleHintFramePadding = 0.02f;      // 线框相对外边界的额外留白（世界单位）
        [SerializeField] private float idleHintDashLength = 0.08f;        // 虚线单段长度（世界单位）
        [SerializeField] private float idleHintDashGap = 0.04f;           // 虚线间隔（世界单位）
        [SerializeField] private float idleHintDashThickness = 0.033f;    // 虚线粗细（世界单位）
        [SerializeField] private float idleHintInnerDashLengthMultiplier = 1.5f; // 白色虚线段长度倍率
        [SerializeField] private float idleHintFlowSpeed = 0.8f;          // 沿边界流动速度（世界单位/秒）
        [SerializeField] private int idleHintFrameSortingOrder = 60;      // 提示线框层级

        [Header("引用")]
        [SerializeField] [Tooltip("教程引导指示器（可选，若挂载则在教程期间禁用提示）")]
        private TutorialHandIndicator tutorialHandIndicator;

        private GameSession gameSession;
        private InputHandler inputHandler;
        private BoardInteractionController interactionController;
        private List<GridView> gridViews;

        private float lastPlayerInteractionTime;
        private float lastIdleHintSearchTime;
        private GridView idleHintGridView;
        private readonly List<Vector2Int> idleHintCells = new List<Vector2Int>();
        private readonly List<GridView> cachedShapeSlotViews = new List<GridView>(8);
        private readonly List<GridView> cachedTargetGridViews = new List<GridView>(8);
        private Transform idleHintDashRoot;
        private readonly List<SpriteRenderer> idleHintDashRenderers = new List<SpriteRenderer>(64);
        private readonly List<(Vector3 start, Vector3 end)> idleHintOutlineSegments = new List<(Vector3 start, Vector3 end)>(128);
        private readonly List<float> idleHintSegmentCumulativeLengths = new List<float>(128);
        private float idleHintTotalSegmentLength;
        private float idleHintFlowOffset;
        private int idleHintOutlineSignature = int.MinValue;

        private bool isInitialized = false;

        public void Initialize(GameSession session, InputHandler input, BoardInteractionController interaction, List<GridView> views)
        {
            this.gameSession = session;
            this.inputHandler = input;
            this.interactionController = interaction;
            this.gridViews = views ?? new List<GridView>();

            if (this.inputHandler != null)
            {
                this.inputHandler.OnPointerDown += HandlePointerInteraction;
                this.inputHandler.OnPointerUp += HandlePointerInteraction;
                this.inputHandler.OnPointerDrag += HandlePointerDrag;
            }

            lastPlayerInteractionTime = Time.time;
            lastIdleHintSearchTime = Time.time;
            isInitialized = true;
        }

        private void OnDestroy()
        {
            if (inputHandler != null)
            {
                inputHandler.OnPointerDown -= HandlePointerInteraction;
                inputHandler.OnPointerUp -= HandlePointerInteraction;
                inputHandler.OnPointerDrag -= HandlePointerDrag;
            }

            if (idleHintDashRoot != null)
            {
                Destroy(idleHintDashRoot.gameObject);
            }
        }

        private void HandlePointerInteraction(Vector3 worldPosition)
        {
            RegisterPlayerInteraction();
        }

        private void HandlePointerDrag(Vector3 worldPosition, Vector3 delta)
        {
            RegisterPlayerInteraction();
        }

        private void RegisterPlayerInteraction()
        {
            lastPlayerInteractionTime = Time.time;
            lastIdleHintSearchTime = Time.time;
            ClearIdleHint();
        }

        private void Update()
        {
            if (!isInitialized || gameSession == null || gameSession.State != GameState.Playing)
            {
                ClearIdleHint();
                return;
            }

            // 教程引导期间完全关闭无操作提示，避免视觉冲突
            if (tutorialHandIndicator != null && tutorialHandIndicator.IsPlaying)
            {
                ClearIdleHint();
                return;
            }

            // 玩家正在拖动时不显示自动提示，避免和拖动预览冲突
            if (interactionController != null && interactionController.IsDraggingShape)
            {
                ClearIdleHint();
                return;
            }

            AnimateIdleHintDashedOutline();

            float now = Time.time;
            if (now - lastPlayerInteractionTime < idleHintDelay) return;
            if (now - lastIdleHintSearchTime < idleHintRefreshInterval) return;

            lastIdleHintSearchTime = now;
            TryShowIdlePlacementHint();
        }

        private void TryShowIdlePlacementHint()
        {
            if (!CollectHintCandidateViews()) 
            {
                ClearIdleHint();
                return;
            }

            for (int i = 0; i < cachedShapeSlotViews.Count; i++)
            {
                var slotView = cachedShapeSlotViews[i];
                if (slotView?.Chessboard == null || slotView.Chessboard.IsEmpty()) continue;

                var shape = ExtractFirstShapeFromSlot(slotView.Chessboard);
                if (shape == null || shape.Blocks == null || shape.Blocks.Length == 0) continue;

                for (int j = 0; j < cachedTargetGridViews.Count; j++)
                {
                    var targetView = cachedTargetGridViews[j];
                    if (targetView?.Chessboard == null) continue;

                    if (TryFindFirstPlacementPosition(targetView.Chessboard, shape, out Vector2Int placement))
                    {
                        ApplyIdleHint(targetView, shape, placement);
                        return;
                    }
                }
            }

            // 所有形状槽都不可放置，清除历史提示
            ClearIdleHint();
        }

        private bool CollectHintCandidateViews()
        {
            cachedShapeSlotViews.Clear();
            cachedTargetGridViews.Clear();

            for (int i = 0; i < gridViews.Count; i++)
            {
                var view = gridViews[i];
                var board = view?.Chessboard;
                var config = board?.Config;
                if (config == null) continue;

                if (config.AllowRemoveShape)
                {
                    cachedShapeSlotViews.Add(view);
                }

                if (config.AllowPlaceShape)
                {
                    cachedTargetGridViews.Add(view);
                }
            }

            // 形状槽按从左到右遍历
            cachedShapeSlotViews.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

            return cachedShapeSlotViews.Count > 0 && cachedTargetGridViews.Count > 0;
        }

        private Shape ExtractFirstShapeFromSlot(Chessboard board)
        {
            if (board == null || board.IsEmpty()) return null;

            Vector2Int startPos = new Vector2Int(-1, -1);
            for (int y = 0; y < board.Config.Height; y++)
            {
                for (int x = 0; x < board.Config.Width; x++)
                {
                    var p = new Vector2Int(x, y);
                    if (board.HasBlockAt(p))
                    {
                        startPos = p;
                        break;
                    }
                }

                if (startPos.x >= 0) break;
            }

            if (startPos.x < 0) return null;

            var positions = new List<Vector2Int>();
            var blocks = new List<Block>();
            int shapeId = board.GetShapeIdAt(startPos);

            if (shapeId > 0)
            {
                for (int y = 0; y < board.Config.Height; y++)
                {
                    for (int x = 0; x < board.Config.Width; x++)
                    {
                        var p = new Vector2Int(x, y);
                        if (board.GetShapeIdAt(p) != shapeId) continue;

                        var cell = board.GetCell(p);
                        if (cell?.CurrentBlock == null || !cell.CurrentBlock.Value.IsValid) continue;

                        positions.Add(p);
                        blocks.Add(cell.CurrentBlock.Value);
                    }
                }
            }
            else
            {
                var queue = new Queue<Vector2Int>();
                var visited = new HashSet<Vector2Int>();
                Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

                queue.Enqueue(startPos);
                visited.Add(startPos);

                while (queue.Count > 0)
                {
                    var cur = queue.Dequeue();
                    var cell = board.GetCell(cur);
                    if (cell?.CurrentBlock == null || !cell.CurrentBlock.Value.IsValid) continue;

                    positions.Add(cur);
                    blocks.Add(cell.CurrentBlock.Value);

                    for (int i = 0; i < dirs.Length; i++)
                    {
                        var next = cur + dirs[i];
                        if (!board.IsValidPosition(next) || visited.Contains(next) || !board.HasBlockAt(next)) continue;
                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            if (positions.Count == 0) return null;

            Vector2Int anchor = positions[0];
            Vector2Int[] offsets = new Vector2Int[positions.Count];
            for (int i = 0; i < positions.Count; i++)
            {
                offsets[i] = positions[i] - anchor;
            }

            return new Shape(blocks.ToArray(), offsets);
        }

        private bool TryFindFirstPlacementPosition(Chessboard targetBoard, Shape shape, out Vector2Int placement)
        {
            placement = Vector2Int.zero;
            if (targetBoard == null || shape == null) return false;

            for (int y = 0; y < targetBoard.Config.Height; y++)
            {
                for (int x = 0; x < targetBoard.Config.Width; x++)
                {
                    var p = new Vector2Int(x, y);
                    if (!targetBoard.CanPlaceShape(shape, p)) continue;

                    placement = p;
                    return true;
                }
            }

            return false;
        }

        private void ApplyIdleHint(GridView targetView, Shape shape, Vector2Int placement)
        {
            if (targetView == null || shape == null)
            {
                ClearIdleHint();
                return;
            }

            ClearIdleHint();

            idleHintGridView = targetView;
            var offsets = shape.GetRotatedOffsets();
            var blocks = shape.Blocks;

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2Int cellPos = placement + offsets[i];
                if (!targetView.IsValidCellPosition(cellPos)) continue;

                idleHintCells.Add(cellPos);

                var cellView = targetView.GetCellView(cellPos);
                if (cellView == null) continue;
                if (i >= blocks.Length || blocks[i].Type == null) continue;
                if (targetView.Chessboard.HasBlockAt(cellPos)) continue;
            }
            
            UpdateIdleHintDashedOutline(targetView, idleHintCells);
        }

        private void ClearIdleHint()
        {
            if (idleHintGridView != null)
            {
                for (int i = 0; i < idleHintCells.Count; i++)
                {
                    var pos = idleHintCells[i];
                    var cellView = idleHintGridView.GetCellView(pos);
                    if (cellView != null)
                    {
                        cellView.SetHighlight(false);
                    }
                }
            }

            idleHintCells.Clear();
            idleHintGridView = null;
            
            if (idleHintDashRoot != null)
            {
                idleHintDashRoot.gameObject.SetActive(false);
            }

            idleHintOutlineSegments.Clear();
            idleHintSegmentCumulativeLengths.Clear();
            idleHintTotalSegmentLength = 0f;
            idleHintOutlineSignature = int.MinValue;
        }

        private void EnsureIdleHintDashRootExists()
        {
            if (idleHintDashRoot != null) return;

            var rootObj = new GameObject("IdleHintDashOutline");
            idleHintDashRoot = rootObj.transform;
            idleHintDashRoot.gameObject.SetActive(false);
        }

        private SpriteRenderer CreateIdleHintDashRenderer(int index)
        {
            var edgeObj = new GameObject($"IdleHintDash_{index}");
            edgeObj.transform.SetParent(idleHintDashRoot, false);
            var sr = edgeObj.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteUtils.GetSquareSprite();
            sr.sortingOrder = idleHintFrameSortingOrder;
            sr.color = (index & 1) == 0 ? Color.black : Color.white;
            sr.enabled = false;
            return sr;
        }

        private void UpdateIdleHintDashedOutline(GridView targetView, List<Vector2Int> cells)
        {
            if (targetView == null || cells == null || cells.Count == 0)
            {
                if (idleHintDashRoot != null) idleHintDashRoot.gameObject.SetActive(false);
                return;
            }

            EnsureIdleHintDashRootExists();

            int newSignature = ComputeIdleHintSignature(targetView, cells);
            if (newSignature != idleHintOutlineSignature)
            {
                BuildIdleHintOutlineSegments(targetView, cells);
                idleHintOutlineSignature = newSignature;
            }

            if (idleHintTotalSegmentLength <= Mathf.Epsilon)
            {
                idleHintDashRoot.gameObject.SetActive(false);
                return;
            }

            RefreshIdleHintDashRenderers();
            idleHintDashRoot.gameObject.SetActive(true);
        }

        private int ComputeIdleHintSignature(GridView targetView, List<Vector2Int> cells)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + (targetView != null ? targetView.GetInstanceID() : 0);
                hash = hash * 31 + cells.Count;
                for (int i = 0; i < cells.Count; i++)
                {
                    hash = hash * 31 + cells[i].x;
                    hash = hash * 31 + cells[i].y;
                }
                return hash;
            }
        }

        private void BuildIdleHintOutlineSegments(GridView targetView, List<Vector2Int> cells)
        {
            idleHintOutlineSegments.Clear();
            idleHintSegmentCumulativeLengths.Clear();
            idleHintTotalSegmentLength = 0f;

            float halfCell = targetView.CellSize * 0.5f + idleHintFramePadding;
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
                if (!occupied.Contains(cell + Vector2Int.up)) idleHintOutlineSegments.Add((tl, tr));
                if (!occupied.Contains(cell + Vector2Int.right)) idleHintOutlineSegments.Add((tr, br));
                if (!occupied.Contains(cell + Vector2Int.down)) idleHintOutlineSegments.Add((br, bl));
                if (!occupied.Contains(cell + Vector2Int.left)) idleHintOutlineSegments.Add((bl, tl));
            }
            
            OrderConnectedSegments(idleHintOutlineSegments);

            float cumulative = 0f;
            for (int i = 0; i < idleHintOutlineSegments.Count; i++)
            {
                cumulative += Vector3.Distance(idleHintOutlineSegments[i].start, idleHintOutlineSegments[i].end);
                idleHintSegmentCumulativeLengths.Add(cumulative);
            }

            idleHintTotalSegmentLength = cumulative;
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

        private void AnimateIdleHintDashedOutline()
        {
            if (idleHintDashRoot == null || !idleHintDashRoot.gameObject.activeSelf) return;
            if (idleHintTotalSegmentLength <= Mathf.Epsilon) return;
            if (Mathf.Approximately(idleHintFlowSpeed, 0f)) return;

            idleHintFlowOffset = Mathf.Repeat(idleHintFlowOffset + idleHintFlowSpeed * Time.deltaTime, idleHintTotalSegmentLength);
            RefreshIdleHintDashRenderers();
        }

        private void RefreshIdleHintDashRenderers()
        {
            if (idleHintTotalSegmentLength <= Mathf.Epsilon) return;

            float dashLength = Mathf.Max(0.01f, idleHintDashLength);
            float dashGap = Mathf.Max(0.005f, idleHintDashGap);
            float dashThickness = Mathf.Max(0.003f, idleHintDashThickness);
            float period = dashLength + dashGap;
            int dashCount = Mathf.Max(1, Mathf.CeilToInt(idleHintTotalSegmentLength / period) + 2);

            EnsureIdleHintDashRendererCount(dashCount);

            for (int i = 0; i < dashCount; i++)
            {
                float midDistance = Mathf.Repeat(i * period + idleHintFlowOffset, idleHintTotalSegmentLength);
                SamplePointAndDirection(midDistance, out Vector3 position, out Vector3 direction, out float segLen, out float localDist);
                float targetLength = ((i & 1) == 1)
                    ? dashLength * Mathf.Max(1f, idleHintInnerDashLengthMultiplier)
                    : dashLength;
                float halfAvailable = Mathf.Min(localDist, segLen - localDist);
                float clippedLength = Mathf.Min(targetLength, Mathf.Max(0f, halfAvailable * 2f));
                if (clippedLength <= 0.002f)
                {
                    idleHintDashRenderers[i].enabled = false;
                    continue;
                }

                var renderer = idleHintDashRenderers[i];
                renderer.enabled = true;
                renderer.color = (i & 1) == 0 ? Color.black : Color.white;
                renderer.transform.position = position;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                renderer.transform.localScale = new Vector3(clippedLength, dashThickness, 1f);
            }

            for (int i = dashCount; i < idleHintDashRenderers.Count; i++)
            {
                idleHintDashRenderers[i].enabled = false;
            }
        }

        private void EnsureIdleHintDashRendererCount(int targetCount)
        {
            while (idleHintDashRenderers.Count < targetCount)
            {
                idleHintDashRenderers.Add(CreateIdleHintDashRenderer(idleHintDashRenderers.Count));
            }
        }

        private void SamplePointAndDirection(float distance, out Vector3 point, out Vector3 direction, out float segmentLength, out float localDistance)
        {
            point = Vector3.zero;
            direction = Vector3.right;
            segmentLength = 0f;
            localDistance = 0f;

            if (idleHintOutlineSegments.Count == 0)
            {
                return;
            }

            float d = Mathf.Clamp(distance, 0f, idleHintTotalSegmentLength);
            for (int i = 0; i < idleHintSegmentCumulativeLengths.Count; i++)
            {
                float segEnd = idleHintSegmentCumulativeLengths[i];
                if (d > segEnd) continue;

                float segStart = i == 0 ? 0f : idleHintSegmentCumulativeLengths[i - 1];
                float segLen = Mathf.Max(0.0001f, segEnd - segStart);
                float t = Mathf.Clamp01((d - segStart) / segLen);

                var seg = idleHintOutlineSegments[i];
                Vector3 a = seg.start;
                Vector3 b = seg.end;
                point = Vector3.Lerp(a, b, t);
                direction = (b - a).normalized;
                segmentLength = segLen;
                localDistance = d - segStart;
                return;
            }

            var last = idleHintOutlineSegments[idleHintOutlineSegments.Count - 1];
            point = last.end;
            direction = (last.end - last.start).normalized;
            segmentLength = Vector3.Distance(last.start, last.end);
            localDistance = segmentLength;
        }
    }
}
