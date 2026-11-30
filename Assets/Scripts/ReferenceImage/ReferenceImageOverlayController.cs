using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;
using BlockPuzzle.Infrastructure;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BlockPuzzle.ReferenceImage
{
    /// <summary>
    /// 参考图贴图覆盖控制器。管理参考图的加载、按网格裁切和 Sprite 缓存，
    /// 每帧强制恢复已放置方块的参考图覆盖。
    ///
    /// 支持 Unity Editor / Standalone / WebGL（PlayWorks Luna）多平台文件选择。
    ///
    /// 平台检测说明：
    ///   PlayWorks Luna 编译后 Application.platform 返回 Android（非 WebGL），
    ///   因此不能依赖 #if UNITY_WEBGL 条件编译，改用运行时 IsWebEnvironment 检测。
    /// </summary>
    public class ReferenceImageOverlayController : IDisposable
    {
        private const string LogTag = "[RefImageOverlay]";

        private readonly GridView gridView;
        private readonly Chessboard chessboard;
        private readonly IEventBus eventBus;
        private int gridWidth;
        private int gridHeight;

        // 内建裁切 Sprite 缓存
        private Sprite[] slicedSprites;
        private Texture2D sourceTexture;

        // 按钮引用
        private Button referenceImageButton;

        /// <summary>
        /// 是否已加载参考图
        /// </summary>
        public bool HasReferenceImage => slicedSprites != null && slicedSprites.Length > 0;

        public ReferenceImageOverlayController(GridView gridView, Chessboard chessboard, IEventBus eventBus)
        {
            this.gridView = gridView;
            this.chessboard = chessboard;
            this.eventBus = eventBus;

            if (chessboard?.Config != null)
            {
                gridWidth = chessboard.Config.Width;
                gridHeight = chessboard.Config.Height;
            }
            else
            {
                gridWidth = 8;
                gridHeight = 8;
            }
        }

        /// <summary>
        /// 绑定参考图按钮的点击事件
        /// </summary>
        public void BindButton(Button button)
        {
            referenceImageButton = button;
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(OnReferenceImageButtonClicked);
            }
        }

        private void OnReferenceImageButtonClicked()
        {
            OpenImageFilePicker();
        }

        // === 平台检测 ===

        private static bool IsWebEnvironment()
        {
#if !UNITY_EDITOR && !UNITY_STANDALONE
            return WebGLImagePickerBridge.IsWebEnvironment();
#else
            return false;
#endif
        }

        // === 图片选择 ===

        /// <summary>
        /// 打开文件选择器加载参考图。
        /// </summary>
        public void OpenImageFilePicker()
        {
            Debug.Log($"{LogTag} OpenImageFilePicker called, platform={Application.platform}, isWeb={IsWebEnvironment()}");

            if (IsWebEnvironment())
            {
                OpenWebImagePicker();
                return;
            }

            var path = SelectImageFile();
            if (string.IsNullOrEmpty(path))
            {
                Debug.Log($"{LogTag} File selection cancelled or no path returned");
                return;
            }

            Debug.Log($"{LogTag} File selected: {path}");
            try
            {
                var bytes = File.ReadAllBytes(path);
                Debug.Log($"{LogTag} File read OK, size={bytes.Length} bytes");
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(bytes))
                {
                    Debug.LogWarning($"{LogTag} Texture2D.LoadImage failed for file: {path}");
                    UnityEngine.Object.Destroy(texture);
                    return;
                }

                Debug.Log($"{LogTag} Image loaded: {texture.width}x{texture.height}, format={texture.format}");
                LoadReferenceImage(texture);
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LogTag} Exception reading image file: {ex}");
            }
        }

        private void OpenWebImagePicker()
        {
#if !UNITY_EDITOR && !UNITY_STANDALONE
            Debug.Log($"{LogTag} Opening Web file picker via ExternalEval");
            try
            {
                WebGLImagePickerBridge.OpenFilePicker(
                    "image/png,image/jpeg,image/bmp",
                    OnWebImageSelected,
                    OnWebImageCancelled);
                Debug.Log($"{LogTag} Web file picker opened, waiting for user selection...");
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LogTag} OpenWebImagePicker exception: {ex}");
            }
#else
            Debug.LogWarning($"{LogTag} OpenWebImagePicker called in non-Web build");
#endif
        }

        private void OnWebImageSelected(Texture2D texture)
        {
            Debug.Log($"{LogTag} OnWebImageSelected called");

            if (texture == null)
            {
                Debug.LogWarning($"{LogTag} OnWebImageSelected: texture is null");
                return;
            }

            Debug.Log($"{LogTag} Web image: {texture.width}x{texture.height}, format={texture.format}");
            LoadReferenceImage(texture);
        }

        private void OnWebImageCancelled()
        {
            Debug.Log($"{LogTag} Web file picker cancelled by user");
        }

        private static string SelectImageFile()
        {
#if UNITY_EDITOR
            return EditorUtility.OpenFilePanel("选择参考图", "", "png,jpg,jpeg,bmp,tga");
#elif UNITY_STANDALONE_WIN || UNITY_STANDALONE
            try
            {
                using (var dialog = new System.Windows.Forms.OpenFileDialog())
                {
                    dialog.Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.tga)|*.png;*.jpg;*.jpeg;*.bmp;*.tga|All files (*.*)|*.*";
                    dialog.Title = "选择参考图";
                    if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        return dialog.FileName;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"{LogTag} Standalone file dialog exception: {ex.Message}");
            }
            return null;
