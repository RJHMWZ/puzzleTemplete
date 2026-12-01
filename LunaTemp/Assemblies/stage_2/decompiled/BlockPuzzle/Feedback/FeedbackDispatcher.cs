using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class FeedbackDispatcher : MonoBehaviour
	{
		private static FeedbackDispatcher instance;

		private static List<FeedbackPlayer> players = new List<FeedbackPlayer>();

		private static List<SoundFeedbackPlayer> soundPlayers = new List<SoundFeedbackPlayer>();

		private static List<ActivateObjectFeedbackPlayer> activatePlayers = new List<ActivateObjectFeedbackPlayer>();

		private static Dictionary<GameEventType, List<FeedbackPlayer>> playersByEventType = new Dictionary<GameEventType, List<FeedbackPlayer>>();

		private static Dictionary<GameEventType, List<SoundFeedbackPlayer>> soundPlayersByEventType = new Dictionary<GameEventType, List<SoundFeedbackPlayer>>();

		private static Dictionary<GameEventType, List<ActivateObjectFeedbackPlayer>> activatePlayersByEventType = new Dictionary<GameEventType, List<ActivateObjectFeedbackPlayer>>();

		private static bool indexDirty = true;

		private IEventBus eventBus;

		private Dictionary<Chessboard, GridView> gridViewMap = new Dictionary<Chessboard, GridView>();

		private HashSet<string> collectionTargetTypes = new HashSet<string>();

		private Dictionary<string, Sprite> collectionFlySprites = new Dictionary<string, Sprite>();

		private static string lastDraggingTypeId;

		private static Sprite lastDraggingSprite;

		private static Color lastDraggingColor = Color.white;

		private static Vector2Int lastDraggingGridPosition;

		private static bool hasDraggingGridPosition;

		public static FeedbackDispatcher Instance => instance;

		public static void Register(FeedbackPlayer player)
		{
			if (player != null && !players.Contains(player))
			{
				players.Add(player);
				indexDirty = true;
			}
		}

		public static void Register(SoundFeedbackPlayer player)
		{
			if (player != null && !soundPlayers.Contains(player))
			{
				soundPlayers.Add(player);
				indexDirty = true;
			}
		}

		public static void Register(ActivateObjectFeedbackPlayer player)
		{
			if (player != null && !activatePlayers.Contains(player))
			{
				activatePlayers.Add(player);
				indexDirty = true;
			}
		}

		public static void Unregister(FeedbackPlayer player)
		{
			if (player != null)
			{
				players.Remove(player);
				indexDirty = true;
			}
		}

		public static void Unregister(SoundFeedbackPlayer player)
		{
			if (player != null)
			{
				soundPlayers.Remove(player);
				indexDirty = true;
			}
		}

		public static void Unregister(ActivateObjectFeedbackPlayer player)
		{
			if (player != null)
			{
				activatePlayers.Remove(player);
				indexDirty = true;
			}
		}

		private static void RebuildIndex()
		{
			playersByEventType.Clear();
			soundPlayersByEventType.Clear();
			activatePlayersByEventType.Clear();
			foreach (FeedbackPlayer player2 in players)
			{
				if (!(player2 == null))
				{
					GameEventType eventType2 = player2.TriggerEvent;
					if (!playersByEventType.ContainsKey(eventType2))
					{
						playersByEventType[eventType2] = new List<FeedbackPlayer>(4);
					}
					playersByEventType[eventType2].Add(player2);
				}
			}
			foreach (ActivateObjectFeedbackPlayer player in activatePlayers)
			{
				if (player == null)
				{
					continue;
				}
				foreach (GameEventType eventType in player.GetListenedEventTypes())
				{
					if (!activatePlayersByEventType.ContainsKey(eventType))
					{
						activatePlayersByEventType[eventType] = new List<ActivateObjectFeedbackPlayer>(4);
					}
					activatePlayersByEventType[eventType].Add(player);
				}
			}
			indexDirty = false;
		}

		public void Initialize(IEventBus eventBus)
		{
			instance = this;
			this.eventBus = eventBus;
			CacheCollectionTargetTypes();
			SubscribeToEvents();
		}

		public void RefreshCollectionTargets()
		{
			CacheCollectionTargetTypes();
		}

		private void CacheCollectionTargetTypes()
		{
			collectionTargetTypes.Clear();
			collectionFlySprites.Clear();
			LevelConfig levelConfig = SceneInitializer.Instance?.LevelConfig;
			if (levelConfig?.CollectionGoals == null)
			{
				return;
			}
			CollectionGoal[] collectionGoals = levelConfig.CollectionGoals;
			foreach (CollectionGoal goal in collectionGoals)
			{
				if (goal != null && !string.IsNullOrEmpty(goal.BlockTypeId))
				{
					collectionTargetTypes.Add(goal.BlockTypeId);
					Sprite flySprite = goal.GetFlyIconSprite(levelConfig.BlockTypeCollection);
					if (flySprite != null && !collectionFlySprites.ContainsKey(goal.BlockTypeId))
					{
						collectionFlySprites.Add(goal.BlockTypeId, flySprite);
					}
				}
			}
		}

		public void RegisterGridView(Chessboard chessboard, GridView gridView)
		{
			if (chessboard != null && !(gridView == null))
			{
				gridViewMap[chessboard] = gridView;
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.GridInitialized,
					Chessboard = chessboard,
					GridView = gridView
				});
			}
		}

		public void UnregisterGridView(Chessboard chessboard)
		{
			if (chessboard != null)
			{
				gridViewMap.Remove(chessboard);
			}
		}

		private void SubscribeToEvents()
		{
			if (eventBus != null)
			{
				eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
				eventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyed);
				eventBus.Subscribe<LinesClearedEvent>(OnLinesCleared);
				eventBus.Subscribe<MatchClearedEvent>(OnMatchCleared);
				eventBus.Subscribe<LineClearPreviewEvent>(OnLineClearPreview);
				eventBus.Subscribe<ShapeDragPreviewEvent>(OnShapeDragPreview);
				eventBus.Subscribe<ShapeDropCancelledEvent>(OnShapeDropCancelled);
				eventBus.Subscribe<ComboEvent>(OnCombo);
				eventBus.Subscribe<GridClearedEvent>(OnGridCleared);
				eventBus.Subscribe<GameOverEvent>(OnGameOver);
				eventBus.Subscribe<GameWinEvent>(OnGameWin);
				eventBus.Subscribe<ShapeSlotRefilledEvent>(OnShapeSlotRefilled);
				eventBus.Subscribe<ShapePickedUpEvent>(OnShapePickedUp);
			}
		}

		private void UnsubscribeFromEvents()
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
				eventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyed);
				eventBus.Unsubscribe<LinesClearedEvent>(OnLinesCleared);
				eventBus.Unsubscribe<MatchClearedEvent>(OnMatchCleared);
				eventBus.Unsubscribe<LineClearPreviewEvent>(OnLineClearPreview);
				eventBus.Unsubscribe<ShapeDragPreviewEvent>(OnShapeDragPreview);
				eventBus.Unsubscribe<ShapeDropCancelledEvent>(OnShapeDropCancelled);
				eventBus.Unsubscribe<ComboEvent>(OnCombo);
				eventBus.Unsubscribe<GridClearedEvent>(OnGridCleared);
				eventBus.Unsubscribe<GameOverEvent>(OnGameOver);
				eventBus.Unsubscribe<GameWinEvent>(OnGameWin);
				eventBus.Unsubscribe<ShapeSlotRefilledEvent>(OnShapeSlotRefilled);
				eventBus.Unsubscribe<ShapePickedUpEvent>(OnShapePickedUp);
			}
		}

		private void OnShapePlaced(ShapePlacedEvent e)
		{
			if (e?.TargetChessboard != null)
			{
				gridViewMap.TryGetValue(e.TargetChessboard, out var gridView);
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.ShapePlaced,
					Chessboard = e.TargetChessboard,
					GridView = gridView,
					GridPosition = e.Position,
					WorldPosition = GetWorldPosition(e.TargetChessboard, e.Position),
					Shape = e.Shape
				});
			}
		}

		private void OnBlockDestroyed(BlockDestroyedEvent e)
		{
			if (e?.Chessboard == null)
			{
				return;
			}
			gridViewMap.TryGetValue(e.Chessboard, out var gridView);
			string blockTypeId = ((!e.Block.IsValid) ? null : ((e.Block.Type != null) ? e.Block.Type.TypeId : null));
			bool isCollectionTarget = !string.IsNullOrEmpty(blockTypeId) && collectionTargetTypes.Contains(blockTypeId);
			Dispatch(new FeedbackContext
			{
				EventType = GameEventType.BlockDestroyed,
				Chessboard = e.Chessboard,
				GridView = gridView,
				GridPosition = e.Position,
				WorldPosition = GetWorldPosition(e.Chessboard, e.Position),
				BlockTypeId = blockTypeId,
				BlockType = (e.Block.IsValid ? e.Block.Type : null),
				IsCollectionTarget = isCollectionTarget
			});
			bool isMechanicGem = blockTypeId?.StartsWith("2_", StringComparison.Ordinal) ?? false;
			if (isCollectionTarget && !isMechanicGem)
			{
				Vector3 targetPos = Vector3.zero;
				CollectionGoalDisplay display = CollectionGoalDisplay.Instance;
				if (display != null)
				{
					targetPos = display.GetGoalIconWorldPosition(blockTypeId);
				}
				if (targetPos != Vector3.zero)
				{
					Dispatch(new FeedbackContext
					{
						EventType = GameEventType.CollectionBlockDestroyed,
						Chessboard = e.Chessboard,
						GridView = gridView,
						GridPosition = e.Position,
						WorldPosition = GetWorldPosition(e.Chessboard, e.Position),
						BlockTypeId = blockTypeId,
						BlockType = (e.Block.IsValid ? e.Block.Type : null),
						CollectionTargetPosition = targetPos,
						IsCollectionTarget = true
					});
				}
			}
		}

		private Sprite GetCollectionFlySprite(string blockTypeId)
		{
			if (string.IsNullOrEmpty(blockTypeId))
			{
				return null;
			}
			Sprite sprite;
			return collectionFlySprites.TryGetValue(blockTypeId, out sprite) ? sprite : null;
		}

		public void PlayCollectionFlyToTarget(Chessboard chessboard, Vector2Int position, BlockTypeData flyBlockType, string targetBlockTypeId)
		{
			PlayCollectionFlyToTarget(chessboard, position, flyBlockType, targetBlockTypeId, null, null, null);
		}

		public void PlayCollectionFlyToTarget(Chessboard chessboard, Vector2Int position, BlockTypeData flyBlockType, string targetBlockTypeId, GameObject spinePrefab, string flyAnimation, string landAnimation, string flyStartBoneName = null, Vector3? flyWorldScale = null, Vector3? flyStartWorldPosition = null)
		{
			if (chessboard != null && !string.IsNullOrEmpty(targetBlockTypeId))
			{
				gridViewMap.TryGetValue(chessboard, out var gridView);
				Vector3 targetPos = ((CollectionGoalDisplay.Instance != null) ? CollectionGoalDisplay.Instance.GetGoalIconWorldPosition(targetBlockTypeId) : Vector3.zero);
				if (!(targetPos == Vector3.zero))
				{
					Dispatch(new FeedbackContext
					{
						EventType = GameEventType.CollectionBlockDestroyed,
						Chessboard = chessboard,
						GridView = gridView,
						GridPosition = position,
						WorldPosition = (flyStartWorldPosition ?? GetWorldPosition(chessboard, position)),
						BlockTypeId = targetBlockTypeId,
						BlockType = flyBlockType,
						CollectionTargetPosition = targetPos,
						CollectionFlySprite = (flyBlockType?.Sprite ?? GetCollectionFlySprite(targetBlockTypeId)),
						CollectionFlySpinePrefab = spinePrefab,
						CollectionFlyAnimation = flyAnimation,
						CollectionLandAnimation = landAnimation,
						CollectionFlyStartBoneName = flyStartBoneName,
						CollectionFlyWorldScale = flyWorldScale,
						CollectionFlyStartAnchorPosition = flyStartWorldPosition,
						IsCollectionTarget = true
					});
				}
			}
		}

		private void OnLinesCleared(LinesClearedEvent e)
		{
			if (e?.Chessboard != null)
			{
				gridViewMap.TryGetValue(e.Chessboard, out var gridView);
				int currentCombo = 0;
				if (SceneInitializer.Instance != null && SceneInitializer.Instance.Session != null && SceneInitializer.Instance.Session.ScoreManager != null)
				{
					currentCombo = SceneInitializer.Instance.Session.ScoreManager.ComboCount;
				}
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.LinesCleared,
					Chessboard = e.Chessboard,
					GridView = gridView,
					ClearedRows = e.ClearedRows,
					ClearedColumns = e.ClearedColumns,
					ClearedPositions = e.ClearedPositions,
					PlacedPosition = e.PlacedPosition,
					HasPlacedPosition = e.HasPlacedPosition,
					ClearScore = e.TotalScore,
					ClearedBlockCount = e.TotalBlocksCleared,
					SourceShapeMainBlockTypeId = e.SourceShapeMainBlockTypeId,
					ComboCount = currentCombo,
					DraggingBlockTypeId = lastDraggingTypeId,
					DraggingBlockSprite = lastDraggingSprite,
					DraggingBlockColor = lastDraggingColor
				});
			}
		}

		private void OnMatchCleared(MatchClearedEvent e)
		{
			if (e?.Chessboard != null)
			{
				gridViewMap.TryGetValue(e.Chessboard, out var gridView);
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.MatchCleared,
					Chessboard = e.Chessboard,
					GridView = gridView,
					MatchCount = e.MatchCount,
					ClearedBlockCount = e.TotalBlocksCleared,
					ClearScore = e.TotalScore,
					ClearedPositions = e.ClearedPositions,
					SourceShapeMainBlockTypeId = e.SourceShapeMainBlockTypeId
				});
			}
		}

		private void OnLineClearPreview(LineClearPreviewEvent e)
		{
			if (e?.Chessboard != null)
			{
				gridViewMap.TryGetValue(e.Chessboard, out var gridView);
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.LineClearPreview,
					Chessboard = e.Chessboard,
					GridView = gridView,
					PreviewRows = e.PreviewRows,
					PreviewColumns = e.PreviewColumns,
					Shape = e.SourceShape,
					GridPosition = (hasDraggingGridPosition ? lastDraggingGridPosition : Vector2Int.zero),
					DraggingBlockTypeId = lastDraggingTypeId,
					DraggingBlockSprite = lastDraggingSprite,
					DraggingBlockColor = lastDraggingColor
				});
			}
		}

		private void OnShapeDragPreview(ShapeDragPreviewEvent e)
		{
			if (e?.Chessboard == null)
			{
				return;
			}
			gridViewMap.TryGetValue(e.Chessboard, out var gridView);
			if (e.Shape != null && e.Shape.Blocks != null && e.Shape.Blocks.Length != 0)
			{
				if (e.Chessboard.IsValidPosition(e.GridPosition))
				{
					lastDraggingGridPosition = e.GridPosition;
					hasDraggingGridPosition = true;
				}
				Block[] blocks = e.Shape.Blocks;
				for (int i = 0; i < blocks.Length; i++)
				{
					Block block = blocks[i];
					if (block.IsValid && block.Type != null)
					{
						lastDraggingTypeId = block.Type.TypeId;
						lastDraggingSprite = block.Type.Sprite;
						lastDraggingColor = block.Type.Color;
						break;
					}
				}
			}
			Dispatch(new FeedbackContext
			{
				EventType = GameEventType.ShapeDragPreview,
				Chessboard = e.Chessboard,
				GridView = gridView,
				Shape = e.Shape,
				GridPosition = e.GridPosition,
				IsValidPlacement = e.IsValidPlacement,
				DragShapeView = e.ShapeView,
				DraggingBlockTypeId = lastDraggingTypeId,
				DraggingBlockSprite = lastDraggingSprite,
				DraggingBlockColor = lastDraggingColor
			});
		}

		private void OnShapeDropCancelled(ShapeDropCancelledEvent e)
		{
			lastDraggingTypeId = null;
			lastDraggingSprite = null;
			lastDraggingColor = Color.white;
			lastDraggingGridPosition = Vector2Int.zero;
			hasDraggingGridPosition = false;
			Dispatch(new FeedbackContext
			{
				EventType = GameEventType.ShapeDropCancelled,
				Shape = e?.Shape
			});
		}

		private void OnCombo(ComboEvent e)
		{
			gridViewMap.TryGetValue(e?.Chessboard, out var gridView);
			Dispatch(new FeedbackContext
			{
				EventType = GameEventType.Combo,
				Chessboard = e?.Chessboard,
				GridView = gridView,
				ComboCount = (e?.ComboCount ?? 0),
				WorldPosition = (e?.Position ?? Vector3.zero)
			});
		}

		private void OnGridCleared(GridClearedEvent e)
		{
			if (e?.Chessboard != null)
			{
				gridViewMap.TryGetValue(e.Chessboard, out var gridView);
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.GridCleared,
					Chessboard = e.Chessboard,
					GridView = gridView
				});
			}
		}

		private void OnGameOver(GameOverEvent e)
		{
			Dispatch(new FeedbackContext
			{
				EventType = GameEventType.GameOver
			});
		}

		private void OnGameWin(GameWinEvent e)
		{
			Dispatch(new FeedbackContext
			{
				EventType = GameEventType.GameWin
			});
		}

		private void OnShapeSlotRefilled(ShapeSlotRefilledEvent e)
		{
			if (e?.Chessboard != null)
			{
				gridViewMap.TryGetValue(e.Chessboard, out var gridView);
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.ShapeSlotRefilled,
					Chessboard = e.Chessboard,
					GridView = gridView,
					Shape = e.NewShape
				});
			}
		}

		private void OnShapePickedUp(ShapePickedUpEvent e)
		{
			if (e != null)
			{
				GridView gridView = null;
				if (e.SourceChessboard != null)
				{
					gridViewMap.TryGetValue(e.SourceChessboard, out gridView);
				}
				Dispatch(new FeedbackContext
				{
					EventType = GameEventType.ShapePickedUp,
					Chessboard = e.SourceChessboard,
					GridView = gridView,
					WorldPosition = e.WorldPosition,
					Shape = e.Shape,
					IsFromBoard = e.IsFromBoard
				});
			}
		}

		private void Dispatch(FeedbackContext context)
		{
			if (context == null)
			{
				return;
			}
			if (indexDirty)
			{
				RebuildIndex();
			}
			GameEventType eventType = context.EventType;
			if (playersByEventType.TryGetValue(eventType, out var matchedPlayers))
			{
				foreach (FeedbackPlayer player2 in matchedPlayers)
				{
					if (!(player2 == null) && player2.enabled && player2.CanPlay(context))
					{
						if (player2.Delay > 0f)
						{
							StartCoroutine(PlayDelayed(player2, context));
						}
						else
						{
							player2.Play(context);
						}
					}
				}
			}
			if (activatePlayersByEventType.TryGetValue(eventType, out var matchedActivatePlayers))
			{
				foreach (ActivateObjectFeedbackPlayer player in matchedActivatePlayers)
				{
					if (!(player == null) && player.enabled && player.CanPlay(context))
					{
						player.Play(context);
					}
				}
			}
			foreach (SoundFeedbackPlayer soundPlayer in soundPlayers)
			{
				if (!(soundPlayer == null) && soundPlayer.enabled && soundPlayer.CanPlay(context))
				{
					soundPlayer.Play(context);
				}
			}
		}

		private IEnumerator PlayDelayed(FeedbackPlayer player, FeedbackContext context)
		{
			yield return new WaitForSeconds(player.Delay);
			if (player != null && player.enabled)
			{
				player.Play(context);
			}
		}

		public Vector3 GetWorldPosition(Chessboard chessboard, Vector2Int gridPos)
		{
			if (gridViewMap.TryGetValue(chessboard, out var gridView))
			{
				Vector3 localPos = gridView.GetCellWorldPosition(gridPos);
				return gridView.transform.TransformPoint(localPos);
			}
			float cellSize = (chessboard?.ActualCellSize ?? 100f) / 100f;
			float spacing = (chessboard?.Config?.CellSpacing ?? 2f) / 100f;
			return new Vector3((float)gridPos.x * (cellSize + spacing), (float)gridPos.y * (cellSize + spacing), 0f);
		}

		public GridView GetGridView(Chessboard chessboard)
		{
			gridViewMap.TryGetValue(chessboard, out var gridView);
			return gridView;
		}

		public void Cleanup()
		{
			UnsubscribeFromEvents();
			gridViewMap.Clear();
		}

		private void OnDestroy()
		{
			Cleanup();
			if (instance == this)
			{
				instance = null;
			}
		}
	}
}
