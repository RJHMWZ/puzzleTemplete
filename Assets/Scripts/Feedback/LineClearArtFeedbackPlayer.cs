using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using BlockPuzzle.Views;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 消除艺术字条目
    /// </summary>
    [Serializable]
    public class LineClearArtEntry
    {
        [Tooltip("艺术字预制体")]
        public GameObject Prefab;

        [Tooltip("颜色随机模式（兼容旧版列表配置）")]
        public bool RandomColorMode = false;

        [Tooltip("艺术字预制体列表（勾选随机模式后生效）")]
        public List<GameObject> Prefabs = new List<GameObject>();

        [Tooltip("按客户端颜色调色板索引对应的艺术字预制体")]
        public GameObject[] ColorPrefabs;
        
        [Tooltip("播放的音效")]
        public AudioClip AudioClip;
        
        [Tooltip("音效音量")]
        [Range(0f, 1f)]
        public float Volume = 1f;
        
        [Tooltip("显示持续时间")]
        public float Duration = 1.5f;

        [Tooltip("艺术字整体缩放倍率（仅影响该条目，默认 1）")]
        [Min(0.01f)]
        public float ScaleMultiplier = 1f;

        public GameObject GetPrefab(int colorIndex = -1)
        {
            if (colorIndex >= 0 && ColorPrefabs != null && colorIndex < ColorPrefabs.Length && ColorPrefabs[colorIndex] != null)
            {
                return ColorPrefabs[colorIndex];
            }

            if (RandomColorMode && Prefabs != null && Prefabs.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, Prefabs.Count);
                return Prefabs[index];
            }
            
            // 优先使用单独配置的 Prefab，如果为空则尝试使用列表第一个
            if (Prefab != null) return Prefab;
            if (Prefabs != null && Prefabs.Count > 0) return Prefabs[0];

            // 客户端配置没有默认 Prefab 时，至少使用颜色表第一项作为无颜色上下文的兜底。
            if (ColorPrefabs != null && ColorPrefabs.Length > 0)
            {
                for (int i = 0; i < ColorPrefabs.Length; i++)
                {
                    if (ColorPrefabs[i] != null) return ColorPrefabs[i];
                }
            }
            
            return null;
        }
    }
    
    /// <summary>
    /// 多行消除艺术字配置
    /// </summary>
    [Serializable]
    public class MultiLineClearArtConfig
    {
        [Tooltip("最小消除行数")]
        public int MinLines = 2;
        
        [Tooltip("最大消除行数")]
        public int MaxLines = 2;
        
        [Tooltip("对应的艺术字配置")]
        public LineClearArtEntry ArtEntry;
    }

    /// <summary>
    /// 消除艺术字播放器
    /// - 单行消除：显示固定预制体
    /// - 多行消除：根据消除行数范围匹配配置
    /// - 艺术字自动显示在消除行列的中心位置
    /// - 每个艺术字有独立音效，生成时自动播放
    /// </summary>
    public class LineClearArtFeedbackPlayer : FeedbackPlayer
    {
        [Header("单行消除")]
        [Tooltip("单行消除时显示的艺术字")]
        [SerializeField] private LineClearArtEntry singleLineArt;
        
        [Header("多行消除")]
        [Tooltip("多行消除配置列表（按消除行数范围匹配）")]
        [SerializeField] private List<MultiLineClearArtConfig> multiLineConfigs = new List<MultiLineClearArtConfig>();

        // 1014 使用客户端的多行艺术字链路；1004 继续使用上面的旧配置。
        [Header("客户端多行艺术字")]
        [SerializeField] private LineClearArtEntry coolArt;
        [SerializeField] private LineClearArtEntry sweetArt;
        [SerializeField] private LineClearArtEntry brilliantArt;
        [SerializeField] private LineClearArtEntry wonderfulArt;

        [Header("客户端颜色选择")]
        [Tooltip("顺序必须与每个艺术字的 ColorPrefabs 数组一致")]
        [SerializeField] private Color[] colorPalette =
        {
            new Color(0.10f, 0.45f, 1.00f, 1f),
            new Color(0.55f, 0.20f, 0.95f, 1f),
            new Color(1.00f, 0.15f, 0.15f, 1f),
            new Color(1.00f, 0.50f, 0.05f, 1f),
            new Color(0.00f, 0.80f, 0.95f, 1f),
            new Color(0.20f, 0.80f, 0.25f, 1f),
            new Color(1.00f, 0.85f, 0.05f, 1f),
        };

        [Tooltip("客户端多行艺术字的世界坐标偏移")]
        [SerializeField] private Vector3 multiClearWorldOffset = new Vector3(1f, 0f, 0f);
        
        [Header("动画设置")]
        [Tooltip("初始缩放")]
        [SerializeField] private float scaleIn = 0.5f;
        
        [Tooltip("最大缩放")]
        [SerializeField] private float scaleMax = 1.2f;
        
        [Tooltip("最终缩放")]
        [SerializeField] private float scaleFinal = 1f;
        
        // 音频播放器（自动创建）
        private AudioSource audioSource;
        
        // 活动的艺术字实例
        private List<GameObject> activeInstances = new List<GameObject>();
        private List<Tween> activeTweens = new List<Tween>();
        
        private void Awake()
        {
#if !UNITY_LUNA
            // 自动创建 AudioSource
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
#endif
        }
        
        public override void Play(FeedbackContext context)
        {
            if (context == null) return;
            
            int lineCount = (context.ClearedRows?.Count ?? 0) + (context.ClearedColumns?.Count ?? 0);
            if (lineCount <= 0) return;
            
            // 1014 的客户端配置：2 行 Cool、3 行 Sweet、4 行 Brilliant、5 行以上 Wonderful。
            // 没有配置客户端艺术字时回退到旧版 singleLineArt/multiLineConfigs，保证 1004 不变。
            if (HasClientArtConfiguration)
            {
                if (lineCount < 2) return;

                LineClearArtEntry clientEntry = GetClientMultiLineArt(lineCount);
                if (clientEntry == null) return;

                GameObject clientPrefab = clientEntry.GetPrefab(GetNearestColorIndex(context.DraggingBlockColor));
                if (clientPrefab == null) return;

                ShowArt(clientEntry, clientPrefab,
                    CalculateClearCenter(context) + multiClearWorldOffset);
                return;
            }

            LineClearArtEntry entry;
            
            if (lineCount == 1)
            {
                // 单行消除
                entry = singleLineArt;
            }
            else
            {
                // 多行消除 - 按行数范围匹配
                entry = GetMultiLineArt(lineCount);
            }
            
            if (entry != null)
            {
                GameObject prefab = entry.GetPrefab();
                if (prefab != null)
                {
                    // 计算消除区域的中心位置
                    Vector3 centerPos = CalculateClearCenter(context);
                    ShowArt(entry, prefab, centerPos);
                }
            }
        }

        private bool HasClientArtConfiguration
        {
            get { return coolArt != null || sweetArt != null || brilliantArt != null || wonderfulArt != null; }
        }

        private LineClearArtEntry GetClientMultiLineArt(int lineCount)
        {
            if (lineCount == 2) return coolArt;
            if (lineCount == 3) return sweetArt;
            if (lineCount == 4) return brilliantArt;
            return wonderfulArt;
        }

        private int GetNearestColorIndex(Color source)
        {
            if (source.a <= 0f || colorPalette == null || colorPalette.Length == 0)
                return -1;

            int bestIndex = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < colorPalette.Length; i++)
            {
                Color target = colorPalette[i];
                float distance =
                    Mathf.Pow(source.r - target.r, 2f) +
                    Mathf.Pow(source.g - target.g, 2f) +
                    Mathf.Pow(source.b - target.b, 2f);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }
        
        private LineClearArtEntry GetMultiLineArt(int lineCount)
        {
            if (multiLineConfigs == null || multiLineConfigs.Count == 0)
                return null;
            
            foreach (var config in multiLineConfigs)
            {
                if (lineCount >= config.MinLines && lineCount <= config.MaxLines)
                {
                    return config.ArtEntry;
                }
            }
            
            // 容错：如果没有完全匹配的范围，返回最大范围的配置
            MultiLineClearArtConfig bestMatch = null;
            int maxLineConfig = -1;
            foreach (var config in multiLineConfigs)
            {
                if (config.MaxLines > maxLineConfig)
                {
                    maxLineConfig = config.MaxLines;
                    bestMatch = config;
                }
            }
            
            return bestMatch?.ArtEntry;
        }
        
        /// <summary>
        /// 计算消除行列的中心世界坐标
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
            
            // 使用累加计算中心，避免创建临时列表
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
                        // 检查是否已在行中计算过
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
            
            if (count == 0)
            {
                return gridView.transform.position;
            }
            
            Vector3 exactCenter = new Vector3(sumX / count, sumY / count, 0);
            
            // 同样增加向屏幕中心靠拢的逻辑，避免边缘消除时表现过于贴边
            if (Camera.main != null)
            {
                Vector3 screenCenterWorld = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 0f));
                screenCenterWorld.z = 0; // 确保在2D平面上
                
                // 向中心点偏移 30% ，增加容错率
                exactCenter = Vector3.Lerp(exactCenter, screenCenterWorld, 0.3f);
            }
            
            return exactCenter;
        }
        
        /// <summary>
        /// 限制屏幕边缘安全区（Viewport Clamping）
        /// 防止特效生成在屏幕外
        /// </summary>
        private Vector3 ClampToViewportSafeZone(Vector3 worldPosition)
        {
            if (Camera.main == null) return worldPosition;
            
            // 转换为视口坐标 (0~1)
            Vector3 viewportPos = Camera.main.WorldToViewportPoint(worldPosition);
            
            // 设定安全边界 (例如左右留出20%的空间，上下留白15%)
            float safeMinX = 0.30f;
            float safeMaxX = 0.70f;
            float safeMinY = 0.15f;
            float safeMaxY = 0.85f;
            
            bool clamped = false;
            if (viewportPos.x < safeMinX) { viewportPos.x = safeMinX; clamped = true; }
            if (viewportPos.x > safeMaxX) { viewportPos.x = safeMaxX; clamped = true; }
            if (viewportPos.y < safeMinY) { viewportPos.y = safeMinY; clamped = true; }
            if (viewportPos.y > safeMaxY) { viewportPos.y = safeMaxY; clamped = true; }
            
            // 如果进行了钳制，转回世界坐标
            if (clamped)
            {
                // 保持 Z 轴（深度）不变
                Vector3 clampedWorldPos = Camera.main.ViewportToWorldPoint(viewportPos);
                return new Vector3(clampedWorldPos.x, clampedWorldPos.y, worldPosition.z);
            }
            
            return worldPosition;
        }
        
        private void ShowArt(LineClearArtEntry entry, GameObject prefab, Vector3 position)
        {
            // 在生成之前应用视口安全区限制
            Vector3 safePosition = ClampToViewportSafeZone(position);
            
            // 实例化预制体
            var instance = Instantiate(prefab);
            // The art must cover board blocks and the dragged shape, including
            // sprites rendered through the gameplay canvas at order 1200.
            GameplaySortingOrders.ApplyToHierarchy(instance, GameplaySortingOrders.LineClearArt);
            instance.transform.position = safePosition;
            
            activeInstances.Add(instance);
            
            // 播放音效
            PlayAudio(entry);
            
            // 播放动画
            PlayAnimation(instance, entry.Duration, entry.ScaleMultiplier);
        }
        
        private void PlayAudio(LineClearArtEntry entry)
        {
            if (entry.AudioClip == null) return;
#if UNITY_LUNA
            SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(
                entry.AudioClip,
                entry.Volume);
#else
            if (audioSource == null) return;
            audioSource.PlayOneShot(entry.AudioClip, entry.Volume);
#endif
        }
        
        private void PlayAnimation(GameObject instance, float duration, float scaleMultiplier)
        {
            if (instance == null) return;
            
            Transform target = instance.transform;
            Vector3 originalScale = target.localScale;
            float multiplier = Mathf.Max(0.01f, scaleMultiplier);
            
            // 初始缩放
            target.localScale = originalScale * (scaleIn * multiplier);
            
            // 获取淡出组件
            CanvasGroup canvasGroup = instance.GetComponent<CanvasGroup>();
            SpriteRenderer[] spriteRenderers = instance.GetComponentsInChildren<SpriteRenderer>();
            
            // 计算各阶段时长
            float scaleUpDuration = duration * 0.25f;
            float scaleBounceBackDuration = duration * 0.15f;
            float holdDuration = duration * 0.3f;
            float fadeOutDuration = duration * 0.3f;
            
            // 创建动画序列
            var seq = DOTween.Sequence();
            
            // 阶段1：缩放弹出
            seq.Append(
                target.DOScale(originalScale * (scaleMax * multiplier), scaleUpDuration)
                    .SetEase(Ease.OutBack)
            );
            
            // 阶段2：回弹到最终大小
            seq.Append(
                target.DOScale(originalScale * (scaleFinal * multiplier), scaleBounceBackDuration)
                    .SetEase(Ease.InOutQuad)
            );
            
            // 阶段3：保持
            seq.AppendInterval(holdDuration);
            
            // 阶段4：淡出
            if (canvasGroup != null)
            {
                seq.Append(canvasGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad));
            }
            else if (spriteRenderers.Length > 0)
            {
                // 对所有 SpriteRenderer 淡出
                foreach (var sr in spriteRenderers)
                {
                    seq.Join(sr.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad));
                }
            }
            else
            {
                // 缩放淡出
                seq.Append(target.DOScale(Vector3.zero, fadeOutDuration).SetEase(Ease.InBack));
            }
            
            // 完成后销毁
            seq.OnComplete(() =>
            {
                activeInstances.Remove(instance);
                if (instance != null) Destroy(instance);
            });
            
            activeTweens.Add(seq);
        }
        
        public void StopAll()
        {
            foreach (var tween in activeTweens)
            {
                if (tween?.IsActive() == true) tween.Kill();
            }
            activeTweens.Clear();
            
            foreach (var instance in activeInstances)
            {
                if (instance != null) Destroy(instance);
            }
            activeInstances.Clear();
        }
        
        private void OnDestroy()
        {
            StopAll();
        }
    }
}
