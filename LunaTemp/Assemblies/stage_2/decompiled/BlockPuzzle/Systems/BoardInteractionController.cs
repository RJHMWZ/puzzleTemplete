using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Feedback;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Views;
using MechanicPuzzle.Preview;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class BoardInteractionController : MonoBehaviour
	{
		[Header("引用")]
		[SerializeField]
		private InputHandler inputHandler;

		[SerializeField]
		private Transform shapeViewContainer;

		[Header("设置")]
		[SerializeField]
		private float baseDragOffsetY = 30f;

		[SerializeField]
		private float perBlockOffsetY = 15f;

		[SerializeField]
		private float clickPositionFactor = 0.5f;

		[SerializeField]
		private int rotationDegrees = 90;

		[SerializeField]
		private bool hidePreviewWhenCannotPlace = true;

		private float dynamicDragOffsetY;

		private GameSession gameSession;

		private IEventBus eventBus;

		private List<GridView> gridViews = new List<GridView>();

		private ShapeView currentShapeView;

		private Shape currentShape;

		private bool isDraggingShape;

		private GridView targetGridView;

		private Vector2Int targetGridPosition;

		private List<Vector2Int> highlightedCells = new List<Vector2Int>();

		private GridView sourceGridView;

		private List<Vector2Int> sourcePositions = new List<Vector2Int>();

		private Block[] sourceBlocks;

		private bool isDraggingFromBoard;

		private Vector3 dragOffset;

		private float lastInteractionTime;

		private bool isProcessingInteraction;

		private List<int> cachedPreviewRows = new List<int>();

		private List<int> cachedPreviewColumns = new List<int>();

		private float lastPreviewUpdateTime;

		private const float PREVIEW_UPDATE_INTERVAL = 0.05f;

		private Vector2Int lastPreviewPosition = new Vector2Int(int.MinValue, int.MinValue);

		private GridView lastPreviewGridView;

		public bool IsDraggingShape => isDraggingShape;

		public Shape CurrentShape => currentShape;

		public ShapeView CurrentShapeView => currentShapeView;

		public Vector2Int CurrentDragGridPosition => targetGridPosition;

		public bool HasValidPlacementPreview => isDraggingShape && targetGridView != null && currentShapeView != null && currentShapeView.IsValidPlacement;

		private void Awake()
		{
			if (shapeViewContainer == null)
			{
				GameObject container = new GameObject("ShapeViewContainer");
				container.transform.SetParent(base.transform);
				shapeViewContainer = container.transform;
			}
		}

		public void Initialize(GameSession session, IEventBus eventBus, List<GridView> views)
		{
			gameSession = session;
			this.eventBus = eventBus;
			gridViews = views ?? new List<GridView>();
			if (inputHandler == null)
			{
				inputHandler = GetComponent<InputHandler>();
			}
			if (inputHandler != null)
			{
				inputHandler.OnPointerDown += HandlePointerDown;
				inputHandler.OnPointerDrag += HandlePointerDrag;
				inputHandler.OnPointerUp += HandlePointerUp;
				inputHandler.OnDoubleTap += HandleDoubleTap;
			}
		}

		public void AddGridView(GridView gridView)
		{
			if (gridView != null && !gridViews.Contains(gridView))
			{
				gridViews.Add(gridView);
			}
		}

		public void RemoveGridView(GridView gridView)
		{
			gridViews.Remove(gridView);
		}

		private void HandlePointerDown(Vector3 worldPosition)
		{
			SoundFeedbackPlayer.UnlockWebAudioFromUserGestureForAll();
			MechanicAudioPlayer.Instance?.UnlockWebAudioFromUserGesture();
			if (gameSession == null || gameSession.State != 0 || isDraggingShape || isProcessingInteraction || Time.time - lastInteractionTime < 0.03f)
			{
				return;
			}
			isProcessingInteraction = true;
			lastInteractionTime = Time.time;
			try
			{
				GridView gridView = GetGridViewAtPosition(worldPosition);
				if (gridView?.Chessboard == null)
				{
					return;
				}
				Vector2Int gridPos = gridView.WorldToGridPosition(worldPosition);
				Chessboard chessboard = gridView.Chessboard;
				if (!chessboard.Config.AllowRemoveShape)
				{
					return;
				}
				if (chessboard.Config.ClickAnywhereToPickup)
				{
					Vector2Int? firstBlockPos = FindFirstBlockPosition(chessboard);
					if (firstBlockPos.HasValue)
					{
						StartDraggingFromBoard(gridView, firstBlockPos.Value, worldPosition);
					}
				}
				else if (chessboard.HasBlockAt(gridPos))
				{
					StartDraggingFromBoard(gridView, gridPos, worldPosition);
				}
			}
			finally
			{
				isProcessingInteraction = false;
			}
		}

		private void StartDraggingFromBoard(GridView gridView, Vector2Int clickPos, Vector3 worldPosition)
		{
			Chessboard chessboard = gridView.Chessboard;
			List<Vector2Int> removedPositions;
			Block[] removedBlocks = ((chessboard.Config.RemoveMode != ShapeRemoveMode.ByConnectedBlocks) ? chessboard.RemoveShapeAt(clickPos, out removedPositions) : chessboard.RemoveConnectedBlocksAt(clickPos, out removedPositions));
			if (removedBlocks != null && removedBlocks.Length != 0)
			{
				sourceGridView = gridView;
				sourcePositions = new List<Vector2Int>(removedPositions);
				sourceBlocks = removedBlocks;
				isDraggingFromBoard = true;
				Vector2Int anchorPos = removedPositions[0];
				Vector3 anchorWorldPos = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(anchorPos));
				dragOffset = anchorWorldPos - worldPosition;
				gridView.UpdateDirtyCells();
				Vector2Int[] offsets = new Vector2Int[removedPositions.Count];
				for (int i = 0; i < removedPositions.Count; i++)
				{
					offsets[i] = removedPositions[i] - anchorPos;
				}
				Shape tempShape = new Shape(removedBlocks, offsets);
				CalculateDynamicOffset(tempShape, clickPos, removedPositions);
				eventBus?.Publish(new ShapePickedUpEvent(tempShape, worldPosition, chessboard, true));
				StartDraggingShape(tempShape, worldPosition);
				UpdatePlacementPreview(worldPosition);
			}
		}

		private void CalculateDynamicOffset(Shape shape, Vector2Int clickPos, List<Vector2Int> positions)
		{
			if (shape == null || positions == null || positions.Count == 0)
			{
				dynamicDragOffsetY = baseDragOffsetY;
				return;
			}
			int blockCount = shape.Blocks.Length;
			float sizeOffset = baseDragOffsetY + (float)(blockCount - 1) * perBlockOffsetY;
			int minY = int.MaxValue;
			int maxY = int.MinValue;
			foreach (Vector2Int pos in positions)
			{
				minY = Mathf.Min(minY, pos.y);
				maxY = Mathf.Max(maxY, pos.y);
			}
			float clickRelativeY = 0.5f;
			if (maxY > minY)
			{
				clickRelativeY = (float)(clickPos.y - minY) / (float)(maxY - minY);
			}
			float positionMultiplier = 1f + (1f - clickRelativeY) * clickPositionFactor;
			dynamicDragOffsetY = sizeOffset * positionMultiplier;
		}

		private void HandlePointerDrag(Vector3 worldPosition, Vector3 delta)
		{
			if (isDraggingShape && !(currentShapeView == null))
			{
				if (gameSession != null && gameSession.State != 0)
				{
					EndDrag();
					return;
				}
				Vector3 dragPosition = worldPosition + dragOffset + new Vector3(0f, dynamicDragOffsetY / 100f, 0f);
				currentShapeView.SetPosition(dragPosition);
				UpdatePlacementPreview(worldPosition);
			}
		}

		private void HandlePointerUp(Vector3 worldPosition)
		{
			if (!isDraggingShape)
			{
				return;
			}
			lastInteractionTime = Time.time;
			try
			{
				bool placedSuccessfully = false;
				bool gameEnded = gameSession != null && gameSession.State != GameState.Playing;
				if (!gameEnded && targetGridView != null && currentShapeView != null && currentShapeView.IsValidPlacement)
				{
					placedSuccessfully = TryPlaceCurrentShape();
				}
				if (!placedSuccessfully && isDraggingFromBoard)
				{
					ReturnShapeToSource();
					eventBus?.Publish(new ShapeDropCancelledEvent(currentShape, gameEnded ? "GameEnded" : "PlacementFailed"));
				}
				else if (!placedSuccessfully)
				{
					if (!gameEnded && targetGridView?.Chessboard != null && currentShape != null && Debug.isDebugBuild)
					{
						Debug.LogWarning($"[BoardInteraction] 拖放位置无效: gridPosition=({targetGridPosition.x},{targetGridPosition.y}), reason={targetGridView.Chessboard.GetPlacementFailureReason(currentShape, targetGridPosition)}");
					}
					eventBus?.Publish(new ShapeDropCancelledEvent(currentShape, gameEnded ? "GameEnded" : "InvalidPosition"));
				}
				EndDrag();
			}
			catch (Exception ex)
			{
				Debug.LogError("[BoardInteractionController] HandlePointerUp 异常: " + ex.Message);
				EndDrag();
			}
		}

		private void ReturnShapeToSource()
		{
			if (sourceGridView?.Chessboard == null || sourceBlocks == null || sourcePositions.Count == 0)
			{
				return;
			}
			Chessboard chessboard = sourceGridView.Chessboard;
			int count = Mathf.Min(sourceBlocks.Length, sourcePositions.Count);
			if (count == 0)
			{
				return;
			}
			bool canPlaceAll = true;
			for (int k = 0; k < count; k++)
			{
				Vector2Int pos2 = sourcePositions[k];
				if (!chessboard.IsValidPosition(pos2))
				{
					canPlaceAll = false;
					break;
				}
				Cell cell2 = chessboard.GetCell(pos2);
				if (cell2 == null || !cell2.CanPlaceBlock)
				{
					canPlaceAll = false;
					break;
				}
			}
			if (canPlaceAll && count > 1)
			{
				Vector2Int anchorPos = sourcePositions[0];
				Vector2Int[] offsets = new Vector2Int[count];
				for (int j = 0; j < count; j++)
				{
					offsets[j] = sourcePositions[j] - anchorPos;
				}
				Shape tempShape = new Shape(sourceBlocks, offsets);
				chessboard.PlaceShapeBySystem(tempShape, anchorPos);
			}
			else
			{
				for (int i = 0; i < count; i++)
				{
					Vector2Int pos = sourcePositions[i];
					if (chessboard.IsValidPosition(pos))
					{
						Cell cell = chessboard.GetCell(pos);
						if (cell != null && cell.CanPlaceBlock)
						{
							chessboard.PlaceSingleBlockBySystem(pos, sourceBlocks[i]);
						}
					}
				}
			}
			sourceGridView.UpdateDirtyCells();
		}

		private void HandleDoubleTap(Vector3 worldPosition)
		{
		}

		public void StartDraggingShape(Shape shape, Vector3 startPosition)
		{
			if (shape != null)
			{
				currentShape = shape;
				isDraggingShape = true;
				if (currentShapeView == null)
				{
					currentShapeView = CreateShapeView();
				}
				float cellSize = 50f;
				GridConfig gridConfig = null;
				if (gridViews.Count > 0 && gridViews[0].Chessboard != null)
				{
					cellSize = gridViews[0].CellSize;
					gridConfig = gridViews[0].Chessboard.Config;
				}
				currentShapeView.Initialize(shape, cellSize, gridConfig);
				currentShapeView.SetActive(true);
				currentShapeView.StartDrag();
				if (dragOffset == Vector3.zero)
				{
					CalculateDynamicOffsetForShape(shape);
					Vector3 dragPosition2 = startPosition + new Vector3(0f, dynamicDragOffsetY / 100f, 0f);
					currentShapeView.SetPosition(dragPosition2);
				}
				else
				{
					Vector3 dragPosition = startPosition + dragOffset + new Vector3(0f, dynamicDragOffsetY / 100f, 0f);
					currentShapeView.SetPosition(dragPosition);
				}
			}
		}

		private void CalculateDynamicOffsetForShape(Shape shape)
		{
			if (shape == null)
			{
				dynamicDragOffsetY = baseDragOffsetY;
				return;
			}
			int blockCount = shape.Blocks.Length;
			dynamicDragOffsetY = baseDragOffsetY + (float)(blockCount - 1) * perBlockOffsetY;
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			int minY = 0;
			int maxY = 0;
			Vector2Int[] array = offsets;
			for (int i = 0; i < array.Length; i++)
			{
				Vector2Int offset = array[i];
				minY = Mathf.Min(minY, offset.y);
				maxY = Mathf.Max(maxY, offset.y);
			}
			int shapeHeight = maxY - minY + 1;
			dynamicDragOffsetY += (float)(shapeHeight - 1) * perBlockOffsetY * 0.5f;
		}

		private void EndDrag()
		{
			isDraggingShape = false;
			currentShape = null;
			sourceGridView = null;
			sourcePositions.Clear();
			sourceBlocks = null;
			isDraggingFromBoard = false;
			dragOffset = Vector3.zero;
			dynamicDragOffsetY = baseDragOffsetY;
			ClearHighlights();
			if (targetGridView?.Chessboard != null)
			{
				ClearLineClearPreview(targetGridView.Chessboard);
			}
			lastPreviewPosition = new Vector2Int(int.MinValue, int.MinValue);
			lastPreviewGridView = null;
			if (currentShapeView != null)
			{
				if (currentShapeView.HasReferenceImageOverlay)
				{
					currentShapeView.RestoreOriginalSprites();
				}
				currentShapeView.EndDrag();
				currentShapeView.SetActive(false);
			}
			targetGridView = null;
		}

		private void UpdatePlacementPreview(Vector3 worldPosition)
		{
			ClearHighlights();
			if (currentShapeView == null)
			{
				targetGridView = null;
				return;
			}
			Vector3 shapeWorldPos = currentShapeView.transform.position;
			GridView newTargetGridView = GetGridViewAtPosition(shapeWorldPos);
			if (newTargetGridView?.Chessboard == null)
			{
				if (targetGridView?.Chessboard != null)
				{
					ClearLineClearPreview(targetGridView.Chessboard);
				}
				targetGridView = null;
				currentShapeView.SetValidPlacement(false);
				return;
			}
			if (!newTargetGridView.Chessboard.Config.AllowPlaceShape)
			{
				if (targetGridView?.Chessboard != null)
				{
					ClearLineClearPreview(targetGridView.Chessboard);
				}
				targetGridView = null;
				currentShapeView.SetValidPlacement(false);
				return;
			}
			targetGridView = newTargetGridView;
			targetGridPosition = targetGridView.WorldToGridPosition(shapeWorldPos);
			bool canPlace = targetGridView.Chessboard.CanPlaceShape(currentShape, targetGridPosition);
			currentShapeView.SetValidPlacement(canPlace);
			HighlightTargetCells(canPlace);
			float currentTime = Time.time;
			bool positionChanged = targetGridPosition != lastPreviewPosition || targetGridView != lastPreviewGridView;
			bool intervalPassed = currentTime - lastPreviewUpdateTime >= 0.05f;
			if (positionChanged || intervalPassed)
			{
				lastPreviewUpdateTime = currentTime;
				lastPreviewPosition = targetGridPosition;
				lastPreviewGridView = targetGridView;
				eventBus?.Publish(new ShapeDragPreviewEvent(currentShape, targetGridView.Chessboard, targetGridPosition, canPlace, currentShapeView));
				if (canPlace)
				{
					CheckAndPublishLineClearPreview(targetGridView.Chessboard, currentShape, targetGridPosition);
				}
				else
				{
					ClearLineClearPreview(targetGridView.Chessboard);
				}
			}
		}

		private void CheckAndPublishLineClearPreview(Chessboard chessboard, Shape shape, Vector2Int position)
		{
			if (chessboard == null || shape == null || eventBus == null)
			{
				return;
			}
			cachedPreviewRows.Clear();
			cachedPreviewColumns.Clear();
			GridConfig config = chessboard.Config;
			if (config == null)
			{
				return;
			}
			int width = config.Width;
			int height = config.Height;
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			Dictionary<int, int> rowAdditions = new Dictionary<int, int>();
			Dictionary<int, int> colAdditions = new Dictionary<int, int>();
			Vector2Int[] array = offsets;
			foreach (Vector2Int offset in array)
			{
				Vector2Int cellPos = position + offset;
				if (chessboard.IsValidPosition(cellPos) && !chessboard.HasBlockAt(cellPos))
				{
					if (!rowAdditions.ContainsKey(cellPos.y))
					{
						rowAdditions[cellPos.y] = 0;
					}
					rowAdditions[cellPos.y]++;
					if (!colAdditions.ContainsKey(cellPos.x))
					{
						colAdditions[cellPos.x] = 0;
					}
					colAdditions[cellPos.x]++;
				}
			}
			foreach (KeyValuePair<int, int> kvp2 in rowAdditions)
			{
				int row = kvp2.Key;
				int additions2 = kvp2.Value;
				int currentCount2 = chessboard.GetRowBlockCount(row);
				if (currentCount2 + additions2 >= width)
				{
					cachedPreviewRows.Add(row);
				}
			}
			foreach (KeyValuePair<int, int> kvp in colAdditions)
			{
				int col = kvp.Key;
				int additions = kvp.Value;
				int currentCount = chessboard.GetColumnBlockCount(col);
				if (currentCount + additions >= height)
				{
					cachedPreviewColumns.Add(col);
				}
			}
			eventBus.Publish(new LineClearPreviewEvent(new List<int>(cachedPreviewRows), new List<int>(cachedPreviewColumns), chessboard, shape));
		}

		private void ClearLineClearPreview(Chessboard chessboard)
		{
			if (eventBus != null)
			{
				eventBus.Publish(new LineClearPreviewEvent(new List<int>(), new List<int>(), chessboard));
			}
		}

		private void HighlightTargetCells(bool validPlacement)
		{
			if (targetGridView == null || currentShape == null || (!validPlacement && hidePreviewWhenCannotPlace) || !targetGridView.Chessboard.Config.AllowPlaceShape)
			{
				return;
			}
			Vector2Int[] offsets = currentShape.GetRotatedOffsets();
			Block[] blocks = currentShape.Blocks;
			highlightedCells.Clear();
			for (int i = 0; i < offsets.Length; i++)
			{
				Vector2Int cellPos = targetGridPosition + offsets[i];
				if (targetGridView.IsValidCellPosition(cellPos))
				{
					highlightedCells.Add(cellPos);
					CellView cellView = targetGridView.GetCellView(cellPos);
					if (cellView != null && i < blocks.Length && blocks[i].Type != null && !targetGridView.Chessboard.HasBlockAt(cellPos))
					{
						cellView.ShowPreview(blocks[i].Type);
					}
				}
			}
			if (!validPlacement)
			{
				targetGridView.HighlightCells(highlightedCells, true);
			}
		}

		private void ClearHighlights()
		{
			foreach (GridView gridView in gridViews)
			{
				if (!(gridView == null))
				{
					gridView.ClearAllHighlights();
					gridView.ClearAllPreviews();
				}
			}
			highlightedCells.Clear();
		}

		private bool TryPlaceCurrentShape()
		{
			if (gameSession == null || currentShape == null || targetGridView == null)
			{
				return false;
			}
			Chessboard targetChessboard = targetGridView.Chessboard;
			if (targetChessboard == null)
			{
				return false;
			}
			GridView sourceGrid = (isDraggingFromBoard ? sourceGridView : null);
			string mainBlockTypeId = null;
			if (currentShape.Blocks != null && currentShape.Blocks.Length != 0 && currentShape.Blocks[0].IsValid)
			{
				mainBlockTypeId = currentShape.Blocks[0].Type?.TypeId;
			}
			bool success = gameSession.TryPlaceShape(currentShape, targetChessboard, targetGridPosition, mainBlockTypeId, false, sourceGrid?.Chessboard);
			if (success)
			{
				targetGridView.UpdateDirtyCells();
				if (sourceGrid != null && sourceGrid.Chessboard != null)
				{
					CheckAndRefillSourceGrid(sourceGrid);
				}
				if (gameSession.LevelConfig != null && gameSession.LevelConfig.EnableSpecialMechanics)
				{
					StartCoroutine(CheckChallengeGameOverNextFrame());
				}
				else
				{
					gameSession.CheckGameOver();
				}
			}
			return success;
		}

		private IEnumerator CheckChallengeGameOverNextFrame()
		{
			yield return null;
			yield return null;
			if (gameSession != null && gameSession.State == GameState.Playing)
			{
				gameSession.CheckGameOver();
			}
		}

		private void CheckAndRefillSourceGrid(GridView sourceGrid)
		{
			Chessboard chessboard = sourceGrid.Chessboard;
			if (chessboard != null && !(chessboard.Config == null) && !gameSession.IsExternalSlotOwned(chessboard) && chessboard.Config.AutoRefillWhenEmpty && chessboard.IsEmpty())
			{
				int chessboardIndex = gameSession.Chessboards.IndexOf(chessboard);
				if (chessboardIndex >= 0)
				{
					Debug.Log($"[BoardInteraction] 源Grid {chessboardIndex} 为空，触发自动填充");
					gameSession.RefillEmptyAutoFillGrid(chessboard, chessboardIndex);
					sourceGrid.UpdateDirtyCells();
				}
			}
		}

		public void RotateCurrentShape()
		{
			if (!(currentShapeView == null) && currentShape != null)
			{
				currentShapeView.Rotate(rotationDegrees);
				if (isDraggingShape && targetGridView != null)
				{
					bool canPlace = targetGridView.Chessboard.CanPlaceShape(currentShape, targetGridPosition);
					currentShapeView.SetValidPlacement(canPlace);
					ClearHighlights();
					HighlightTargetCells(canPlace);
				}
			}
		}

		public void RotateCurrentShapeCounterClockwise()
		{
			if (!(currentShapeView == null) && currentShape != null)
			{
				currentShapeView.Rotate(-rotationDegrees);
				if (isDraggingShape && targetGridView != null)
				{
					bool canPlace = targetGridView.Chessboard.CanPlaceShape(currentShape, targetGridPosition);
					currentShapeView.SetValidPlacement(canPlace);
					ClearHighlights();
					HighlightTargetCells(canPlace);
				}
			}
		}

		private Vector2Int? FindFirstBlockPosition(Chessboard chessboard)
		{
			if (chessboard == null)
			{
				return null;
			}
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					if (chessboard.HasBlockAt(pos))
					{
						return pos;
					}
				}
			}
			return null;
		}

		private GridView GetGridViewAtPosition(Vector3 worldPosition)
		{
			foreach (GridView gridView in gridViews)
			{
				if (gridView?.Chessboard != null)
				{
					Vector2Int gridPos = gridView.WorldToGridPosition(worldPosition);
					if (gridView.Chessboard.IsValidPosition(gridPos))
					{
						return gridView;
					}
				}
			}
			return null;
		}

		private ShapeView CreateShapeView()
		{
			GameObject shapeObj = new GameObject("DragShapeView");
			shapeObj.transform.SetParent(shapeViewContainer);
			return shapeObj.AddComponent<ShapeView>();
		}

		private void OnDestroy()
		{
			if (inputHandler != null)
			{
				inputHandler.OnPointerDown -= HandlePointerDown;
				inputHandler.OnPointerDrag -= HandlePointerDrag;
				inputHandler.OnPointerUp -= HandlePointerUp;
				inputHandler.OnDoubleTap -= HandleDoubleTap;
			}
			if (currentShapeView != null)
			{
				UnityEngine.Object.Destroy(currentShapeView.gameObject);
			}
		}
	}
}
