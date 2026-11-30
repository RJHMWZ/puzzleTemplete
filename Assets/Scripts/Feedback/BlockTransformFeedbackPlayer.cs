using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using BlockPuzzle.Views;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 方块变换特效播放器
    /// 当接收到事件后，将棋盘上所有方块逐个变换为指定的 Sprite
    /// </summary>
    public class BlockTransformFeedbackPlayer : FeedbackPlayer
    {
        [Header("变换设置")]
        [Tooltip("目标 Sprite（所有方块将变成这个）")]
        [SerializeField] private Sprite targetSprite;
        
        [Tooltip("变换顺序")]
        [SerializeField] private TransformOrder transformOrder = TransformOrder.LeftToRightTopToBottom;
        
        [Header("目标 GridView")]
        [Tooltip("GridView 序号（-1 表示所有 GridView，0 表示第一个，以此类推）")]
        [SerializeField] private int gridViewIndex = 0;
        
        [Header("时间设置")]
        [Tooltip("每个方块之间的间隔时间")]
        [SerializeField] private float intervalPerBlock = 0.05f;
        
        [Tooltip("同一行内方块的间隔时间")]
        [SerializeField] private float intervalInRow = 0.03f;
        
        [Tooltip("不同行之间的间隔时间")]
        [SerializeField] private float intervalBetweenRows = 0.1f;
        
        [Header("动画设置")]
        [Tooltip("变换动画时长")]
        [SerializeField] private float transformDuration = 0.2f;
        
        [Tooltip("变换时的缩放效果")]
        [SerializeField] private float scaleEffect = 1.3f;
        
        [Tooltip("变换动画曲线")]
        [SerializeField] private Ease transformEase = Ease.OutBack;
        
        [Header("音效")]
        [Tooltip("单个方块变换音效")]
        [SerializeField] private AudioClip transformSound;
        
        [Tooltip("音量")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.5f;
        
        public enum TransformOrder
        {
            LeftToRightTopToBottom,  // 从左到右，从上到下
            Random,                   // 随机顺序
            CenterOut,               // 从中心向外
            OutToCenter              // 从外向中心
        }
        
        private AudioSource audioSource;
        private Coroutine currentCoroutine;
        private List<Tween> activeTweens = new List<Tween>();
        
        private void Awake()
        {
#if !UNITY_LUNA
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
#endif
        }
        
        public override bool CanPlay(FeedbackContext context)
        {
            if (!base.CanPlay(context)) return false;
            if (targetSprite == null) return false;
            return true;
        }
        
        public override void Play(FeedbackContext context)
        {
            // 停止之前的动画
            StopCurrentAnimation();
            
            // 获取 GridView 列表
            var sceneInit = BlockPuzzle.Systems.SceneInitializer.Instance;
            if (sceneInit == null || sceneInit.GridViews == null || sceneInit.GridViews.Count == 0)
            {
                Debug.LogWarning("BlockTransformFeedbackPlayer: 找不到 GridView");
                return;
            }
            
            var gridViews = sceneInit.GridViews;
            
            if (gridViewIndex < 0)
            {
                // -1 表示所有 GridView
                foreach (var gv in gridViews)
                {
                    if (gv != null)
                    {
                        StartCoroutine(PlayTransformSequence(gv));
                    }
                }
            }
            else if (gridViewIndex < gridViews.Count)
            {
                // 指定序号的 GridView
                var gridView = gridViews[gridViewIndex];
                if (gridView != null)
                {
                    currentCoroutine = StartCoroutine(PlayTransformSequence(gridView));
                }
            }
            else
            {
                Debug.LogWarning($"BlockTransformFeedbackPlayer: GridView 序号 {gridViewIndex} 超出范围（共 {gridViews.Count} 个）");
            }
        }
        
        private IEnumerator PlayTransformSequence(GridView gridView)
        {
            // 获取所有有方块的格子
            var cellsWithBlocks = GetCellsWithBlocks(gridView);
            if (cellsWithBlocks.Count == 0) yield break;
            
            // 按指定顺序排序
            var sortedCells = SortCells(cellsWithBlocks, gridView);
            
            // 逐个变换
            int lastRow = -1;
            foreach (var cellInfo in sortedCells)
            {
                // 计算延迟
                float delay = 0f;
                if (transformOrder == TransformOrder.LeftToRightTopToBottom)
                {
                    // 同行内用较短间隔，换行用较长间隔
                    if (lastRow != -1 && lastRow != cellInfo.Row)
                    {
                        delay = intervalBetweenRows;
                    }
                    else
                    {
                        delay = intervalInRow;
                    }
                    lastRow = cellInfo.Row;
                }
                else
                {
                    delay = intervalPerBlock;
                }
                
                if (delay > 0)
                    yield return new WaitForSeconds(delay);
                
                // 播放变换动画
                PlayBlockTransform(cellInfo.CellView);
            }
        }
        
        private void PlayBlockTransform(CellView cellView)
        {
            if (cellView == null) return;
            
            var blockRenderer = cellView.GetBlockRenderer();
            if (blockRenderer == null || !blockRenderer.enabled) return;
            
            // 播放音效
            if (transformSound != null)
            {
#if UNITY_LUNA
                SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(transformSound, volume);
#else
                if (audioSource != null)
                {
                    audioSource.PlayOneShot(transformSound, volume);
                }
#endif
            }
            
            // 记录原始缩放
            Vector3 originalScale = blockRenderer.transform.localScale;
            
            // 创建动画序列
            var seq = DOTween.Sequence();
            
            // 缩小
            seq.Append(blockRenderer.transform.DOScale(originalScale * 0.5f, transformDuration * 0.3f).SetEase(Ease.InQuad));
            
            // 在缩小到最小时切换 Sprite
            seq.AppendCallback(() => {
                blockRenderer.sprite = targetSprite;
                blockRenderer.color = Color.white;
            });
            
            // 放大弹出
            seq.Append(blockRenderer.transform.DOScale(originalScale * scaleEffect, transformDuration * 0.4f).SetEase(Ease.OutQuad));
            
            // 恢复原始大小
            seq.Append(blockRenderer.transform.DOScale(originalScale, transformDuration * 0.3f).SetEase(transformEase));
            
            activeTweens.Add(seq);
        }
        
        private List<CellInfo> GetCellsWithBlocks(GridView gridView)
        {
            var result = new List<CellInfo>();
            
            var chessboard = gridView.Chessboard;
            if (chessboard?.Config == null) return result;
            
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var pos = new Vector2Int(x, y);
                    var cellView = gridView.GetCellView(pos);
                    
                    if (cellView == null) continue;
                    
                    // 检查方块渲染器是否启用（这是最直接的判断方式）
                    var blockRenderer = cellView.GetBlockRenderer();
                    if (blockRenderer != null && blockRenderer.enabled)
                    {
                        result.Add(new CellInfo
                        {
                            Position = pos,
                            Row = y,
                            Col = x,
                            CellView = cellView
                        });
                    }
                }
            }
            
            return result;
        }
        
        private List<CellInfo> SortCells(List<CellInfo> cells, GridView gridView)
        {
            switch (transformOrder)
            {
                case TransformOrder.LeftToRightTopToBottom:
                    // 先按行（从上到下，y大的在前），再按列（从左到右）
                    cells.Sort((a, b) => {
                        int rowCompare = b.Row.CompareTo(a.Row); // y 大的在前（上面）
                        if (rowCompare != 0) return rowCompare;
                        return a.Col.CompareTo(b.Col); // x 小的在前（左边）
                    });
                    break;
                    
                case TransformOrder.Random:
                    // Fisher-Yates 洗牌
                    for (int i = cells.Count - 1; i > 0; i--)
                    {
                        int j = Random.Range(0, i + 1);
                        var temp = cells[i];
                        cells[i] = cells[j];
                        cells[j] = temp;
                    }
                    break;
                    
                case TransformOrder.CenterOut:
                    // 计算中心点
                    Vector2 center = CalculateCenter(cells);
                    cells.Sort((a, b) => {
                        float distA = Vector2.Distance(new Vector2(a.Col, a.Row), center);
                        float distB = Vector2.Distance(new Vector2(b.Col, b.Row), center);
                        return distA.CompareTo(distB);
                    });
                    break;
                    
                case TransformOrder.OutToCenter:
                    // 计算中心点，从外向内
                    Vector2 center2 = CalculateCenter(cells);
                    cells.Sort((a, b) => {
                        float distA = Vector2.Distance(new Vector2(a.Col, a.Row), center2);
                        float distB = Vector2.Distance(new Vector2(b.Col, b.Row), center2);
                        return distB.CompareTo(distA); // 反向
                    });
                    break;
            }
            
            return cells;
        }
        
        private Vector2 CalculateCenter(List<CellInfo> cells)
        {
            if (cells.Count == 0) return Vector2.zero;
            
            float sumX = 0, sumY = 0;
            foreach (var cell in cells)
            {
                sumX += cell.Col;
                sumY += cell.Row;
            }
            return new Vector2(sumX / cells.Count, sumY / cells.Count);
        }
        
        private void StopCurrentAnimation()
        {
            if (currentCoroutine != null)
            {
                StopCoroutine(currentCoroutine);
                currentCoroutine = null;
            }
            
            foreach (var tween in activeTweens)
            {
                if (tween?.IsActive() == true)
                    tween.Kill();
            }
            activeTweens.Clear();
        }
        
        private void OnDestroy()
        {
            StopCurrentAnimation();
        }
        
        private struct CellInfo
        {
            public Vector2Int Position;
            public int Row;
            public int Col;
            public CellView CellView;
        }
    }
}