#else
            Debug.LogWarning($"{LogTag} SelectImageFile: no file picker available on platform {Application.platform}");
            return null;
#endif
        }

        // === 图片裁切核心 ===

        /// <summary>
        /// 加载参考图并按网格裁切为 Sprite 数组。
        ///
        /// 注意：这里直接从源纹理按子矩形裁切 Sprite，不读取像素、不做 GPU 回读，
        /// 因此兼容 isReadable=false 的纹理（如 WebGL/Luna 中台注入的 LunaPlaygroundAsset）。
        /// 读取像素会触发两类 WebGL/Luna 问题：
        ///   1. 不可读纹理 GetPixels32 返回全透明数据 → 参考图变透明；
        ///   2. Graphics.Blit + RenderTexture.ReadPixels 的 GPU 回读会破坏 WebGL 帧缓冲 → 全屏紫色。
        /// </summary>
        /// <param name="source">源纹理。</param>
        /// <param name="destroySource">
        /// 是否在清除参考图时销毁源纹理。默认 true 用于文件/网页等运行时临时纹理；
        /// 传入中台配置（LunaPlaygroundAsset）等共享资源纹理时应传 false，避免销毁共享资源。
        /// </param>
        public void LoadReferenceImage(Texture2D source, bool destroySource = true)
        {
            if (source == null)
            {
                Debug.LogWarning($"{LogTag} LoadReferenceImage called with null source");
                return;
            }

            if (source.width < gridWidth || source.height < gridHeight)
            {
                Debug.LogWarning($"{LogTag} 源图像素过小（{source.width}x{source.height}，需至少 {gridWidth}x{gridHeight}），参考图加载取消");
                return;
            }

            Debug.Log($"{LogTag} LoadReferenceImage: source={source.width}x{source.height}, grid={gridWidth}x{gridHeight}");

            DestroySlicedSprites();

            // 按网格从源纹理直接裁切子矩形 Sprite。
            // 每个格子显示源图中对应的矩形区域，与"缩放后裁切"在视觉上等效，
            // 且相邻格子边界上的采样正好是相邻内容，图片天然连续无缝。
            var cellW = (float)source.width / gridWidth;
            var cellH = (float)source.height / gridHeight;
            slicedSprites = new Sprite[gridWidth * gridHeight];

            for (var y = 0; y < gridHeight; y++)
            {
                for (var x = 0; x < gridWidth; x++)
                {
                    // Chessboard y=0 是最底行，Unity Texture2D texY=0 也是最底行，同向不翻转
                    var rect = new Rect(x * cellW, y * cellH, cellW, cellH);
                    slicedSprites[y * gridWidth + x] = Sprite.Create(
                        source,
                        rect,
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0,
                        SpriteMeshType.FullRect);
                }
            }

            // 纹理所有权：
            //   destroySource=true（运行时临时纹理）→ 本控制器接管，清除时销毁；
            //   destroySource=false（Luna 共享资源纹理）→ sourceTexture 置空，绝不销毁。
            sourceTexture = destroySource ? source : null;

            eventBus?.Publish(new ReferenceImageLoadedEvent(gridWidth, gridHeight));
            Debug.Log($"{LogTag} Reference image loaded and sliced: {gridWidth}x{gridHeight} = {slicedSprites.Length} sprites");
        }

        /// <summary>
        /// 清除参考图，释放所有裁切 Sprite，恢复方块原始外观。
        /// </summary>
        public void ClearReferenceImage()
        {
            Debug.Log($"{LogTag} ClearReferenceImage called, hadImage={HasReferenceImage}");
            RestoreAllOccupiedCells();
            DestroySlicedSprites();

            eventBus?.Publish(new ReferenceImageClearedEvent());
        }

        private void DestroySlicedSprites()
        {
            if (slicedSprites != null)
            {
                for (var i = 0; i < slicedSprites.Length; i++)
                {
                    if (slicedSprites[i] != null)
                    {
                        UnityEngine.Object.Destroy(slicedSprites[i]);
                        slicedSprites[i] = null;
                    }
                }
                slicedSprites = null;
            }

            if (sourceTexture != null)
            {
                UnityEngine.Object.Destroy(sourceTexture);
                sourceTexture = null;
            }
        }

        private Sprite GetReferenceSprite(int x, int y)
        {
            if (slicedSprites == null || x < 0 || x >= gridWidth || y < 0 || y >= gridHeight)
            {
                return null;
            }

            return slicedSprites[y * gridWidth + x];
        }

        // === 每帧贴图替换 ===

        /// <summary>
        /// 每帧强制恢复参考图覆盖。在 Update 的末尾被调用，
        /// 确保在 ClearPreview / SetCells / UpdateBlockDisplay 之后立即恢复。
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (HasReferenceImage)
            {
                ReapplyOverlay();
            }
        }

        private void ReapplyOverlay()
        {
            if (gridView == null || chessboard == null)
            {
                return;
            }

            for (var y = 0; y < gridHeight; y++)
            {
                for (var x = 0; x < gridWidth; x++)
                {
                    var pos = new Vector2Int(x, y);

                    bool isOccupied = chessboard.HasBlockAt(pos);

                    var cellView = gridView.GetCellView(pos);
                    if (cellView == null)
                    {
                        continue;
                    }

                    var expectedSprite = GetReferenceSprite(x, y);
                    if (expectedSprite == null)
                    {
                        continue;
                    }

                    // 已放置方块：覆盖 blockRenderer
                    if (isOccupied)
                    {
                        cellView.SetReferenceSprite(expectedSprite);
                    }

                    // 正在预览的格子：覆盖 previewRenderer
                    if (cellView.IsShowingPreview)
                    {
                        cellView.SetPreviewReferenceSprite(expectedSprite);
                    }
                }
            }
        }

        /// <summary>
        /// 替换拖拽虚影的贴图。由 SceneInitializer 在拖拽期间调用。
        /// 只在放置预览有效（targetGridView != null）时才覆盖 ShapeView 的 Sprite，
        /// 预览消失时调用 RestoreShapeViewOriginal 恢复。
        /// </summary>
        /// <param name="shapeView">当前拖拽的 ShapeView</param>
        /// <param name="anchorPosition">形状锚点在棋盘上的网格坐标</param>
        /// <param name="hasValidPreview">是否有有效的放置预览位置</param>
        public void ReapplyGhostOverlay(ShapeView shapeView, Vector2Int anchorPosition, bool hasValidPreview)
        {
            if (shapeView == null || !HasReferenceImage || gridView == null)
            {
                return;
            }

            if (!hasValidPreview)
            {
                // 预览无效（ShapeView 不在棋盘上），恢复原始外观
                if (shapeView.HasReferenceImageOverlay)
                {
                    shapeView.RestoreOriginalSprites();
                }
                return;
            }

            var shape = shapeView.Shape;
            if (shape == null)
            {
                return;
            }

            var renderers = shapeView.GetBlockRenderers();
            if (renderers == null || renderers.Count == 0)
            {
                return;
            }

            // 首次覆盖前缓存原始 Sprite
            shapeView.MarkReferenceImageOverlay();

            var offsets = shape.GetRotatedOffsets();
            var gridConfig = chessboard?.Config;

            for (var i = 0; i < renderers.Count && i < offsets.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

                // 计算该方块在棋盘上的坐标
                var boardX = anchorPosition.x + offsets[i].x;
                var boardY = anchorPosition.y + offsets[i].y;

                var expectedSprite = GetReferenceSprite(boardX, boardY);
                if (expectedSprite != null && renderer.sprite != expectedSprite)
                {
                    renderer.sprite = expectedSprite;
                    // 保持当前透明度，只把 RGB 设为白色
                    var c = renderer.color;
                    renderer.color = new Color(1f, 1f, 1f, c.a);

                    // 参考图缩放：使用格子步距（cellSize + spacing）作为目标尺寸
                    // 使相邻参考图 Sprite 无缝拼合，消除 CellSpacing 导致的间隙
                    if (gridConfig != null)
                    {
                        float spacing = gridConfig.CellSpacing / SpriteUtils.DefaultPixelsPerUnit;
                        float targetWorldSize = gridView.CellSize + spacing;
                        Vector2 spriteWorldSize = expectedSprite.bounds.size;
                        float scaleX = spriteWorldSize.x > Mathf.Epsilon ? targetWorldSize / spriteWorldSize.x : targetWorldSize;
                        float scaleY = spriteWorldSize.y > Mathf.Epsilon ? targetWorldSize / spriteWorldSize.y : targetWorldSize;
                        renderer.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                    }
                }
            }
        }

        private void RestoreAllOccupiedCells()
        {
            if (gridView == null || chessboard == null)
            {
                return;
            }

            for (var y = 0; y < gridHeight; y++)
            {
                for (var x = 0; x < gridWidth; x++)
                {
                    var pos = new Vector2Int(x, y);
                    if (!chessboard.HasBlockAt(pos))
                    {
                        continue;
                    }

                    var cellView = gridView.GetCellView(pos);
                    if (cellView != null)
                    {
                        cellView.RestoreOriginalBlock();
                    }
                }
            }
        }

        public void Dispose()
        {
            if (referenceImageButton != null)
            {
                referenceImageButton.onClick.RemoveAllListeners();
                referenceImageButton = null;
            }

            ClearReferenceImage();
        }
    }
}
