using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 消除分数显示播放器
    /// 在消除发生时显示获得的分数
    /// </summary>
    public class LineClearScoreFeedbackPlayer : FeedbackPlayer
    {
        [Header("Canvas 设置")]
        [Tooltip("目标 Canvas（留空则自动创建）")]
        [SerializeField] private Canvas targetCanvas;
        
        [Header("TMP 设置")]
        [Tooltip("预先创建的 TMP 字体资源（Luna/WebGL需要提前创建）")]
        [SerializeField] private TMP_FontAsset fontAsset;
        
        [Header("显示设置")]
        [Tooltip("分数格式，{0} 为分数值")]
        [SerializeField] private string scoreFormat = "+{0}";
        
        [Tooltip("文本颜色")]
        [SerializeField] private Color textColor = Color.yellow;
        
        [Tooltip("文本大小")]
        [SerializeField] private int fontSize = 48;
        
        [Tooltip("显示持续时间")]
        [SerializeField] private float duration = 1.2f;
        
        [Tooltip("Y轴偏移（相对于消除中心，世界单位）")]
        [SerializeField] private float yOffset = 0.3f;
        
        [Header("动画设置")]
        [Tooltip("初始缩放")]
        [SerializeField] private float scaleIn = 0.5f;
        
        [Tooltip("最大缩放")]
        [SerializeField] private float scaleMax = 1.3f;
        
        [Tooltip("最终缩放")]
        [SerializeField] private float scaleFinal = 1f;
        
        [Tooltip("上浮距离（屏幕像素）")]
        [SerializeField] private float floatDistance = 80f;
        
        [Header("最小分数阈值")]
        [Tooltip("低于此分数不显示（0=始终显示）")]
        [SerializeField] private int minScoreToShow = 0;
        
        // 运行时 Canvas
        private Canvas runtimeCanvas;
        
        // 对象池
        private Queue<GameObject> scoreTextPool = new Queue<GameObject>();
        private const int POOL_SIZE = 5;
        
        // 主相机缓存
        private Camera mainCamera;
        
        public override void Play(FeedbackContext context)
        {
            if (context == null) return;
            
            int score = context.ClearScore;
            if (score <= minScoreToShow) return;
            
            // 计算消除区域的中心位置
            Vector3 worldPos = CalculateClearCenter(context);
            worldPos.y += yOffset;
            
            ShowScoreText(score, worldPos);
        }

        /// <summary>
        /// 计算消除区域的中心世界坐标
        /// 支持行列消除和特殊规则（如区块消除）
        /// </summary>
        private Vector3 CalculateClearCenter(FeedbackContext context)
        {
            var gridView = context.GridView;
            var chessboard = context.Chessboard;
            
            if (gridView == null || chessboard == null)
            {
                return Vector3.zero;
            }
            
            int width = chessboard.Config.Width;
            int height = chessboard.Config.Height;
            
            float sumX = 0, sumY = 0;
            int count = 0;
            
            // 计算消除的行的中心
            if (context.ClearedRows != null)
            {
                foreach (int row in context.ClearedRows)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var coord = new Vector2Int(x, row);
                        var worldPos = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(coord));
                        sumX += worldPos.x;
                        sumY += worldPos.y;
                        count++;
                    }
                }
            }
            
            // 计算消除的列的中心（避免重复计算交叉点）
            if (context.ClearedColumns != null)
            {
                foreach (int col in context.ClearedColumns)
                {
                    for (int y = 0; y < height; y++)
                    {
                        bool alreadyCounted = false;
                        if (context.ClearedRows != null)
                        {
                            foreach (int row in context.ClearedRows)
                            {
                                if (row == y)
                                {
                                    alreadyCounted = true;
                                    break;
                                }
                            }
                        }
                        
                        if (!alreadyCounted)
                        {
                            var coord = new Vector2Int(col, y);
                            var worldPos = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(coord));
                            sumX += worldPos.x;
                            sumY += worldPos.y;
                            count++;
                        }
                    }
                }
            }
            
            // 如果没有行列信息（特殊规则如区块消除），使用棋盘中心
            if (count == 0)
            {
                var centerCoord = new Vector2Int(width / 2, height / 2);
                return gridView.transform.TransformPoint(gridView.GetCellWorldPosition(centerCoord));
            }
            
            return new Vector3(sumX / count, sumY / count, 0);
        }
        
        private void ShowScoreText(int score, Vector3 worldPosition)
        {
            EnsureCanvasExists();
            
            var canvas = targetCanvas != null ? targetCanvas : runtimeCanvas;
            if (canvas == null) return;
            
            // 获取或创建分数文本对象
            var obj = GetFromPool();
            if (obj == null) return;
            
            // 将世界坐标转换为屏幕坐标，再转换为 Canvas 坐标
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            
            Vector2 screenPos = mainCamera != null 
                ? mainCamera.WorldToScreenPoint(worldPosition) 
                : worldPosition;
            
            var rectTransform = obj.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                // 转换为 Canvas 本地坐标
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvas.GetComponent<RectTransform>(),
                    screenPos,
                    canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCamera,
                    out Vector2 localPoint
                );
                rectTransform.anchoredPosition = localPoint;
                rectTransform.localPosition = new Vector3(rectTransform.localPosition.x, rectTransform.localPosition.y, 0);
            }
            
            // 设置文本
            var text = obj.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.text = string.Format(scoreFormat, score);
                text.color = textColor;
                text.fontSize = fontSize;
            }
            
            // 重置 CanvasGroup
            var canvasGroup = obj.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
            
            obj.SetActive(true);
            
            // 播放动画
            PlayAnimation(obj, rectTransform);
        }

        private void PlayAnimation(GameObject instance, RectTransform rectTransform)
        {
            if (instance == null) return;
            
            Transform target = instance.transform;
            Vector3 originalScale = Vector3.one;
            Vector2 startPos = rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;
            
            // 初始缩放
            target.localScale = originalScale * scaleIn;
            
            // 获取淡出组件
            CanvasGroup canvasGroup = instance.GetComponent<CanvasGroup>();
            
            // 计算各阶段时长
            float scaleUpDuration = duration * 0.2f;
            float scaleBounceBackDuration = duration * 0.1f;
            float floatDuration = duration * 0.5f;
            float fadeOutDuration = duration * 0.2f;
            
            // 创建动画序列
            var seq = DOTween.Sequence();
            
            // 阶段1：缩放弹出
            seq.Append(
                target.DOScale(originalScale * scaleMax, scaleUpDuration)
                    .SetEase(Ease.OutBack)
            );
            
            // 阶段2：回弹到最终大小
            seq.Append(
                target.DOScale(originalScale * scaleFinal, scaleBounceBackDuration)
                    .SetEase(Ease.InOutQuad)
            );
            
            // 阶段3：上浮
            if (rectTransform != null)
            {
                seq.Append(
                    rectTransform.DOAnchorPosY(startPos.y + floatDistance, floatDuration)
                        .SetEase(Ease.OutQuad)
                );
            }
            
            // 阶段4：淡出
            if (canvasGroup != null)
            {
                seq.Join(canvasGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad));
            }
            
            // 完成后回收
            seq.OnComplete(() => ReturnToPool(instance));
        }
        
        #region Canvas 和对象池
        
        private void EnsureCanvasExists()
        {
            if (targetCanvas != null) return;
            if (runtimeCanvas != null) return;
            
            // 创建运行时 Canvas
            var canvasObj = new GameObject("LineClearScoreCanvas");
            canvasObj.transform.SetParent(transform);
            runtimeCanvas = canvasObj.AddComponent<Canvas>();
            runtimeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            runtimeCanvas.sortingOrder = 999;  // 确保在最上层
            
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            
            canvasObj.AddComponent<GraphicRaycaster>();
        }
        
        private GameObject GetFromPool()
        {
            if (scoreTextPool.Count > 0)
            {
                var obj = scoreTextPool.Dequeue();
                if (obj != null)
                {
                    // 重置位置确保 z 轴为 0
                    var rect = obj.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                        rect.localPosition = new Vector3(rect.localPosition.x, rect.localPosition.y, 0);
                    }
                    return obj;
                }
            }
            
            return CreateScoreTextInstance();
        }
        
        private void ReturnToPool(GameObject obj)
        {
            if (obj == null) return;
            
            obj.SetActive(false);
            
            if (scoreTextPool.Count < POOL_SIZE)
            {
                scoreTextPool.Enqueue(obj);
            }
            else
            {
                Destroy(obj);
            }
        }
        
        private GameObject CreateScoreTextInstance()
        {
            var canvas = targetCanvas != null ? targetCanvas : runtimeCanvas;
            if (canvas == null) return null;
            
            // 创建分数文本对象
            var obj = new GameObject("ScoreText");
            obj.transform.SetParent(canvas.transform, false);  // worldPositionStays = false
            
            var rect = obj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300, 80);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
            rect.localPosition = Vector3.zero;  // 确保 z 轴为 0
            
            obj.AddComponent<CanvasGroup>();
            
            // 创建 TextMeshPro 文本
            var text = obj.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.color = textColor;
            
            // 使用预先创建的字体资源
            if (fontAsset != null)
            {
                text.font = fontAsset;
            }
            
            return obj;
        }
        
        public void ClearPool()
        {
            while (scoreTextPool.Count > 0)
            {
                var obj = scoreTextPool.Dequeue();
                if (obj != null) Destroy(obj);
            }
            
            if (runtimeCanvas != null)
            {
                Destroy(runtimeCanvas.gameObject);
                runtimeCanvas = null;
            }
        }
        
        #endregion
        
        private void OnDestroy()
        {
            ClearPool();
        }
    }
}
