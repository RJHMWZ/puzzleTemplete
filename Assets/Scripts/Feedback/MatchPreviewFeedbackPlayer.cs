using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Views;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 通用消除预览高亮播放器
    /// 在拖动形状时，检测并高亮所有将要消除的方块（变白效果）
    /// 支持所有类型的消除规则（行、列、区块等）
    /// 同时高亮棋盘上的方块和拖动中的方块
    /// </summary>
    public class MatchPreviewFeedbackPlayer : FeedbackPlayer
    {
        [Header("材质设置")]
        [Tooltip("预先创建的变白材质（Luna/WebGL需要提前创建）")]
        [SerializeField] private Material preCreatedWhiteMaterial;
        
        [Header("高亮设置")]
        [Tooltip("变白强度（0=原色，1=纯白）")]
        [Range(0f, 1f)]
        [SerializeField] private float whiteIntensity = 0.6f;
        
        [Header("区块消除设置")]
        [Tooltip("是否检测区块消除（3x3等）")]
        [SerializeField] private bool detectBlockClear = true;
        
        [Tooltip("区块宽度")]
        [SerializeField] private int blockWidth = 3;
        
        [Tooltip("区块高度")]
        [SerializeField] private int blockHeight = 3;
        
        // 棋盘上高亮的格子
        private HashSet<Vector2Int> highlightedPositions = new HashSet<Vector2Int>();
        private Dictionary<Vector2Int, SpriteRenderer> highlightedRenderers = new Dictionary<Vector2Int, SpriteRenderer>();
        private Dictionary<Vector2Int, Material> originalMaterials = new Dictionary<Vector2Int, Material>();
        private GridView currentGridView;
        
        // 拖动形状中高亮的方块
        private List<SpriteRenderer> highlightedShapeRenderers = new List<SpriteRenderer>();
        private List<Material> originalShapeMaterials = new List<Material>();
        
        // 缓存上一次的预览状态
        private HashSet<Vector2Int> lastPreviewPositions = new HashSet<Vector2Int>();
        
        // 变白材质
        private Material whiteMaterial;
        private static readonly int WhiteAmountProperty = Shader.PropertyToID("_WhiteAmount");
        
        private void Awake()
        {
            CreateWhiteMaterial();
        }
        
        private void CreateWhiteMaterial()
        {
            // 优先使用预先创建的材质（Luna/WebGL兼容）
            if (preCreatedWhiteMaterial != null)
            {
                whiteMaterial = preCreatedWhiteMaterial;
                return;
            }
            
            // 回退：尝试动态创建（仅在Editor或原生平台有效）
            Shader whiteShader = Shader.Find("Custom/SpriteWhite");
            if (whiteShader != null)
            {
                whiteMaterial = new Material(whiteShader);
            }
            else
            {
                Debug.LogWarning("[MatchPreviewFeedbackPlayer] Custom/SpriteWhite shader not found, and no preCreatedWhiteMaterial assigned. Preview highlight will not work.");
                whiteMaterial = new Material(Shader.Find("Sprites/Default"));
            }
        }
        
        public override bool CanPlay(FeedbackContext context)
        {
            if (context == null) return false;
            
            return context.EventType == GameEventType.ShapeDragPreview ||
                   context.EventType == GameEventType.ShapePlaced ||
                   context.EventType == GameEventType.ShapeDropCancelled;
        }
        
        public override void Play(FeedbackContext context)
        {
            if (context == null) return;
            
            switch (context.EventType)
            {
                case GameEventType.ShapeDragPreview:
                    HandleDragPreview(context);
                    break;
                    
                case GameEventType.ShapePlaced:
                case GameEventType.ShapeDropCancelled:
                    ClearHighlights();
                    break;
            }
        }
        
        private void HandleDragPreview(FeedbackContext context)
        {
            if (context.Chessboard == null || context.Shape == null || !context.IsValidPlacement)
            {
                ClearHighlights();
                return;
            }
            
            var gridView = context.GridView;
            if (gridView == null)
            {
                ClearHighlights();
                return;
            }
            
            // 找出所有将要消除的位置
            var matchPositions = SimulateAndFindMatches(context.Chessboard, context.Shape, context.GridPosition);
            
            if (IsSamePreview(matchPositions, gridView))
                return;
            
            // 更新棋盘上的高亮
            UpdateHighlights(gridView, context.Shape, context.GridPosition, matchPositions, context.DragShapeView);
        }
        
        private HashSet<Vector2Int> SimulateAndFindMatches(Chessboard chessboard, Shape shape, Vector2Int position)
        {
            var result = new HashSet<Vector2Int>();
            
            if (chessboard?.Config == null || shape == null)
                return result;
            
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            
            // 模拟放置后的占用状态
            var tempOccupied = new HashSet<Vector2Int>();
            
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var cell = chessboard.Cells[x, y];
                    if (cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
                    {
                        tempOccupied.Add(new Vector2Int(x, y));
                    }
                }
            }
            
            Vector2Int[] offsets = shape.GetRotatedOffsets();
            foreach (var offset in offsets)
            {
                var pos = position + offset;
                if (chessboard.IsValidPosition(pos))
                {
                    tempOccupied.Add(pos);
                }
            }
            
            // 检查行
            for (int y = 0; y < height; y++)
            {
                if (IsRowFull(chessboard, tempOccupied, y, width))
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (chessboard.Cells[x, y].State != CellState.Unavailable)
                            result.Add(new Vector2Int(x, y));
                    }
                }
            }
            
            // 检查列
            for (int x = 0; x < width; x++)
            {
                if (IsColumnFull(chessboard, tempOccupied, x, height))
                {
                    for (int y = 0; y < height; y++)
                    {
                        if (chessboard.Cells[x, y].State != CellState.Unavailable)
                            result.Add(new Vector2Int(x, y));
                    }
                }
            }
            
            // 检查区块
            if (detectBlockClear)
            {
                int blocksX = width / blockWidth;
                int blocksY = height / blockHeight;
                
                for (int bx = 0; bx < blocksX; bx++)
                {
                    for (int by = 0; by < blocksY; by++)
                    {
                        if (IsBlockFull(chessboard, tempOccupied, bx, by))
                        {
                            int startX = bx * blockWidth;
                            int startY = by * blockHeight;
                            
                            for (int x = startX; x < startX + blockWidth; x++)
                            {
                                for (int y = startY; y < startY + blockHeight; y++)
                                {
                                    if (chessboard.IsValidPosition(new Vector2Int(x, y)) &&
                                        chessboard.Cells[x, y].State != CellState.Unavailable)
                                    {
                                        result.Add(new Vector2Int(x, y));
                                    }
                                }
                            }
                        }
                    }
                }
            }
            
            return result;
        }
        
        private bool IsRowFull(Chessboard chessboard, HashSet<Vector2Int> occupied, int y, int width)
        {
            for (int x = 0; x < width; x++)
            {
                if (chessboard.Cells[x, y].State == CellState.Unavailable) continue;
                if (!occupied.Contains(new Vector2Int(x, y))) return false;
            }
            return true;
        }
        
        private bool IsColumnFull(Chessboard chessboard, HashSet<Vector2Int> occupied, int x, int height)
        {
            for (int y = 0; y < height; y++)
            {
                if (chessboard.Cells[x, y].State == CellState.Unavailable) continue;
                if (!occupied.Contains(new Vector2Int(x, y))) return false;
            }
            return true;
        }
        
        private bool IsBlockFull(Chessboard chessboard, HashSet<Vector2Int> occupied, int blockX, int blockY)
        {
            int startX = blockX * blockWidth;
            int startY = blockY * blockHeight;
            
            for (int x = startX; x < startX + blockWidth; x++)
            {
                for (int y = startY; y < startY + blockHeight; y++)
                {
                    var pos = new Vector2Int(x, y);
                    if (!chessboard.IsValidPosition(pos)) return false;
                    if (chessboard.Cells[x, y].State == CellState.Unavailable) continue;
                    if (!occupied.Contains(pos)) return false;
                }
            }
            return true;
        }
        
        private bool IsSamePreview(HashSet<Vector2Int> positions, GridView gridView)
        {
            if (gridView != currentGridView) return false;
            if (positions.Count != lastPreviewPositions.Count) return false;
            
            foreach (var pos in positions)
            {
                if (!lastPreviewPositions.Contains(pos)) return false;
            }
            return true;
        }
        
        private void UpdateHighlights(GridView gridView, Shape shape, Vector2Int gridPosition, 
            HashSet<Vector2Int> matchPositions, ShapeView shapeView)
        {
            ClearHighlights();
            
            currentGridView = gridView;
            
            if (matchPositions.Count == 0) return;
            
            // 获取形状放置的位置
            Vector2Int[] shapeOffsets = shape.GetRotatedOffsets();
            var shapePositions = new HashSet<Vector2Int>();
            for (int i = 0; i < shapeOffsets.Length; i++)
            {
                shapePositions.Add(gridPosition + shapeOffsets[i]);
            }
            
            // 高亮棋盘上已有的方块（不包括形状将要放置的位置）
            foreach (var pos in matchPositions)
            {
                // 跳过形状将要放置的位置（这些在 ShapeView 中高亮）
                if (shapePositions.Contains(pos)) continue;
                
                var cellView = gridView.GetCellView(pos);
                if (cellView != null)
                {
                    var blockRenderer = cellView.GetBlockRenderer();
                    if (blockRenderer != null && blockRenderer.enabled)
                    {
                        highlightedPositions.Add(pos);
                        lastPreviewPositions.Add(pos);
                        highlightedRenderers[pos] = blockRenderer;
                        originalMaterials[pos] = blockRenderer.sharedMaterial;
                        
                        ApplyWhiteMaterial(blockRenderer);
                    }
                }
            }
            
            // 高亮拖动中的 ShapeView 方块
            if (shapeView != null)
            {
                var shapeRenderers = shapeView.GetBlockRenderers();
                for (int i = 0; i < shapeOffsets.Length && i < shapeRenderers.Count; i++)
                {
                    var worldPos = gridPosition + shapeOffsets[i];
                    
                    // 只高亮将要被消除的方块
                    if (matchPositions.Contains(worldPos))
                    {
                        var renderer = shapeRenderers[i];
                        if (renderer != null)
                        {
                            highlightedShapeRenderers.Add(renderer);
                            originalShapeMaterials.Add(renderer.sharedMaterial);
                            
                            ApplyWhiteMaterial(renderer);
                        }
                    }
                }
            }
            
            // 记录所有匹配位置（包括形状位置）
            foreach (var pos in matchPositions)
            {
                lastPreviewPositions.Add(pos);
            }
        }
        
        private void ApplyWhiteMaterial(SpriteRenderer renderer)
        {
            if (whiteMaterial != null && renderer != null)
            {
                Material instanceMat = new Material(whiteMaterial);
                instanceMat.mainTexture = renderer.sprite?.texture;
                instanceMat.SetFloat(WhiteAmountProperty, whiteIntensity);
                renderer.material = instanceMat;
            }
        }
        
        public void ClearHighlights()
        {
            // 恢复棋盘上的方块
            foreach (var kvp in highlightedRenderers)
            {
                var pos = kvp.Key;
                var renderer = kvp.Value;
                
                if (renderer != null && originalMaterials.TryGetValue(pos, out var originalMat))
                {
                    if (renderer.material != originalMat)
                        Destroy(renderer.material);
                    renderer.sharedMaterial = originalMat;
                }
            }
            
            // 恢复拖动形状中的方块
            for (int i = 0; i < highlightedShapeRenderers.Count; i++)
            {
                var renderer = highlightedShapeRenderers[i];
                if (renderer != null && i < originalShapeMaterials.Count)
                {
                    var originalMat = originalShapeMaterials[i];
                    if (renderer.material != originalMat)
                        Destroy(renderer.material);
                    renderer.sharedMaterial = originalMat;
                }
            }
            
            highlightedPositions.Clear();
            lastPreviewPositions.Clear();
            highlightedRenderers.Clear();
            originalMaterials.Clear();
            highlightedShapeRenderers.Clear();
            originalShapeMaterials.Clear();
            currentGridView = null;
        }
        
        private void OnDestroy()
        {
            ClearHighlights();
            
            // 只销毁动态创建的材质，不销毁预先创建的
            if (whiteMaterial != null && whiteMaterial != preCreatedWhiteMaterial)
            {
                Destroy(whiteMaterial);
                whiteMaterial = null;
            }
        }
    }
}
