using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class MatchPreviewFeedbackPlayer : FeedbackPlayer
	{
		[Header("材质设置")]
		[Tooltip("预先创建的变白材质（Luna/WebGL需要提前创建）")]
		[SerializeField]
		private Material preCreatedWhiteMaterial;

		[Header("高亮设置")]
		[Tooltip("变白强度（0=原色，1=纯白）")]
		[Range(0f, 1f)]
		[SerializeField]
		private float whiteIntensity = 0.6f;

		[Header("区块消除设置")]
		[Tooltip("是否检测区块消除（3x3等）")]
		[SerializeField]
		private bool detectBlockClear = true;

		[Tooltip("区块宽度")]
		[SerializeField]
		private int blockWidth = 3;

		[Tooltip("区块高度")]
		[SerializeField]
		private int blockHeight = 3;

		private HashSet<Vector2Int> highlightedPositions = new HashSet<Vector2Int>();

		private Dictionary<Vector2Int, SpriteRenderer> highlightedRenderers = new Dictionary<Vector2Int, SpriteRenderer>();

		private Dictionary<Vector2Int, Material> originalMaterials = new Dictionary<Vector2Int, Material>();

		private GridView currentGridView;

		private List<SpriteRenderer> highlightedShapeRenderers = new List<SpriteRenderer>();

		private List<Material> originalShapeMaterials = new List<Material>();

		private HashSet<Vector2Int> lastPreviewPositions = new HashSet<Vector2Int>();

		private Material whiteMaterial;

		private static readonly int WhiteAmountProperty = Shader.PropertyToID("_WhiteAmount");

		private void Awake()
		{
			CreateWhiteMaterial();
		}

		private void CreateWhiteMaterial()
		{
			if (preCreatedWhiteMaterial != null)
			{
				whiteMaterial = preCreatedWhiteMaterial;
				return;
			}
			Shader whiteShader = Shader.Find("Custom/SpriteWhite");
			if (whiteShader != null)
			{
				whiteMaterial = new Material(whiteShader);
				return;
			}
			Debug.LogWarning("[MatchPreviewFeedbackPlayer] Custom/SpriteWhite shader not found, and no preCreatedWhiteMaterial assigned. Preview highlight will not work.");
			whiteMaterial = new Material(Shader.Find("Sprites/Default"));
		}

		public override bool CanPlay(FeedbackContext context)
		{
			if (context == null)
			{
				return false;
			}
			return context.EventType == GameEventType.ShapeDragPreview || context.EventType == GameEventType.ShapePlaced || context.EventType == GameEventType.ShapeDropCancelled;
		}

		public override void Play(FeedbackContext context)
		{
			if (context != null)
			{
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
		}

		private void HandleDragPreview(FeedbackContext context)
		{
			if (context.Chessboard == null || context.Shape == null || !context.IsValidPlacement)
			{
				ClearHighlights();
				return;
			}
			GridView gridView = context.GridView;
			if (gridView == null)
			{
				ClearHighlights();
				return;
			}
			HashSet<Vector2Int> matchPositions = SimulateAndFindMatches(context.Chessboard, context.Shape, context.GridPosition);
			if (!IsSamePreview(matchPositions, gridView))
			{
				UpdateHighlights(gridView, context.Shape, context.GridPosition, matchPositions, context.DragShapeView);
			}
		}

		private HashSet<Vector2Int> SimulateAndFindMatches(Chessboard chessboard, Shape shape, Vector2Int position)
		{
			HashSet<Vector2Int> result = new HashSet<Vector2Int>();
			if (chessboard?.Config == null || shape == null)
			{
				return result;
			}
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			HashSet<Vector2Int> tempOccupied = new HashSet<Vector2Int>();
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					Cell cell = chessboard.Cells[x, y];
					if (cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
					{
						tempOccupied.Add(new Vector2Int(x, y));
					}
				}
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			Vector2Int[] array = offsets;
			foreach (Vector2Int offset in array)
			{
				Vector2Int pos = position + offset;
				if (chessboard.IsValidPosition(pos))
				{
					tempOccupied.Add(pos);
				}
			}
			for (int y4 = 0; y4 < height; y4++)
			{
				if (!IsRowFull(chessboard, tempOccupied, y4, width))
				{
					continue;
				}
				for (int x2 = 0; x2 < width; x2++)
				{
					if (chessboard.Cells[x2, y4].State != CellState.Unavailable)
					{
						result.Add(new Vector2Int(x2, y4));
					}
				}
			}
			for (int x4 = 0; x4 < width; x4++)
			{
				if (!IsColumnFull(chessboard, tempOccupied, x4, height))
				{
					continue;
				}
				for (int y2 = 0; y2 < height; y2++)
				{
					if (chessboard.Cells[x4, y2].State != CellState.Unavailable)
					{
						result.Add(new Vector2Int(x4, y2));
					}
				}
			}
			if (detectBlockClear)
			{
				int blocksX = width / blockWidth;
				int blocksY = height / blockHeight;
				for (int bx = 0; bx < blocksX; bx++)
				{
					for (int by = 0; by < blocksY; by++)
					{
						if (!IsBlockFull(chessboard, tempOccupied, bx, by))
						{
							continue;
						}
						int startX = bx * blockWidth;
						int startY = by * blockHeight;
						for (int x3 = startX; x3 < startX + blockWidth; x3++)
						{
							for (int y3 = startY; y3 < startY + blockHeight; y3++)
							{
								if (chessboard.IsValidPosition(new Vector2Int(x3, y3)) && chessboard.Cells[x3, y3].State != CellState.Unavailable)
								{
									result.Add(new Vector2Int(x3, y3));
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
				if (chessboard.Cells[x, y].State != CellState.Unavailable && !occupied.Contains(new Vector2Int(x, y)))
				{
					return false;
				}
			}
			return true;
		}

		private bool IsColumnFull(Chessboard chessboard, HashSet<Vector2Int> occupied, int x, int height)
		{
			for (int y = 0; y < height; y++)
			{
				if (chessboard.Cells[x, y].State != CellState.Unavailable && !occupied.Contains(new Vector2Int(x, y)))
				{
					return false;
				}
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
					Vector2Int pos = new Vector2Int(x, y);
					if (!chessboard.IsValidPosition(pos))
					{
						return false;
					}
					if (chessboard.Cells[x, y].State != CellState.Unavailable && !occupied.Contains(pos))
					{
						return false;
					}
				}
			}
			return true;
		}

		private bool IsSamePreview(HashSet<Vector2Int> positions, GridView gridView)
		{
			if (gridView != currentGridView)
			{
				return false;
			}
			if (positions.Count != lastPreviewPositions.Count)
			{
				return false;
			}
			foreach (Vector2Int pos in positions)
			{
				if (!lastPreviewPositions.Contains(pos))
				{
					return false;
				}
			}
			return true;
		}

		private void UpdateHighlights(GridView gridView, Shape shape, Vector2Int gridPosition, HashSet<Vector2Int> matchPositions, ShapeView shapeView)
		{
			ClearHighlights();
			currentGridView = gridView;
			if (matchPositions.Count == 0)
			{
				return;
			}
			Vector2Int[] shapeOffsets = shape.GetRotatedOffsets();
			HashSet<Vector2Int> shapePositions = new HashSet<Vector2Int>();
			for (int j = 0; j < shapeOffsets.Length; j++)
			{
				shapePositions.Add(gridPosition + shapeOffsets[j]);
			}
			foreach (Vector2Int pos2 in matchPositions)
			{
				if (shapePositions.Contains(pos2))
				{
					continue;
				}
				CellView cellView = gridView.GetCellView(pos2);
				if (cellView != null)
				{
					SpriteRenderer blockRenderer = cellView.GetBlockRenderer();
					if (blockRenderer != null && blockRenderer.enabled)
					{
						highlightedPositions.Add(pos2);
						lastPreviewPositions.Add(pos2);
						highlightedRenderers[pos2] = blockRenderer;
						originalMaterials[pos2] = blockRenderer.sharedMaterial;
						ApplyWhiteMaterial(blockRenderer);
					}
				}
			}
			if (shapeView != null)
			{
				List<SpriteRenderer> shapeRenderers = shapeView.GetBlockRenderers();
				for (int i = 0; i < shapeOffsets.Length && i < shapeRenderers.Count; i++)
				{
					Vector2Int worldPos = gridPosition + shapeOffsets[i];
					if (matchPositions.Contains(worldPos))
					{
						SpriteRenderer renderer = shapeRenderers[i];
						if (renderer != null)
						{
							highlightedShapeRenderers.Add(renderer);
							originalShapeMaterials.Add(renderer.sharedMaterial);
							ApplyWhiteMaterial(renderer);
						}
					}
				}
			}
			foreach (Vector2Int pos in matchPositions)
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
			foreach (KeyValuePair<Vector2Int, SpriteRenderer> kvp in highlightedRenderers)
			{
				Vector2Int pos = kvp.Key;
				SpriteRenderer renderer2 = kvp.Value;
				if (renderer2 != null && originalMaterials.TryGetValue(pos, out var originalMat2))
				{
					if (renderer2.material != originalMat2)
					{
						Object.Destroy(renderer2.material);
					}
					renderer2.sharedMaterial = originalMat2;
				}
			}
			for (int i = 0; i < highlightedShapeRenderers.Count; i++)
			{
				SpriteRenderer renderer = highlightedShapeRenderers[i];
				if (renderer != null && i < originalShapeMaterials.Count)
				{
					Material originalMat = originalShapeMaterials[i];
					if (renderer.material != originalMat)
					{
						Object.Destroy(renderer.material);
					}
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
			if (whiteMaterial != null && whiteMaterial != preCreatedWhiteMaterial)
			{
				Object.Destroy(whiteMaterial);
				whiteMaterial = null;
			}
		}
	}
}
