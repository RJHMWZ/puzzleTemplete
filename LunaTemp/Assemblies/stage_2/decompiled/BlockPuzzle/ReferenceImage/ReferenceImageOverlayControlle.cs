using System;
using System.Collections.Generic;
using System.IO;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Views;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.ReferenceImage
{
	public class ReferenceImageOverlayController : IDisposable
	{
		private const string LogTag = "[RefImageOverlay]";

		private readonly GridView gridView;

		private readonly Chessboard chessboard;

		private readonly IEventBus eventBus;

		private int gridWidth;

		private int gridHeight;

		private Sprite[] slicedSprites;

		private Texture2D sourceTexture;

		private Button referenceImageButton;

		public bool HasReferenceImage => slicedSprites != null && slicedSprites.Length != 0;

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

		private static bool IsWebEnvironment()
		{
			return WebGLImagePickerBridge.IsWebEnvironment();
		}

		public void OpenImageFilePicker()
		{
			Debug.Log(string.Format("{0} OpenImageFilePicker called, platform={1}, isWeb={2}", "[RefImageOverlay]", Application.platform, IsWebEnvironment()));
			if (IsWebEnvironment())
			{
				OpenWebImagePicker();
				return;
			}
			string path = SelectImageFile();
			if (string.IsNullOrEmpty(path))
			{
				Debug.Log("[RefImageOverlay] File selection cancelled or no path returned");
				return;
			}
			Debug.Log("[RefImageOverlay] File selected: " + path);
			try
			{
				byte[] bytes = File.ReadAllBytes(path);
				Debug.Log(string.Format("{0} File read OK, size={1} bytes", "[RefImageOverlay]", bytes.Length));
				Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
				if (!texture.LoadImage(bytes))
				{
					Debug.LogWarning("[RefImageOverlay] Texture2D.LoadImage failed for file: " + path);
					UnityEngine.Object.Destroy(texture);
					return;
				}
				Debug.Log(string.Format("{0} Image loaded: {1}x{2}, format={3}", "[RefImageOverlay]", texture.width, texture.height, texture.format));
				LoadReferenceImage(texture);
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("{0} Exception reading image file: {1}", "[RefImageOverlay]", ex));
			}
		}

		private void OpenWebImagePicker()
		{
			Debug.Log("[RefImageOverlay] Opening Web file picker via ExternalEval");
			try
			{
				WebGLImagePickerBridge.OpenFilePicker("image/png,image/jpeg,image/bmp", OnWebImageSelected, OnWebImageCancelled);
				Debug.Log("[RefImageOverlay] Web file picker opened, waiting for user selection...");
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("{0} OpenWebImagePicker exception: {1}", "[RefImageOverlay]", ex));
			}
		}

		private void OnWebImageSelected(Texture2D texture)
		{
			Debug.Log("[RefImageOverlay] OnWebImageSelected called");
			if (texture == null)
			{
				Debug.LogWarning("[RefImageOverlay] OnWebImageSelected: texture is null");
				return;
			}
			Debug.Log(string.Format("{0} Web image: {1}x{2}, format={3}", "[RefImageOverlay]", texture.width, texture.height, texture.format));
			LoadReferenceImage(texture);
		}

		private void OnWebImageCancelled()
		{
			Debug.Log("[RefImageOverlay] Web file picker cancelled by user");
		}

		private static string SelectImageFile()
		{
			Debug.LogWarning(string.Format("{0} SelectImageFile: no file picker available on platform {1}", "[RefImageOverlay]", Application.platform));
			return null;
		}

		public void LoadReferenceImage(Texture2D source, bool destroySource = true)
		{
			if (source == null)
			{
				Debug.LogWarning("[RefImageOverlay] LoadReferenceImage called with null source");
				return;
			}
			if (source.width < gridWidth || source.height < gridHeight)
			{
				Debug.LogWarning(string.Format("{0} 源图像素过小（{1}x{2}，需至少 {3}x{4}），参考图加载取消", "[RefImageOverlay]", source.width, source.height, gridWidth, gridHeight));
				return;
			}
			Debug.Log(string.Format("{0} LoadReferenceImage: source={1}x{2}, grid={3}x{4}", "[RefImageOverlay]", source.width, source.height, gridWidth, gridHeight));
			DestroySlicedSprites();
			float cellW = (float)source.width / (float)gridWidth;
			float cellH = (float)source.height / (float)gridHeight;
			slicedSprites = new Sprite[gridWidth * gridHeight];
			for (int y = 0; y < gridHeight; y++)
			{
				for (int x = 0; x < gridWidth; x++)
				{
					Rect rect = new Rect((float)x * cellW, (float)y * cellH, cellW, cellH);
					slicedSprites[y * gridWidth + x] = Sprite.Create(source, rect, new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
				}
			}
			sourceTexture = (destroySource ? source : null);
			eventBus?.Publish(new ReferenceImageLoadedEvent(gridWidth, gridHeight));
			Debug.Log(string.Format("{0} Reference image loaded and sliced: {1}x{2} = {3} sprites", "[RefImageOverlay]", gridWidth, gridHeight, slicedSprites.Length));
		}

		public void ClearReferenceImage()
		{
			Debug.Log(string.Format("{0} ClearReferenceImage called, hadImage={1}", "[RefImageOverlay]", HasReferenceImage));
			RestoreAllOccupiedCells();
			DestroySlicedSprites();
			eventBus?.Publish(new ReferenceImageClearedEvent());
		}

		private void DestroySlicedSprites()
		{
			if (slicedSprites != null)
			{
				for (int i = 0; i < slicedSprites.Length; i++)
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
			for (int y = 0; y < gridHeight; y++)
			{
				for (int x = 0; x < gridWidth; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					bool isOccupied = chessboard.HasBlockAt(pos);
					CellView cellView = gridView.GetCellView(pos);
					if (cellView == null)
					{
						continue;
					}
					Sprite expectedSprite = GetReferenceSprite(x, y);
					if (!(expectedSprite == null))
					{
						if (isOccupied)
						{
							cellView.SetReferenceSprite(expectedSprite);
						}
						if (cellView.IsShowingPreview)
						{
							cellView.SetPreviewReferenceSprite(expectedSprite);
						}
					}
				}
			}
		}

		public void ReapplyGhostOverlay(ShapeView shapeView, Vector2Int anchorPosition, bool hasValidPreview)
		{
			if (shapeView == null || !HasReferenceImage || gridView == null)
			{
				return;
			}
			if (!hasValidPreview)
			{
				if (shapeView.HasReferenceImageOverlay)
				{
					shapeView.RestoreOriginalSprites();
				}
				return;
			}
			Shape shape = shapeView.Shape;
			if (shape == null)
			{
				return;
			}
			List<SpriteRenderer> renderers = shapeView.GetBlockRenderers();
			if (renderers == null || renderers.Count == 0)
			{
				return;
			}
			shapeView.MarkReferenceImageOverlay();
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			GridConfig gridConfig = chessboard?.Config;
			for (int i = 0; i < renderers.Count && i < offsets.Length; i++)
			{
				SpriteRenderer renderer = renderers[i];
				if (renderer == null || !renderer.enabled)
				{
					continue;
				}
				int boardX = anchorPosition.x + offsets[i].x;
				int boardY = anchorPosition.y + offsets[i].y;
				Sprite expectedSprite = GetReferenceSprite(boardX, boardY);
				if (expectedSprite != null && renderer.sprite != expectedSprite)
				{
					renderer.sprite = expectedSprite;
					renderer.color = new Color(1f, 1f, 1f, renderer.color.a);
					if (gridConfig != null)
					{
						float spacing = gridConfig.CellSpacing / 100f;
						float targetWorldSize = gridView.CellSize + spacing;
						Vector2 spriteWorldSize = expectedSprite.bounds.size;
						float scaleX = ((spriteWorldSize.x > Mathf.Epsilon) ? (targetWorldSize / spriteWorldSize.x) : targetWorldSize);
						float scaleY = ((spriteWorldSize.y > Mathf.Epsilon) ? (targetWorldSize / spriteWorldSize.y) : targetWorldSize);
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
			for (int y = 0; y < gridHeight; y++)
			{
				for (int x = 0; x < gridWidth; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					if (chessboard.HasBlockAt(pos))
					{
						CellView cellView = gridView.GetCellView(pos);
						if (cellView != null)
						{
							cellView.RestoreOriginalBlock();
						}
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
