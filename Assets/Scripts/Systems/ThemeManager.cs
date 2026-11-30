using UnityEngine;
using UnityEngine.UI;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using System.Collections.Generic;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 主题管理器 - 负责主题色的应用和自动切换
    /// </summary>
    public class ThemeManager : MonoBehaviour
    {
        [Header("视图引用")]
        [Tooltip("需要改变颜色的主背景 Image (可选)")]
        public Image MainBackgroundImage;
        
        [Tooltip("需要改变颜色的主背景 SpriteRenderer (可选，兼容旧版)")]
        public SpriteRenderer MainBackgroundRenderer;

        private ThemeConfig themeConfig;
        private int currentThemeIndex = 0;
        
        private IEventBus eventBus;
        private GameSession gameSession;
        private List<Views.GridView> gridViews;
        private BlockTypeCollection blockTypeCollection;
        private Views.ShapeView[] cachedShapeViews;
        
        public ThemeConfigEntry CurrentTheme => (themeConfig != null && themeConfig.Themes.Count > 0) ? themeConfig.Themes[currentThemeIndex] : null;

        /// <summary>
        /// 初始化主题管理器
        /// </summary>
        public void Initialize(ThemeConfig config, BlockTypeCollection blockCollection, GameSession session, IEventBus eventBus, List<Views.GridView> gridViews)
        {
            this.themeConfig = config;
            this.blockTypeCollection = blockCollection;
            this.gameSession = session;
            this.eventBus = eventBus;
            this.gridViews = gridViews;
            
            // 缓存场景中的 ShapeView 实例以优化性能
            // 兼容旧版 Unity API，先查找所有存活对象，如果项目需要找隐藏对象，建议使用 Resources.FindObjectsOfTypeAll 或按节点遍历
            this.cachedShapeViews = FindObjectsOfType<Views.ShapeView>();
            
            if (themeConfig != null && themeConfig.Themes.Count > 0)
            {
                // 应用初始主题
                ApplyTheme(0);
                
                // 订阅消除事件以触发自动切换
                if (themeConfig.EnableAutoThemeSwitch && this.eventBus != null)
                {
                    this.eventBus.Subscribe<MatchClearedEvent>(OnMatchCleared);
                }
                
                // 订阅布局切换事件，以确保新布局的初始方块也应用当前主题
                if (this.eventBus != null)
                {
                    this.eventBus.Subscribe<LayoutChangedEvent>(OnLayoutChanged);
                }
            }
        }
        
        private void OnMatchCleared(MatchClearedEvent evt)
        {
            // 延迟一帧切换主题，等待消除动画和棋盘状态稳定
            StartCoroutine(DelayedSwitchTheme());
        }
        
        private System.Collections.IEnumerator DelayedSwitchTheme()
        {
            // 等待一帧，确保其他系统（如 MatchExecutor）已经完成了格子的清理工作
            yield return null;
            SwitchToNextTheme();
        }
        
        private void OnLayoutChanged(LayoutChangedEvent evt)
        {
            // 重新应用当前主题到所有方块（主要是新布局的初始方块）
            ApplyTheme(currentThemeIndex);
        }
        
        /// <summary>
        /// 切换到下一个主题
        /// </summary>
        public void SwitchToNextTheme()
        {
            if (themeConfig == null || themeConfig.Themes.Count == 0) return;
            
            currentThemeIndex = (currentThemeIndex + 1) % themeConfig.Themes.Count;
            ApplyTheme(currentThemeIndex);
        }
        
        private Coroutine bgTransitionCoroutine;
        
        /// <summary>
        /// 应用指定索引的主题
        /// </summary>
        public void ApplyTheme(int index)
        {
            if (themeConfig == null || index < 0 || index >= themeConfig.Themes.Count) return;
            
            var theme = themeConfig.Themes[index];
            currentThemeIndex = index;
            
            Debug.Log($"[ThemeManager] 应用主题: {theme.ThemeName} (Index: {index})");
            
            // 1. 更新主背景颜色或图片
            if (themeConfig.UseBackgroundImage)
            {
                if (bgTransitionCoroutine != null)
                {
                    StopCoroutine(bgTransitionCoroutine);
                    bgTransitionCoroutine = null;
                }

                if (MainBackgroundImage != null)
                {
                    MainBackgroundImage.sprite = theme.BackgroundImage;
                    MainBackgroundImage.color = Color.white;
                }
                else if (MainBackgroundRenderer != null)
                {
                    MainBackgroundRenderer.sprite = theme.BackgroundImage;
                    MainBackgroundRenderer.color = Color.white;
                }
            }
            else
            {
                if (MainBackgroundImage != null)
                {
                    if (bgTransitionCoroutine != null)
                    {
                        StopCoroutine(bgTransitionCoroutine);
                    }
                    bgTransitionCoroutine = StartCoroutine(TransitionBackgroundColor(MainBackgroundImage, theme.BackgroundColor, 0.5f));
                }
                else if (MainBackgroundRenderer != null)
                {
                    if (bgTransitionCoroutine != null)
                    {
                        StopCoroutine(bgTransitionCoroutine);
                    }
                    bgTransitionCoroutine = StartCoroutine(TransitionBackgroundColor(MainBackgroundRenderer, theme.BackgroundColor, 0.5f));
                }
                else if (Camera.main != null)
                {
                    if (bgTransitionCoroutine != null)
                    {
                        StopCoroutine(bgTransitionCoroutine);
                    }
                    bgTransitionCoroutine = StartCoroutine(TransitionBackgroundColor(Camera.main, theme.BackgroundColor, 0.5f));
                }
            }

            // 1.5 更新主棋盘图片
            if (themeConfig.UseBoardImage)
            {
                if (gridViews != null)
                {
                    foreach (var view in gridViews)
                    {
                        // 只有不允许移除形状的棋盘才是主棋盘（槽位棋盘 AllowRemoveShape 为 true）
                        if (view != null && view.Chessboard != null && view.Chessboard.Config != null && !view.Chessboard.Config.AllowRemoveShape)
                        {
                            view.SetBackgroundSprite(theme.BoardImage, theme.BoardImageScale);
                        }
                    }
                }
            }
            else
            {
                if (gridViews != null)
                {
                    foreach (var view in gridViews)
                    {
                        if (view != null && view.Chessboard != null && view.Chessboard.Config != null && !view.Chessboard.Config.AllowRemoveShape)
                        {
                            // 查找 LevelConfig 中的棋盘背景配置作为后备
                            Sprite fallbackSprite = null;
                            Vector2 fallbackScale = Vector2.one;
                            if (gameSession != null && gameSession.LevelConfig != null && gameSession.LevelConfig.GridConfigs != null)
                            {
                                foreach (var gridConfig in gameSession.LevelConfig.GridConfigs)
                                {
                                    if (gridConfig != null && gridConfig.Config == view.Chessboard.Config)
                                    {
                                        fallbackSprite = gridConfig.BackgroundSprite;
                                        fallbackScale = gridConfig.BoardImageScale;
                                        break;
                                    }
                                }
                            }
                            view.SetBackgroundSprite(fallbackSprite, fallbackScale);
                        }
                    }
                }
            }
            
            // 2. 更新所有已生成的方块
            if (blockTypeCollection != null && !string.IsNullOrEmpty(theme.BlockTypeId))
            {
                var targetBlockType = blockTypeCollection.GetType(theme.BlockTypeId);
                if (targetBlockType != null && gameSession != null && gameSession.Chessboards != null)
                {
                    foreach (var board in gameSession.Chessboards)
                    {
                        if (board == null || board.Config == null) continue;
                        
                        bool boardDirty = false;
                        for (int x = 0; x < board.Config.Width; x++)
                        {
                            for (int y = 0; y < board.Config.Height; y++)
                            {
                                var cell = board.Cells[x, y];
                                if (cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
                                {
                                    var block = cell.CurrentBlock.Value;
                                    block.Type = targetBlockType;
                                    // 直接更新方块类型并标记脏数据
                                    cell.CurrentBlock = block;
                                    board.MarkDirty(new Vector2Int(x, y));
                                    boardDirty = true;
                                }
                            }
                        }
                        
                        // 立即更新视图
                        if (boardDirty)
                        {
                            var view = gridViews.Find(v => v != null && v.Chessboard == board);
                            if (view != null)
                            {
                                view.UpdateDirtyCells();
                                // 如果该棋盘是用于显示槽位的（AllowRemoveShape为true），需要找到它关联的ShapeView来更新
                                if (board.Config != null && board.Config.AllowRemoveShape && cachedShapeViews != null)
                                {
                                    // 遍历缓存的ShapeView
                                    foreach (var shapeView in cachedShapeViews)
                                    {
                                        // 判断ShapeView是否在这个槽位棋盘上方
                                        if (shapeView != null && shapeView.gameObject.activeInHierarchy)
                                        {
                                            // 更新ShapeView的颜色
                                            if (shapeView.Shape != null && shapeView.Shape.Blocks != null)
                                            {
                                                for (int i = 0; i < shapeView.Shape.Blocks.Length; i++)
                                                {
                                                    shapeView.Shape.Blocks[i].Type = targetBlockType;
                                                }
                                                shapeView.UpdateView();
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        
        private System.Collections.IEnumerator TransitionBackgroundColor(Camera cam, Color targetColor, float duration)
        {
            if (cam == null) yield break;
            
            Color startColor = cam.backgroundColor;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                cam.backgroundColor = Color.Lerp(startColor, targetColor, elapsed / duration);
                yield return null;
            }
            
            cam.backgroundColor = targetColor;
        }

        private System.Collections.IEnumerator TransitionBackgroundColor(SpriteRenderer renderer, Color targetColor, float duration)
        {
            if (renderer == null) yield break;
            
            Color startColor = renderer.color;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                renderer.color = Color.Lerp(startColor, targetColor, elapsed / duration);
                yield return null;
            }
            
            renderer.color = targetColor;
        }

        private System.Collections.IEnumerator TransitionBackgroundColor(Image image, Color targetColor, float duration)
        {
            if (image == null) yield break;
            
            Color startColor = image.color;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                image.color = Color.Lerp(startColor, targetColor, elapsed / duration);
                yield return null;
            }
            
            image.color = targetColor;
        }
        
        private void OnDestroy()
        {
            if (bgTransitionCoroutine != null)
            {
                StopCoroutine(bgTransitionCoroutine);
            }

            if (eventBus != null)
            {
                eventBus.Unsubscribe<MatchClearedEvent>(OnMatchCleared);
                eventBus.Unsubscribe<LayoutChangedEvent>(OnLayoutChanged);
            }
        }
    }
}
