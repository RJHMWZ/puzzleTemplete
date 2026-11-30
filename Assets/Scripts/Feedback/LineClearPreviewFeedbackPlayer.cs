using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Views;
using Spine.Unity;
using MechanicPuzzle.Preview;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 行列消除预览特效播放器 - 在拖动形状时显示可消除行列的预览特效
    /// </summary>
    public class LineClearPreviewFeedbackPlayer : FeedbackPlayer
    {
        [Header("特效配置")]
        // 1014 follows the client preview contract: one line uses dan,
        // multiple lines use duo, and a clear that completes all collection
        // goals uses lineclear2.  effectPrefab remains the legacy 1004 slot.
        [SerializeField] private GameObject effectPrefab;
        [SerializeField] private GameObject singleLineEffectPrefab;
        [SerializeField] private GameObject multiLineEffectPrefab;
        [SerializeField] private GameObject lineClear2EffectPrefab;
        [SerializeField] private Vector3 offset = Vector3.zero;
        [SerializeField] private Vector3 lineClear2Offset = Vector3.zero;
        
        [Header("缩放配置")]
        [SerializeField] private bool scaleWithCell = true;
        [SerializeField] private float baseScale = 1f;
        [SerializeField] private float baseScaleX = 1f;
        [SerializeField] private float baseScaleY = 1f;
        [SerializeField] private float baseCellSize = 50f;
        [SerializeField] private Vector3 lineClear2ScaleMultiplier = Vector3.one;
        [SerializeField] private int baseLineCellCount = 8;
        [SerializeField] private bool stretchToLineLength = true;
        [Range(0f, 1f)]
        [Tooltip("How much of CellSpacing is added to the preview length. Use this to fine-tune prefabs that already include edge padding.")]
        [SerializeField] private float spacingLengthWeight = 0.5f;

        [Header("棋盘边界适配")]
        [Tooltip("将客户端 Spine 预览框按当前棋盘的实际格子范围适配，避免固定倍率导致边界越界。")]
        [SerializeField] private bool fitSpinePreviewToGrid = true;
        [Tooltip("在线长方向额外保留的客户端边缘余量（以格子为单位），宽度不受影响。")]
        [SerializeField] private float lineLengthPaddingCells = 1f;
        
        [Header("同步配置")]
        [SerializeField, Tooltip("是否在预览效果中将整行/整列的方块统一变更为与当前拖拽方块相同的类型")]
        private bool syncBlockType = false;
        
        [SerializeField, Tooltip("是否启用预览特效的颜色同步逻辑，使特效颜色自动变更为与拖拽方块类型对应的颜色")]
        private bool syncEffectColor = false;
        
        // 当前显示的预览特效
        private List<GameObject> activeEffects = new List<GameObject>();
        private Queue<GameObject> effectPool = new Queue<GameObject>();
        private Dictionary<GameObject, Queue<GameObject>> effectPools = new Dictionary<GameObject, Queue<GameObject>>();
        
        // 缓存上一次的预览状态，避免重复创建
        private List<int> lastPreviewRows = new List<int>();
        private List<int> lastPreviewColumns = new List<int>();
        private GridView lastGridView;
        private Configs.BlockTypeData lastPreviewBlockType;
        private Color lastPreviewColor;
        
        // 用于恢复被修改的方块视图
        private HashSet<CellView> modifiedCellViews = new HashSet<CellView>();
        private MaterialPropertyBlock effectPropertyBlock;
        private bool resourceFallbackAttempted;

        // The dispatcher supplies the source shape and the latest board anchor
        // on LineClearPreview. Keep them for the client-equivalent target
        // calculation: a line can be completed by blocks from the dragged
        // shape even when the board cells themselves are still empty.
        private Core.Shape currentPreviewShape;
        private Vector2Int currentPreviewOrigin;
        private bool hasPreviewOrigin;

        public override void Play(FeedbackContext context)
        {
            if (context == null || context.GridView == null || !HasAnyEffectPrefab()) return;

            var previewRows = context.PreviewRows ?? new List<int>();
            var previewColumns = context.PreviewColumns ?? new List<int>();
            Core.Shape currentShape = ResolveCurrentShape(context.Shape);
            Configs.BlockTypeData currentBlockType = GetMainBlockType(currentShape);

            currentPreviewShape = currentShape;
            hasPreviewOrigin = context.GridView.Chessboard != null
                && context.GridView.Chessboard.IsValidPosition(context.GridPosition);
            if (hasPreviewOrigin)
            {
                currentPreviewOrigin = context.GridPosition;
            }

            // 检查是否与上次相同，避免重复创建
            if (IsSamePreview(previewRows, previewColumns, context.GridView, currentBlockType))
            {
                return;
            }

            // 清除旧的预览特效和恢复修改的方块
            ClearPreview();
            
            // 缓存当前状态
            lastPreviewRows.Clear();
            lastPreviewRows.AddRange(previewRows);
            lastPreviewColumns.Clear();
            lastPreviewColumns.AddRange(previewColumns);
            lastGridView = context.GridView;
            lastPreviewBlockType = currentBlockType;
            lastPreviewColor = currentBlockType != null ? GetSyncEffectColor(currentBlockType) : default;
            
            // 如果没有可消除的行列，直接返回
            if (previewRows.Count == 0 && previewColumns.Count == 0)
            {
                return;
            }
            
            if (syncBlockType && currentBlockType != null)
            {
                SyncPreviewBlocks(context.GridView, previewRows, previewColumns, currentBlockType);
            }

            int previewLineCount = previewRows.Count + previewColumns.Count;
            bool useLineClear2 = ShouldUseLineClear2Preview(context.GridView, previewRows, previewColumns);

            // Keep the WebGL diagnosis observable: the client selects dan for a
            // single line and duo only when more than one line is cleared.  A
            // stale Luna output can otherwise look identical to a runtime
            // selection bug, so log the actual event payload and prefab once per
            // changed preview while retaining the same selection contract.
            bool shouldLogPreview = Debug.isDebugBuild;
#if UNITY_LUNA
            // Keep the one-line diagnostic available in the browser build as
            // well; production WebGL builds normally report Debug.Log to the
            // browser console even when Debug.isDebugBuild is false.
            shouldLogPreview = true;
#endif
            if (shouldLogPreview)
            {
                GameObject selectedPrefab = useLineClear2
                    ? lineClear2EffectPrefab
                    : GetEffectPrefabByLineCount(previewLineCount);
                string selectedPrefabName = selectedPrefab != null ? selectedPrefab.name : "<null>";
                Debug.Log($"[LineClearPreview] rows={previewRows.Count} columns={previewColumns.Count} "
                    + $"lineCount={previewLineCount} useLineClear2={useLineClear2} "
                    + $"prefab={selectedPrefabName} skin={GetPreviewSkinName(previewLineCount)}");
            }
            
            // 生成行预览特效
            foreach (int row in previewRows)
            {
                SpawnRowEffect(context.GridView, row, context, previewLineCount, useLineClear2);
            }
            
            // 生成列预览特效
            foreach (int col in previewColumns)
            {
                SpawnColumnEffect(context.GridView, col, context, previewLineCount, useLineClear2);
            }
        }
        
        private bool IsSamePreview(List<int> rows, List<int> columns, GridView gridView, Configs.BlockTypeData blockType)
        {
            if (gridView != lastGridView) return false;
            if ((syncBlockType || syncEffectColor) && blockType != lastPreviewBlockType) return false;
            if (syncEffectColor && blockType != null && GetSyncEffectColor(blockType) != lastPreviewColor) return false;
            if (rows.Count != lastPreviewRows.Count) return false;
            if (columns.Count != lastPreviewColumns.Count) return false;
            
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != lastPreviewRows[i]) return false;
            }
            
            for (int i = 0; i < columns.Count; i++)
            {
                if (columns[i] != lastPreviewColumns[i]) return false;
            }
            
            return true;
        }

        private static Configs.BlockTypeData GetMainBlockType(Core.Shape shape)
        {
            return shape != null && shape.Blocks != null && shape.Blocks.Length > 0
                ? shape.Blocks[0].Type
                : null;
        }

        private static Core.Shape ResolveCurrentShape(Core.Shape shape)
        {
            if (shape != null) return shape;
            var interactionController = Systems.SceneInitializer.Instance?.GetComponent<Systems.BoardInteractionController>();
            return interactionController != null ? interactionController.CurrentShape : null;
        }
        
        private void SyncPreviewBlocks(GridView gridView, List<int> rows, List<int> columns, Configs.BlockTypeData blockType)
        {
            if (gridView?.Chessboard?.Config == null || blockType == null) return;
            
            int width = gridView.Chessboard.Config.Width;
            int height = gridView.Chessboard.Config.Height;
            
            HashSet<Vector2Int> positionsToSync = new HashSet<Vector2Int>();
            
            foreach (int row in rows)
            {
                for (int col = 0; col < width; col++)
                {
                    positionsToSync.Add(new Vector2Int(col, row));
                }
            }
            
            foreach (int col in columns)
            {
                for (int row = 0; row < height; row++)
                {
                    positionsToSync.Add(new Vector2Int(col, row));
                }
            }
            
            foreach (var pos in positionsToSync)
            {
                if (gridView.Chessboard.HasBlockAt(pos))
                {
                    var cellView = gridView.GetCellView(pos);
                    if (cellView != null)
                    {
                        var blockRenderer = cellView.GetBlockRenderer();
                        if (blockRenderer != null)
                        {
                            if (blockType.Sprite != null)
                            {
                                blockRenderer.sprite = blockType.Sprite;
                                                                                                                                                                                                                                                                                                     cellView.ApplyBlockRendererScale(blockRenderer, blockType.Sprite);
                                blockRenderer.color = Color.white;
                                
                                // 如果使用了自定义变白材质，需要同步更新其主贴图，防止UV错位导致视觉偏小
                                if (blockRenderer.sharedMaterial != null && blockRenderer.sharedMaterial.HasProperty("_WhiteAmount"))
                                {
                                    if (effectPropertyBlock == null) effectPropertyBlock = new MaterialPropertyBlock();
                                    blockRenderer.GetPropertyBlock(effectPropertyBlock);
                                    if (blockType.Sprite != null && blockType.Sprite.texture != null)
                                    {
                                        effectPropertyBlock.SetTexture("_MainTex", blockType.Sprite.texture);
                                    }
                                    blockRenderer.SetPropertyBlock(effectPropertyBlock);
                                }
                            }
                            else
                            {
                                var squareSprite = SpriteUtils.GetSquareSprite();
                                blockRenderer.sprite = squareSprite;                                                                                                     
                                cellView.ApplyBlockRendererScale(blockRenderer, squareSprite);
                                blockRenderer.color = blockType.Color;
                                
                                if (blockRenderer.sharedMaterial != null && blockRenderer.sharedMaterial.HasProperty("_WhiteAmount"))
                                {
                                    if (effectPropertyBlock == null) effectPropertyBlock = new MaterialPropertyBlock();
                                    blockRenderer.GetPropertyBlock(effectPropertyBlock);
                                    if (squareSprite != null && squareSprite.texture != null)
                                    {
                                        effectPropertyBlock.SetTexture("_MainTex", squareSprite.texture);
                                    }
                                    blockRenderer.SetPropertyBlock(effectPropertyBlock);
                                }
                            }
                            
                            // 同步背景精灵
                            Transform bgTransform = cellView.transform.Find("BlockBackground");
                            if (bgTransform != null)
                            {
                                var bgRenderer = bgTransform.GetComponent<SpriteRenderer>();
                                if (bgRenderer != null)
                                {
                                    if (blockType.HasBackground)
                                    {
                                        bgRenderer.sprite = blockType.BackgroundSprite;
                                        cellView.ApplyBlockRendererScale(bgRenderer, blockType.BackgroundSprite);
                                        bgRenderer.color = Color.white;
                                        bgRenderer.enabled = true;
                                    }
                                    else
                                    {
                                        bgRenderer.enabled = false;
                                    }
                                }
                            }
                            
                            modifiedCellViews.Add(cellView);
                        }
                    }
                }
            }
        }
        
        private void SpawnRowEffect(GridView gridView, int row, FeedbackContext context, int previewLineCount, bool useLineClear2)
        {
            if (gridView?.Chessboard?.Config == null) return;

            if (useLineClear2 && lineClear2EffectPrefab != null)
            {
                SpawnEffect(
                    GetRowCenterWorldPosition(gridView, row) + offset + lineClear2Offset,
                    Quaternion.identity,
                    lineClear2EffectPrefab,
                    context,
                    "stand1",
                    true,
                    0,
                    null);
                return;
            }
            
            var boardConfig = gridView.Chessboard.Config;
            float cellSize = gridView.CellSize;
            float spacing = gridView.CellSpacing;
            float step = cellSize + spacing;
            
            int width = boardConfig.Width;
            // 计算中心偏移量（与GridView.GetCellWorldPosition一致）
            float offsetY = (boardConfig.Height - 1) * step / 2f;
            
            // 行中心位置：X在棋盘中心，Y在该行位置
            float centerX = 0; // 棋盘中心
            float centerY = row * step - offsetY;
            
            Vector3 localPos = new Vector3(centerX, centerY, 0);
            Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
            
            SpawnEffect(
                worldPos,
                GetLineEffectRotation(false),
                GetEffectPrefabByLineCount(previewLineCount),
                context,
                null,
                false,
                width,
                GetPreviewSkinName(previewLineCount),
                false);
        }
        
        private void SpawnColumnEffect(GridView gridView, int col, FeedbackContext context, int previewLineCount, bool useLineClear2)
        {
            if (gridView?.Chessboard?.Config == null) return;

            if (useLineClear2 && lineClear2EffectPrefab != null)
            {
                SpawnEffect(
                    GetColumnCenterWorldPosition(gridView, col) + offset + lineClear2Offset,
                    Quaternion.identity,
                    lineClear2EffectPrefab,
                    context,
                    "stand2",
                    true,
                    0,
                    null);
                return;
            }
            
            var boardConfig = gridView.Chessboard.Config;
            float cellSize = gridView.CellSize;
            float spacing = gridView.CellSpacing;
            float step = cellSize + spacing;
            
            int height = boardConfig.Height;
            
            // 计算中心偏移量（与GridView.GetCellWorldPosition一致）
            float offsetX = (boardConfig.Width - 1) * step / 2f;
            
            // 列中心位置：X在该列位置，Y在棋盘中心
            float centerX = col * step - offsetX;
            float centerY = 0; // 棋盘中心
            
            Vector3 localPos = new Vector3(centerX, centerY, 0);
            Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
            
            // ChooseHalo is authored vertically; the client Spine strips are
            // authored horizontally. Rotate according to the selected family.
            SpawnEffect(
                worldPos,
                GetLineEffectRotation(true),
                GetEffectPrefabByLineCount(previewLineCount),
                context,
                null,
                false,
                height,
                GetPreviewSkinName(previewLineCount),
                true);
        }
        
        private void SpawnEffect(
            Vector3 position,
            Quaternion rotation,
            GameObject prefab,
            FeedbackContext context,
            string animationName,
            bool isLineClear2,
            int lineCellCount = 0,
            string previewSkinName = null,
            bool isVerticalLine = false)
        {
            if (prefab == null) return;

            var effectObj = GetFromPool(prefab);
            if (effectObj == null) return;
            
            // 修复预制体偏移：使用 worldPositionStays: true 避免 Canvas 下 SetParent(..., false) 导致物体卡在屏幕中心的 UI 坐标污染问题
            effectObj.transform.SetParent(transform, true);
            
            // 设置坐标，确保对象激活时已经在正确位置
            effectObj.transform.position = position;
            effectObj.transform.rotation = rotation;
            effectObj.transform.localScale = GetEffectScale(context, isLineClear2, lineCellCount);
            // Keep the line-clear preview below the actual dragged shape.  The
            // effect is still above board/mechanic content, while the shape's
            // DraggingBlock (360) remains the readable top layer.
            GameplaySortingOrders.ApplyToHierarchy(effectObj, GameplaySortingOrders.LineClearPreview);

            // 激活对象。Spine 的 SkeletonAnimation 在 Luna 中不能依赖
            // MonoBehaviour 默认的首帧回调来初始化；按目标项目已有的
            // MechanicSpinePlayer 链路显式初始化并播放客户端的 stand1。
            effectObj.SetActive(true);
            PrepareSpinePreview(effectObj, animationName, previewSkinName);

            // The client preview strips are authored at a fixed reference
            // size. Their serialized 1.52/1.50 tuning does not account for
            // the actual GridView scale used by this scene, so a WebGL/canvas
            // layout can make the border extend past the board. Fit the
            // rendered Spine bounds to the current line after its mesh exists.
            bool hasSpineLinePrefabs = singleLineEffectPrefab != null || multiLineEffectPrefab != null;
            if (fitSpinePreviewToGrid && hasSpineLinePrefabs && !isLineClear2 && lineCellCount > 0)
            {
                FitSpinePreviewToGrid(
                    effectObj,
                    context != null ? context.GridView : null,
                    lineCellCount,
                    isVerticalLine);
                StartCoroutine(FitSpinePreviewNextFrame(
                    effectObj,
                    context != null ? context.GridView : null,
                    lineCellCount,
                    isVerticalLine));
            }

            // SkeletonAnimation may rebuild its MeshRenderer during the first
            // enabled LateUpdate and restore the prefab's authored order (9).
            // Reapply the preview layer after explicit initialization, then
            // once more on the next frame.  This mirrors the existing
            // SpineFeedbackPlayer lifecycle and prevents a valid preview from
            // being hidden behind board blocks in WebGL.
            GameplaySortingOrders.ApplyToHierarchy(effectObj, GameplaySortingOrders.LineClearPreview);
            StartCoroutine(ReapplyPreviewSortingNextFrame(effectObj));

            Core.Shape currentShape = ResolveCurrentShape(context != null ? context.Shape : null);
            if (syncEffectColor && currentShape != null && currentShape.Blocks != null && currentShape.Blocks.Length > 0)
            {
                var blockType = currentShape.Blocks[0].Type;
                if (blockType != null)
                {
                    Color targetColor = GetSyncEffectColor(blockType);
                    if (effectPropertyBlock == null)
                    {
                        effectPropertyBlock = new MaterialPropertyBlock();
                    }
                    
                    SpriteRenderer[] renderers = effectObj.GetComponentsInChildren<SpriteRenderer>(true);
                    foreach (var renderer in renderers)
                    {
                        if (renderer == null) continue;
                        
                        renderer.GetPropertyBlock(effectPropertyBlock);
                        
                        foreach (var mat in renderer.sharedMaterials)
                        {
                            if (mat != null && mat.shader != null)
                            {
                                // The effect material is shared with other client effects.
                                // Keep its authored tint untouched and use the per-renderer
                                // vertex colour as the authoritative WebGL-safe tint.  The
                                // property block remains as a fallback for shaders which
                                // expose a dedicated tint/highlight property.
                                effectPropertyBlock.SetColor("_Color", Color.white);
                                effectPropertyBlock.SetColor("_TintColor", targetColor);
                                effectPropertyBlock.SetColor("_BaseColor", targetColor);
                                effectPropertyBlock.SetColor("_HighlightColor", targetColor);
                                effectPropertyBlock.SetColor("_EmissionColor", targetColor);
                                renderer.color = targetColor;
                            }
                        }
                        
                        renderer.SetPropertyBlock(effectPropertyBlock);
                    }

                    ApplyEffectColor(effectObj, targetColor);
                }
            }
            else
            {
#if UNITY_EDITOR
                SpriteRenderer[] renderers = effectObj.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var renderer in renderers)
                {
                    if (renderer != null)
                    {
                        renderer.SetPropertyBlock(null);
                    }
                }
#endif
            }
            
            // 强制重置并播放粒子系统，解决对象池复用时粒子由于 Simulation Space=World 遗留在原点或旧位置的 Bug
            var pss = effectObj.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in pss)
            {
                ps.Clear();
                ps.Play();
            }
            
            activeEffects.Add(effectObj);
        }

        private Vector3 GetRowCenterWorldPosition(GridView gridView, int row)
        {
            int width = gridView.Chessboard.Config.Width;
            Vector3 left = gridView.GetCellWorldPosition(new Vector2Int(0, row));
            Vector3 right = gridView.GetCellWorldPosition(new Vector2Int(width - 1, row));
            return gridView.transform.TransformPoint((left + right) * 0.5f);
        }

        private Vector3 GetColumnCenterWorldPosition(GridView gridView, int column)
        {
            int height = gridView.Chessboard.Config.Height;
            Vector3 bottom = gridView.GetCellWorldPosition(new Vector2Int(column, 0));
            Vector3 top = gridView.GetCellWorldPosition(new Vector2Int(column, height - 1));
            return gridView.transform.TransformPoint((bottom + top) * 0.5f);
        }

        private bool HasAnyEffectPrefab()
        {
            return effectPrefab != null
                || singleLineEffectPrefab != null
                || multiLineEffectPrefab != null
                || lineClear2EffectPrefab != null
                || ResolveEffectPrefab() != null;
        }

        private GameObject GetEffectPrefabByLineCount(int previewLineCount)
        {
            GameObject single = singleLineEffectPrefab != null
                ? singleLineEffectPrefab
                : ResolveEffectPrefab();
            GameObject multi = multiLineEffectPrefab != null ? multiLineEffectPrefab : single;
            return previewLineCount <= 1 ? single : multi;
        }

        private Quaternion GetLineEffectRotation(bool isVerticalLine)
        {
            bool authoredVertically = singleLineEffectPrefab == null && multiLineEffectPrefab == null;
            return Quaternion.Euler(0f, 0f, authoredVertically == isVerticalLine ? 0f : 90f);
        }

        private static string GetPreviewSkinName(int previewLineCount)
        {
            return previewLineCount <= 1 ? "danxiao" : "duoxiao";
        }

        /// <summary>
        /// 将 Spine 预览框适配到当前棋盘的真实行/列包围范围。
        /// 预制体本身是按客户端参考尺寸制作的，不能直接把场景中的
        /// baseScaleX/baseScaleY 当作当前棋盘的世界单位缩放。
        /// </summary>
        private void FitSpinePreviewToGrid(
            GameObject effectObj,
            GridView gridView,
            int lineCellCount,
            bool isVerticalLine)
        {
            if (effectObj == null || gridView?.Chessboard?.Config == null || lineCellCount <= 0)
            {
                return;
            }

            if (!TryGetPreviewWorldBounds(effectObj, out Bounds renderedBounds))
            {
                return;
            }

            bool vertical = isVerticalLine;
            Vector2Int firstCell = Vector2Int.zero;
            Vector2Int lastCell = vertical
                ? new Vector2Int(0, lineCellCount - 1)
                : new Vector2Int(lineCellCount - 1, 0);

            Vector3 firstWorld = gridView.transform.TransformPoint(
                gridView.GetCellWorldPosition(firstCell));
            Vector3 lastWorld = gridView.transform.TransformPoint(
                gridView.GetCellWorldPosition(lastCell));
            float centerDistance = Vector3.Distance(firstWorld, lastWorld);

            float cellSize = Mathf.Max(0.0001f, gridView.CellSize);
            Vector3 lengthCellVector = gridView.transform.TransformVector(
                vertical ? new Vector3(0f, cellSize, 0f) : new Vector3(cellSize, 0f, 0f));
            float targetLength = centerDistance + lengthCellVector.magnitude
                + Mathf.Max(0f, lineLengthPaddingCells) * lengthCellVector.magnitude;

            float currentLength = vertical ? renderedBounds.size.y : renderedBounds.size.x;
            if (currentLength <= Mathf.Epsilon || targetLength <= Mathf.Epsilon)
            {
                return;
            }

            // Keep the authored width/glow ratio intact.  Scaling the two
            // axes independently makes the client frame collapse into a thin
            // line; the correct operation is a uniform ratio based on the
            // line-length axis.
            float lengthScale = targetLength / currentLength;
            Vector3 currentScale = effectObj.transform.localScale;
            effectObj.transform.localScale = new Vector3(
                currentScale.x * lengthScale,
                currentScale.y * lengthScale,
                currentScale.z);

#if UNITY_EDITOR || UNITY_LUNA
            Debug.Log($"[LineClearPreview] fit={(isVerticalLine ? "column" : "row")} "
                + $"cells={lineCellCount} rendered={renderedBounds.size} "
                + $"targetLength={targetLength:F4} ratio={lengthScale:F4} "
                + $"scale={effectObj.transform.localScale}");
#endif
        }

        private static bool TryGetPreviewWorldBounds(GameObject effectObj, out Bounds bounds)
        {
            bounds = default;
            if (effectObj == null)
            {
                return false;
            }

            bool hasBounds = false;
            Renderer[] renderers = effectObj.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || renderer is ParticleSystemRenderer)
                {
                    continue;
                }

                Bounds rendererBounds = renderer.bounds;
                if (rendererBounds.size.sqrMagnitude <= Mathf.Epsilon)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = rendererBounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(rendererBounds);
                }
            }

            return hasBounds;
        }

        private System.Collections.IEnumerator FitSpinePreviewNextFrame(
            GameObject effectObj,
            GridView gridView,
            int lineCellCount,
            bool isVerticalLine)
        {
            yield return null;
            if (fitSpinePreviewToGrid && effectObj != null && effectObj.activeInHierarchy)
            {
                FitSpinePreviewToGrid(effectObj, gridView, lineCellCount, isVerticalLine);
            }
        }

        private bool ShouldUseLineClear2Preview(GridView gridView, List<int> rows, List<int> columns)
        {
            if (lineClear2EffectPrefab == null || gridView?.Chessboard == null)
            {
                return false;
            }

            var tracker = Systems.SceneInitializer.Instance?.Session?.CollectionTracker;
            if (tracker == null || tracker.IsAllCompleted())
            {
                return false;
            }

            var collectedCounts = CountPreviewCollectedTargets(gridView, rows, columns);
            if (collectedCounts.Count == 0)
            {
                return false;
            }

            foreach (var progress in tracker.GetAllProgress())
            {
                int collectedCount = collectedCounts.TryGetValue(progress.typeId, out int count) ? count : 0;
                if (progress.current + collectedCount < progress.required)
                {
                    return false;
                }
            }

            return tracker.GoalCount > 0;
        }

        private Dictionary<string, int> CountPreviewCollectedTargets(GridView gridView, List<int> rows, List<int> columns)
        {
            var result = new Dictionary<string, int>();
            var countedPositions = new HashSet<Vector2Int>();
            var chessboard = gridView.Chessboard;

            if (rows != null)
            {
                int width = chessboard.Config.Width;
                foreach (int row in rows)
                {
                    for (int x = 0; x < width; x++)
                    {
                        AddBoardBlockTargetCount(chessboard, new Vector2Int(x, row), countedPositions, result);
                    }
                }
            }

            if (columns != null)
            {
                int height = chessboard.Config.Height;
                foreach (int column in columns)
                {
                    for (int y = 0; y < height; y++)
                    {
                        AddBoardBlockTargetCount(chessboard, new Vector2Int(column, y), countedPositions, result);
                    }
                }
            }

            // Match the client implementation: count valid blocks from the
            // shape being dragged when they land on one of the previewed
            // rows/columns. These blocks are not in the chessboard yet, so
            // omitting them prevents lineclear2 from ever being selected for
            // the final collecting move.
            if (currentPreviewShape?.Blocks != null && hasPreviewOrigin)
            {
                Vector2Int[] offsets = currentPreviewShape.GetRotatedOffsets();
                int blockCount = Mathf.Min(offsets.Length, currentPreviewShape.Blocks.Length);
                for (int i = 0; i < blockCount; i++)
                {
                    var block = currentPreviewShape.Blocks[i];
                    if (!block.IsValid || block.Type == null)
                    {
                        continue;
                    }

                    Vector2Int position = currentPreviewOrigin + offsets[i];
                    bool clearsRow = rows != null && rows.Contains(position.y);
                    bool clearsColumn = columns != null && columns.Contains(position.x);
                    if (!chessboard.IsValidPosition(position)
                        || (!clearsRow && !clearsColumn)
                        || !countedPositions.Add(position))
                    {
                        continue;
                    }

                    string typeId = block.Type.TypeId;
                    if (!string.IsNullOrEmpty(typeId))
                    {
                        result.TryGetValue(typeId, out int current);
                        result[typeId] = current + 1;
                    }
                }
            }

            return result;
        }

        private void AddBoardBlockTargetCount(
            Core.Chessboard chessboard,
            Vector2Int position,
            HashSet<Vector2Int> countedPositions,
            Dictionary<string, int> counts)
        {
            if (!chessboard.IsValidPosition(position) || !countedPositions.Add(position))
            {
                return;
            }

            var cell = chessboard.GetCell(position);
            if (cell?.CurrentBlock == null || !cell.CurrentBlock.Value.IsValid || cell.CurrentBlock.Value.Type == null)
            {
                return;
            }

            string typeId = cell.CurrentBlock.Value.Type.TypeId;
            if (!string.IsNullOrEmpty(typeId))
            {
                counts.TryGetValue(typeId, out int current);
                counts[typeId] = current + 1;
            }
        }

        private System.Collections.IEnumerator ReapplyPreviewSortingNextFrame(GameObject effectObj)
        {
            yield return null;

            if (effectObj != null && effectObj.activeInHierarchy)
            {
                GameplaySortingOrders.ApplyToHierarchy(effectObj, GameplaySortingOrders.LineClearPreview);
            }
        }

        private static void PrepareSpinePreview(GameObject effectObj, string animationName, string previewSkinName)
        {
            if (effectObj == null)
            {
                return;
            }

            SkeletonAnimation skeleton = effectObj.GetComponentInChildren<SkeletonAnimation>(true);
            if (skeleton == null)
            {
                return;
            }

            // dan Preview 的 SkeletonAnimation 在根节点；对嵌套预制体也
            // 将适配器挂到真正的 SkeletonAnimation 节点，避免 RequireComponent
            // 在错误的根节点再创建一个空 SkeletonAnimation。
            MechanicSpinePlayer player = skeleton.GetComponent<MechanicSpinePlayer>();
            if (player == null)
            {
                player = skeleton.gameObject.AddComponent<MechanicSpinePlayer>();
            }

            player.SetSortingOrder(GameplaySortingOrders.LineClearPreview);
#if UNITY_LUNA
            // block_tips1 使用了 Additive 子材质；Luna 若未保留该 blend
            // variant 会整段透明，沿用项目已有的 WebGL 安全替换路径。
            player.SetLunaBlendModeFallback(true);
#endif
            string animation = string.IsNullOrEmpty(animationName) ? "stand1" : animationName;
            MechanicSpineEffectAdapter oneShot = skeleton.GetComponent<MechanicSpineEffectAdapter>();
            if (oneShot != null)
            {
                oneShot.Play(animation);
            }
            else
            {
                player.Play(animation, true);
            }

            // The imported prefabs carry the client skin in
            // SkeletonAnimation.initialSkinName.  Reapply the exact skin chosen
            // from the client line-count contract instead of inferring it from
            // a pooled GameObject name.  The latter is not a stable source in
            // Luna, where a pooled clone can have a rewritten name.
            if (string.IsNullOrEmpty(animationName) && !string.IsNullOrEmpty(previewSkinName))
            {
                // Keep deferred Spine initialization/rebuilds on the same skin
                // as the explicit client selection below.
                skeleton.initialSkinName = previewSkinName;
                bool applied = player.SetSkin(previewSkinName);
#if UNITY_EDITOR || UNITY_LUNA
                string actualSkin = skeleton.Skeleton?.Skin != null
                    ? skeleton.Skeleton.Skin.Name
                    : "<null>";
                Debug.Log($"[LineClearPreview] skin={previewSkinName} applied={applied} actual={actualSkin} prefab={effectObj.name}");
#endif
            }

            // Do not leave the first mesh build to SkeletonAnimation.LateUpdate.
            // In the browser runtime a freshly-instantiated Spine object can be
            // rendered once before that callback has produced its mesh, which
            // makes the preview look as if it was never spawned.  The client
            // line-clear player uses this same explicit initialization/update
            // sequence for pooled Spine effects.
            if (!skeleton.valid)
            {
                skeleton.Initialize(false);
            }
            if (skeleton.valid)
            {
                skeleton.Update(0f);
                skeleton.LateUpdate();
                GameplaySortingOrders.ApplyToHierarchy(
                    effectObj,
                    GameplaySortingOrders.LineClearPreview);
            }
        }

        private static void ApplyEffectColor(GameObject effectObj, Color targetColor)
        {
            var renderers = effectObj.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;

                // Renderer.color is the per-instance tint that survives WebGL builds.
                // Do not reset it to white after the property-block pass above: that was
                // the reason the preview stayed white when the shared material clone was
                // unavailable in the browser runtime.
                renderer.color = targetColor;
#if UNITY_EDITOR
                renderer.SetPropertyBlock(null);
#endif
            }
        }

        private Color GetSyncEffectColor(Configs.BlockTypeData blockType)
        {
            if (blockType == null) return Color.white;

            // SyncEffectColor follows the colour authored on the active level's
            // BlockTypeCollection.  ExternalBlockTypeResolver supplies the same value
            // and only falls back for an unconfigured built-in type.  Registry IDs such
            // as 1_1 are visual IDs, however, so recover their Normal palette entry when
            // an older path handed the feedback system a white BlockTypeData.
            Color displayColor = Systems.ExternalBlockTypeResolver.GetDisplayColor(blockType);
            if (!IsUnspecifiedColor(displayColor))
            {
                return displayColor;
            }

            if (TryParseNormalRegistryId(blockType.TypeId, out int variant))
            {
                var collection = Systems.SceneInitializer.Instance?.LevelConfig?.BlockTypeCollection;
                var configured = FindConfiguredNormalPaletteType(collection, variant);
                if (configured != null && !IsUnspecifiedColor(configured.Color))
                {
                    return configured.Color;
                }
            }

            return displayColor;
        }

        private static readonly string[][] SyncNormalPaletteTypeIds =
        {
            // MechanicVisualRegistry / ChallengeLevel editor order:
            // yellow, green, purple, skyblue, blue, orange, red.
            // This table is only used when a feedback block carries a legacy
            // registry id such as 1_2; ordinary 1004 blocks use their named
            // BlockTypeId and therefore keep the native template path.
            new[] { "Yellow", "yellow", "huang" },
            new[] { "Green", "green", "lv" },
            new[] { "Purple", "Purpel", "purple", "purpel", "zi", "pur" },
            new[] { "Skyblue", "Cyan", "skyblue", "cyan", "qing" },
            new[] { "Blue", "blue", "lan" },
            new[] { "Orange", "orange", "cheng" },
            new[] { "Red", "red", "hong" }
        };

        private static bool TryParseNormalRegistryId(string typeId, out int variant)
        {
            variant = 0;
            if (string.IsNullOrEmpty(typeId)) return false;

            string[] parts = typeId.Split('_');
            if (parts.Length == 2 && parts[0] == "1" && int.TryParse(parts[1], out variant))
            {
                return variant >= 1 && variant <= SyncNormalPaletteTypeIds.Length;
            }

            if (typeId.StartsWith("Normal_", System.StringComparison.OrdinalIgnoreCase))
            {
                string suffix = typeId.Substring("Normal_".Length);
                if (int.TryParse(suffix, out variant))
                {
                    return variant >= 1 && variant <= SyncNormalPaletteTypeIds.Length;
                }
            }

            return false;
        }

        private static Configs.BlockTypeData FindConfiguredNormalPaletteType(
            Configs.BlockTypeCollection collection,
            int variant)
        {
            int index = variant - 1;
            if (index < 0 || index >= SyncNormalPaletteTypeIds.Length)
            {
                return null;
            }

            string[] aliases = SyncNormalPaletteTypeIds[index];
            if (collection != null)
            {
                for (int i = 0; i < aliases.Length; i++)
                {
                    Configs.BlockTypeData type = collection.GetType(aliases[i]);
                    if (type != null && !IsUnspecifiedColor(type.Color))
                    {
                        return type;
                    }
                }
            }

            // If the active collection omits a valid legacy colour (for example
            // Orange), reuse the protocol fallback without loading another
            // collection into the WebGL package.
            Color fallbackColor = Systems.ExternalBlockTypeResolver.GetDisplayColor(
                new Configs.BlockTypeData { TypeId = aliases[0] });
            return IsUnspecifiedColor(fallbackColor)
                ? null
                : new Configs.BlockTypeData { TypeId = aliases[0], Color = fallbackColor };
        }

        private static bool IsUnspecifiedColor(Color color)
        {
            return Mathf.Approximately(color.r, 1f)
                && Mathf.Approximately(color.g, 1f)
                && Mathf.Approximately(color.b, 1f)
                && Mathf.Approximately(color.a, 1f);
        }
        
        private Vector3 GetEffectScale(FeedbackContext context, bool isLineClear2, int lineCellCount)
        {
            float legacyScale = GetLegacyEffectScale(context);
            // Keep the imported client proportions.  The old 1004 field uses a
            // scalar and optionally stretches along the authored line axis.
            if (singleLineEffectPrefab == null && multiLineEffectPrefab == null && !isLineClear2)
            {
                float lengthScale = GetLineLengthScale(context != null ? context.GridView : null, lineCellCount);
                return new Vector3(legacyScale, legacyScale * lengthScale, legacyScale);
            }

            if (!scaleWithCell)
            {
                return isLineClear2
                    ? Vector3.Scale(new Vector3(baseScaleX, baseScaleY, 1f), lineClear2ScaleMultiplier)
                    : new Vector3(baseScaleX, baseScaleY, 1f);
            }

            float currentCellSize = baseCellSize;
            if (context?.GridView != null)
            {
                currentCellSize = context.GridView.CellSize * 100f;
            }

            float baseCellSizeValue = baseCellSize > 0f ? baseCellSize : 50f;
            float scaleFactor = currentCellSize / baseCellSizeValue;
            Vector3 clientScale = new Vector3(baseScaleX * scaleFactor, baseScaleY * scaleFactor, 1f);
            return isLineClear2 ? Vector3.Scale(clientScale, lineClear2ScaleMultiplier) : clientScale;
        }

        private float GetLegacyEffectScale(FeedbackContext context)
        {
            if (!scaleWithCell) return baseScale;

            float currentCellSize = baseCellSize;
            if (context?.GridView != null)
            {
                currentCellSize = context.GridView.CellSize * 100f;
            }
            
            float baseCellSizeValue = baseCellSize > 0 ? baseCellSize : 50f;
            return baseScale * (currentCellSize / baseCellSizeValue);
        }

        private float GetLineLengthScale(GridView gridView, int lineCellCount)
        {
            if (!stretchToLineLength) return 1f;

            int count = Mathf.Max(1, lineCellCount);
            int referenceCount = Mathf.Max(1, baseLineCellCount);
            float cellSize = gridView != null ? Mathf.Max(0.0001f, gridView.CellSize) : 1f;
            float spacing = gridView != null ? Mathf.Max(0f, gridView.CellSpacing) : 0f;
            float targetSpan = count * cellSize +
                               (count - 1) * spacing * Mathf.Clamp01(spacingLengthWeight);
            float authoredSpanAtCurrentCellSize = referenceCount * cellSize;
            return targetSpan / authoredSpanAtCurrentCellSize;
        }
        
        /// <summary>
        /// 清除所有预览特效
        /// </summary>
        public void ClearPreview()
        {
            ClearActiveEffects();
            RestoreModifiedCellViews();
            lastPreviewRows.Clear();
            lastPreviewColumns.Clear();
            lastGridView = null;
            lastPreviewBlockType = null;
            lastPreviewColor = default;
        }
        
        private void RestoreModifiedCellViews()
        {
            foreach (var cellView in modifiedCellViews)
            {
                if (cellView != null)
                {
                    // 1. 恢复方块基础视图（此时会重置 sprite 等基础属性）
                    cellView.UpdateView();
                    
                    // 2. 如果方块使用了自定义材质，我们需要同步恢复 _MainTex，避免传入 null 导致 WebGL 崩溃
                    var blockRenderer = cellView.GetBlockRenderer();
                    if (blockRenderer != null && blockRenderer.sharedMaterial != null && blockRenderer.sharedMaterial.HasProperty("_WhiteAmount"))
                    {
                        MaterialPropertyBlock restoreBlock = new MaterialPropertyBlock();
                        blockRenderer.GetPropertyBlock(restoreBlock);
                        if (blockRenderer.sprite != null && blockRenderer.sprite.texture != null)
                        {
                            restoreBlock.SetTexture("_MainTex", blockRenderer.sprite.texture);
                        }
                        blockRenderer.SetPropertyBlock(restoreBlock);
                    }
                }
            }
            modifiedCellViews.Clear();
        }
        
        private void ClearActiveEffects()
        {
            foreach (var effect in activeEffects)
            {
                if (effect != null)
                {
                    ReturnToPool(effect);
                }
            }
            activeEffects.Clear();
        }
        
        #region 对象池
        private sealed class PrefabIdentifier : MonoBehaviour
        {
            public GameObject OriginalPrefab;
        }

        private GameObject GetFromPool(GameObject prefab)
        {
            if (prefab == null) return null;

            if (!effectPools.TryGetValue(prefab, out Queue<GameObject> pool))
            {
                pool = new Queue<GameObject>();
                effectPools[prefab] = pool;
            }

            while (pool.Count > 0)
            {
                GameObject obj = pool.Dequeue();
                if (obj != null)
                {
                    obj.SetActive(false);
                    return obj;
                }
            }

            GameObject instance = Instantiate(prefab, transform);
            PrefabIdentifier identifier = instance.GetComponent<PrefabIdentifier>();
            if (identifier == null)
            {
                identifier = instance.AddComponent<PrefabIdentifier>();
            }
            identifier.OriginalPrefab = prefab;
            return instance;
        }

        private GameObject ResolveEffectPrefab()
        {
            GameObject candidate = effectPrefab != null ? effectPrefab : singleLineEffectPrefab;
            SkeletonAnimation candidateSkeleton = null;
            if (candidate != null)
            {
                // A scene reference can survive Luna serialization while the
                // nested Spine SkeletonDataAsset is missing from the bundle.
                // Keep non-Spine legacy prefabs (1004) untouched, but fall back
                // for a Spine preview whose data reference was stripped.
                candidateSkeleton = candidate.GetComponentInChildren<SkeletonAnimation>(true);
                if (candidateSkeleton == null || candidateSkeleton.skeletonDataAsset != null)
                {
                    return candidate;
                }
            }

            if (resourceFallbackAttempted)
            {
                return null;
            }

            resourceFallbackAttempted = true;
            // The scene normally carries the serialized GUID.  This fallback
            // covers a Luna scene bundle that retained the component but lost
            // the external prefab reference; the client prefab now lives under
            // Resources so the same GUID closure is available to Resources.Load.
            GameObject resourcePrefab = Resources.Load<GameObject>("Effect prefabs/Preview/dan Preview");
            if (resourcePrefab != null)
            {
                effectPrefab = resourcePrefab;
                if (singleLineEffectPrefab == null)
                {
                    singleLineEffectPrefab = resourcePrefab;
                }
                return resourcePrefab;
            }

            // A non-Spine legacy prefab is still a valid 1004 fallback.  A
            // Spine prefab with a stripped SkeletonDataAsset must not be
            // instantiated, otherwise the browser silently shows nothing.
            return candidateSkeleton == null ? candidate : null;
        }
        
        private void ReturnToPool(GameObject instance)
        {
            if (instance == null) return;

            PrefabIdentifier identifier = instance.GetComponent<PrefabIdentifier>();
            GameObject prefab = identifier != null ? identifier.OriginalPrefab : effectPrefab;
            if (prefab == null)
            {
                Destroy(instance);
                return;
            }
            
#if UNITY_EDITOR
            // 仅在编辑器下清理颜色同步效果，方便开发时动态开关参数。
            // Playworks/WebGL 环境下由于 emptyPropertyBlock 会导致底层引擎丢失 Shader 默认属性，
            // 且 WebGL 中参数是静态的（要么一直开要么一直关），所以我们在 WebGL 回收时不调用 SetPropertyBlock(null)，
            // 避免因兼容性问题造成“后续 shader 改变”。
            SpriteRenderer[] renderers = instance.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.SetPropertyBlock(null);
                }
            }
#endif
            
            if (!effectPools.TryGetValue(prefab, out Queue<GameObject> pool))
            {
                pool = new Queue<GameObject>();
                effectPools[prefab] = pool;
            }

            instance.SetActive(false);
            pool.Enqueue(instance);
        }
        
        public void ClearPool()
        {
            ClearActiveEffects();
            
            while (effectPool.Count > 0)
            {
                var obj = effectPool.Dequeue();
                if (obj != null) Destroy(obj);
            }

            foreach (Queue<GameObject> pool in effectPools.Values)
            {
                while (pool.Count > 0)
                {
                    GameObject obj = pool.Dequeue();
                    if (obj != null) Destroy(obj);
                }
            }
            effectPools.Clear();
        }
        
        #endregion
        
        private void OnDestroy()
        {
            ClearPool();
        }
    }
}
