using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Feedback;
using BlockPuzzle.Infrastructure;
using MechanicPuzzle.Preview;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class GameSession
	{
		private IEventBus eventBus;

		private MatchExecutor matchExecutor;

		private ShapeFactory shapeFactory;

		private ShapeQueueManager shapeQueueManager;

		private ExternalShapeRoundQueue externalShapeQueue;

		private LayoutProgressionManager layoutManager;

		private GameStatistics statistics;

		private CollectionTracker collectionTracker;

		private ScoreManager scoreManager;

		private readonly HashSet<Chessboard> externallyOwnedSlotBoards = new HashSet<Chessboard>();

		private Chessboard pendingChallengeCandidateRefill;

		private int currentSteps = 0;

		private readonly HashSet<int> pendingGoalCollections = new HashSet<int>();

		private int nextGoalCollectionToken;

		private bool awaitingGoalSettlement;

		private bool pendingStepLimitAutoEnd;

		private List<Chessboard> cachedTargetBoards;

		private List<Shape> cachedExtractedShapes;

		private HashSet<Vector2Int> cachedGlobalVisited;

		private List<Vector2Int> cachedPositions;

		private List<Block> cachedBlocks;

		private Queue<Vector2Int> cachedQueue;

		public LevelConfig LevelConfig { get; private set; }

		public List<Chessboard> Chessboards { get; private set; }

		public GameState State { get; private set; }

		public int CurrentSteps => currentSteps;

		public int SuccessfulPlacements { get; private set; }

		public int PendingGoalCollectionCount => pendingGoalCollections.Count;

		public bool IsAwaitingGoalSettlement => awaitingGoalSettlement;

		public int TotalScore => statistics.TotalScore;

		public int TotalBlocksPlaced => statistics.TotalBlocksPlaced;

		public GameStatistics Statistics => statistics;

		public ShapeQueueManager ShapeQueueManager => shapeQueueManager;

		public CollectionTracker CollectionTracker => collectionTracker;

		public ScoreManager ScoreManager => scoreManager;

		public int ChessboardCount => Chessboards.Count;

		public GameSession()
		{
			Chessboards = new List<Chessboard>();
			statistics = new GameStatistics();
			State = GameState.Playing;
		}

		public void Initialize(LevelConfig config, IEventBus eventBus, ExternalShapeRoundQueue externalShapeQueue = null)
		{
			if (config == null)
			{
				Debug.LogError("GameSession: LevelConfig is null");
				return;
			}
			if (eventBus == null)
			{
				Debug.LogError("GameSession: IEventBus is null");
				return;
			}
			LevelConfig = config;
			SuccessfulPlacements = 0;
			ClearPendingGoalCollections();
			this.eventBus = eventBus;
			this.externalShapeQueue = externalShapeQueue;
			SeedChallengeGemGoalsFromEmbeddedJson(config);
			shapeFactory = new ShapeFactory(config, eventBus);
			shapeQueueManager = new ShapeQueueManager(config);
			int autoFillGridCount = CountAutoFillGrids(config);
			shapeQueueManager.SetBatchSize(autoFillGridCount);
			if (this.externalShapeQueue != null && this.externalShapeQueue.IsActive && autoFillGridCount != 3)
			{
				Debug.LogWarning($"[ExternalPreview] Expected exactly 3 auto-fill output grids, found {autoFillGridCount}; using template output queue.");
				this.externalShapeQueue = null;
			}
			layoutManager = new LayoutProgressionManager(config, eventBus, shapeFactory, shapeQueueManager, this.externalShapeQueue);
			scoreManager = new ScoreManager(eventBus, statistics);
			matchExecutor = new MatchExecutor(eventBus);
			matchExecutor.AddDefaultRule(new LineMatchRule
			{
				CheckRows = true,
				CheckColumns = true,
				ScorePerLine = 100,
				ScorePerBlockCleared = 0,
				EnableMultiLineBonus = true,
				BonusMode = MultiLineBonusMode.Multiplier,
				MultiplierPerLine = 0.5f
			});
			if (config.HasCollectionGoals)
			{
				collectionTracker = new CollectionTracker();
				collectionTracker.Initialize(config.CollectionGoals, eventBus);
				eventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyedForCollection);
			}
			else
			{
				collectionTracker = null;
			}
			shapeFactory.SetCollectionTracker(collectionTracker);
			externallyOwnedSlotBoards.Clear();
			pendingChallengeCandidateRefill = null;
			Chessboards.Clear();
			Chessboards.AddRange(layoutManager.InitializeChessboards());
			InitializeSpecialRuleConfigs();
			statistics.Reset();
			if (config.EnableStepLimit && config.StepLimit > 0)
			{
				eventBus.Publish(new StepCountChangedEvent(currentSteps, config.StepLimit));
			}
			SetState(GameState.Playing);
		}

		private static void SeedChallengeGemGoalsFromEmbeddedJson(LevelConfig config)
		{
			if (config == null || !MechanicPreviewBridge.IsLegacyMechanicJson(config.SpecialMechanicJson))
			{
				return;
			}
			MechanicLevelConfig mechanicConfig;
			try
			{
				mechanicConfig = MechanicJsonCodec.FromJson(config.SpecialMechanicJson);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[ChallengeLevel] Could not seed gem goals before queue initialization: " + ex.Message);
				return;
			}
			if (mechanicConfig?.target?.values == null || mechanicConfig.target.values.Count < 3)
			{
				return;
			}
			List<CollectionGoal> mergedGoals = new List<CollectionGoal>();
			if (config.CollectionGoals != null)
			{
				mergedGoals.AddRange(config.CollectionGoals);
			}
			bool changed = false;
			for (int i = 0; i + 2 < mechanicConfig.target.values.Count; i += 3)
			{
				int type = mechanicConfig.target.values[i];
				int variant = mechanicConfig.target.values[i + 1];
				int count = Mathf.Max(1, mechanicConfig.target.values[i + 2]);
				if (type != 2 || variant < 1 || variant > 6)
				{
					continue;
				}
				string blockTypeId = $"{type}_{variant}";
				int existingIndex = mergedGoals.FindIndex((CollectionGoal goal) => goal != null && string.Equals(goal.BlockTypeId, blockTypeId, StringComparison.OrdinalIgnoreCase));
				if (existingIndex >= 0)
				{
					CollectionGoal existing = mergedGoals[existingIndex];
					if (existing.RequiredCount != count)
					{
						existing.RequiredCount = count;
						changed = true;
					}
				}
				else
				{
					mergedGoals.Add(new CollectionGoal
					{
						BlockTypeId = blockTypeId,
						RequiredCount = count
					});
					changed = true;
				}
			}
			if (changed)
			{
				config.CollectionGoals = mergedGoals.ToArray();
				Debug.Log("[ChallengeLevel] Seeded gem collection goals before native queue initialization.");
			}
		}

		private void InitializeSpecialRuleConfigs()
		{
			foreach (Chessboard chessboard in Chessboards)
			{
				if (chessboard?.Config?.MatchRuleConfigs == null)
				{
					continue;
				}
				ScriptableObject[] matchRuleConfigs = chessboard.Config.MatchRuleConfigs;
				foreach (ScriptableObject ruleConfig in matchRuleConfigs)
				{
					if (ruleConfig is PlacementBonusLineMatchRuleConfig placementBonusRule)
					{
						placementBonusRule.InitializeScoring(eventBus, scoreManager);
					}
				}
			}
		}

		public void SetState(GameState newState)
		{
			if (State != newState)
			{
				GameState oldState = State;
				State = newState;
				eventBus?.Publish(new GameStateChangedEvent(newState, oldState));
			}
		}

		public void Pause()
		{
			if (State == GameState.Playing)
			{
				SetState(GameState.Paused);
			}
		}

		public void Resume()
		{
			if (State == GameState.Paused)
			{
				SetState(GameState.Playing);
				TryFinalizePendingMoveLimit();
			}
		}

		public void GameOver(GameOverReason reason = GameOverReason.NoValidMoves, bool isPlayableAutoEnd = false)
		{
			if (State != GameState.GameOver && State != GameState.Win)
			{
				ClearPendingGoalCollections();
				SetState(GameState.GameOver);
				eventBus?.Publish(new GameOverEvent(reason, statistics.TotalScore, statistics.TotalBlocksPlaced, isPlayableAutoEnd));
			}
		}

		public void GameWin()
		{
			if (State != GameState.GameOver && State != GameState.Win)
			{
				ClearPendingGoalCollections();
				SetState(GameState.Win);
				eventBus?.Publish(new GameWinEvent(statistics.TotalScore, statistics.TotalBlocksPlaced));
			}
		}

		public int BeginPendingGoalCollection()
		{
			if (State != 0 || collectionTracker == null || collectionTracker.IsAllCompleted())
			{
				return 0;
			}
			int token = ++nextGoalCollectionToken;
			pendingGoalCollections.Add(token);
			return token;
		}

		public void CompletePendingGoalCollection(int token)
		{
			if (token != 0 && pendingGoalCollections.Remove(token))
			{
				TryFinalizePendingMoveLimit();
			}
		}

		private void TryFinalizePendingMoveLimit()
		{
			if (awaitingGoalSettlement && pendingGoalCollections.Count <= 0 && State == GameState.Playing)
			{
				bool autoEnd = pendingStepLimitAutoEnd;
				awaitingGoalSettlement = false;
				if (collectionTracker != null && collectionTracker.IsAllCompleted())
				{
					GameWin();
				}
				else
				{
					GameOver(GameOverReason.OutOfSteps, autoEnd);
				}
			}
		}

		private void EndAtMoveLimit(bool isPlayableAutoEnd)
		{
			if (pendingGoalCollections.Count > 0)
			{
				awaitingGoalSettlement = true;
				pendingStepLimitAutoEnd = isPlayableAutoEnd;
			}
			else
			{
				GameOver(GameOverReason.OutOfSteps, isPlayableAutoEnd);
			}
		}

		private void ClearPendingGoalCollections()
		{
			awaitingGoalSettlement = false;
			pendingStepLimitAutoEnd = false;
			pendingGoalCollections.Clear();
		}

		private Vector3 ClampToViewportSafeZone(Vector3 worldPosition)
		{
			if (Camera.main == null)
			{
				Debug.LogWarning("[ComboSystem] Camera.main is null! Cannot apply viewport clamping.");
				return worldPosition;
			}
			Vector3 viewportPos = Camera.main.WorldToViewportPoint(worldPosition);
			float safeMinX = 0.35f;
			float safeMaxX = 0.65f;
			float safeMinY = 0.15f;
			float safeMaxY = 0.85f;
			bool clamped = false;
			if (viewportPos.x < safeMinX)
			{
				viewportPos.x = safeMinX;
				clamped = true;
			}
			if (viewportPos.x > safeMaxX)
			{
				viewportPos.x = safeMaxX;
				clamped = true;
			}
			if (viewportPos.y < safeMinY)
			{
				viewportPos.y = safeMinY;
				clamped = true;
			}
			if (viewportPos.y > safeMaxY)
			{
				viewportPos.y = safeMaxY;
				clamped = true;
			}
			if (clamped)
			{
				Vector3 clampedWorldPos = Camera.main.ViewportToWorldPoint(viewportPos);
				Debug.Log($"[ComboSystem] Viewport Clamped: Original({worldPosition}) -> Viewport({viewportPos}) -> Clamped({clampedWorldPos})");
				return new Vector3(clampedWorldPos.x, clampedWorldPos.y, worldPosition.z);
			}
			return worldPosition;
		}

		private void OnBlockDestroyedForCollection(BlockDestroyedEvent evt)
		{
			if (collectionTracker != null && State == GameState.Playing && (!IsChallengeQueueValidationEnabled() || evt?.Block.Type == null || !IsChallengeGemTypeId(evt.Block.Type.TypeId)))
			{
				bool wasCompleted = collectionTracker.IsAllCompleted();
				collectionTracker.OnBlockDestroyed(evt);
				if (!wasCompleted && collectionTracker.IsAllCompleted())
				{
					GameWin();
				}
			}
		}

		private static bool IsChallengeGemTypeId(string typeId)
		{
			if (string.IsNullOrEmpty(typeId))
			{
				return false;
			}
			string[] parts = typeId.Split('_');
			int type;
			int variant;
			return parts.Length == 2 && int.TryParse(parts[0], out type) && type == 2 && int.TryParse(parts[1], out variant) && variant >= 1 && variant <= 6;
		}

		public bool TryPlaceShape(Shape shape, Chessboard targetChessboard, Vector2Int position, string sourceShapeMainBlockTypeId = null, bool autoCheckGameOver = true, Chessboard sourceChessboard = null)
		{
			if (State != 0 || awaitingGoalSettlement)
			{
				return false;
			}
			if (shape == null || targetChessboard == null)
			{
				return false;
			}
			if (!Chessboards.Contains(targetChessboard))
			{
				return false;
			}
			if (!targetChessboard.CanPlaceShape(shape, position))
			{
				if (Debug.isDebugBuild)
				{
					Debug.LogWarning($"[GameSession] 放置被拒绝: position=({position.x},{position.y}), reason={targetChessboard.GetPlacementFailureReason(shape, position)}");
				}
				return false;
			}
			int shapeId = targetChessboard.PlaceShape(shape, position);
			if (shapeId <= 0)
			{
				return false;
			}
			SuccessfulPlacements++;
			Block[] blocks = shape.Blocks;
			int blockCount = ((blocks != null) ? blocks.Length : 0);
			statistics.AddBlocksPlaced(blockCount);
			List<MatchResult> pendingMatches = FindMatchesCreatedByPlacement(targetChessboard, shape, position);
			bool willTriggerMatch = pendingMatches.Count > 0;
			bool skipPlaceScore = false;
			if (willTriggerMatch)
			{
				skipPlaceScore = ShouldSkipPlaceScoreOnMatch(targetChessboard);
			}
			if (blockCount > 0 && !skipPlaceScore)
			{
				scoreManager?.Submit(blockCount, ScoreSource.BlockDestroy, false);
			}
			if (externalShapeQueue != null && externalShapeQueue.IsActive)
			{
				externalShapeQueue.OnShapePlaced();
			}
			else
			{
				shapeQueueManager?.OnShapePlaced();
			}
			bool useTargetedChallengeRefill = IsChallengeQueueValidationEnabled() && (externalShapeQueue == null || !externalShapeQueue.IsActive) && IsNativeChallengeCandidateBoard(sourceChessboard);
			bool deferStepLimitedRefillUntilAfterMatches = IsTotalStepLimitEnabled() && pendingMatches.Count > 0;
			if (!deferStepLimitedRefillUntilAfterMatches)
			{
				if (useTargetedChallengeRefill)
				{
					RefillChallengeCandidateSlotIfEmpty(sourceChessboard);
				}
				else
				{
					TryRefillAllEmptyAutoFillGrids();
				}
			}
			eventBus?.Publish(new ShapePlacedEvent(shape, targetChessboard, position));
			bool hasMatch = CheckAndExecuteMatches(targetChessboard, sourceShapeMainBlockTypeId, pendingMatches);
			if (deferStepLimitedRefillUntilAfterMatches && State == GameState.Playing)
			{
				if (useTargetedChallengeRefill)
				{
					RefillChallengeCandidateSlotIfEmpty(sourceChessboard);
				}
				else
				{
					TryRefillAllEmptyAutoFillGrids();
				}
			}
			else if (hasMatch && useTargetedChallengeRefill)
			{
				RefillChallengeCandidateSlotIfEmpty(sourceChessboard);
			}
			if (!hasMatch)
			{
				scoreManager?.RecordEmptyPlacement();
			}
			bool hasTotalStepLimit = IsTotalStepLimitEnabled();
			bool hasEarlyEndStepLimit = LevelConfig != null && LevelConfig.EnableEarlyEndStepLimit && LevelConfig.EarlyEndStepLimit > 0;
			if (hasTotalStepLimit || hasEarlyEndStepLimit)
			{
				currentSteps++;
				if (hasTotalStepLimit)
				{
					eventBus?.Publish(new StepCountChangedEvent(currentSteps, LevelConfig.StepLimit));
				}
				if (hasTotalStepLimit && currentSteps >= LevelConfig.StepLimit && State == GameState.Playing)
				{
					EndAtMoveLimit(false);
					return true;
				}
				if (hasEarlyEndStepLimit && currentSteps >= LevelConfig.EarlyEndStepLimit && State == GameState.Playing)
				{
					EndAtMoveLimit(true);
					return true;
				}
			}
			if (autoCheckGameOver)
			{
				CheckGameOver();
			}
			return true;
		}

		private bool ShouldSkipPlaceScoreOnMatch(Chessboard chessboard)
		{
			if (chessboard?.Config?.MatchRuleConfigs == null)
			{
				return false;
			}
			ScriptableObject[] matchRuleConfigs = chessboard.Config.MatchRuleConfigs;
			foreach (ScriptableObject ruleConfig in matchRuleConfigs)
			{
				if (ruleConfig is LineMatchRuleConfig lineConfig && lineConfig.SkipPlaceScoreOnMatch)
				{
					return true;
				}
			}
			return false;
		}

		private bool CheckAndExecuteMatches(Chessboard chessboard, string sourceShapeMainBlockTypeId = null, List<MatchResult> matches = null)
		{
			if (matchExecutor == null || chessboard == null)
			{
				return false;
			}
			if (matches == null)
			{
				matches = matchExecutor.FindMatches(chessboard);
			}
			if (matches == null || matches.Count == 0)
			{
				return false;
			}
			int blocksBeforeClear = chessboard.GetFilledCellCount();
			int matchCount = matches.Count;
			Vector3 clearCenter = CalculateClearCenter(chessboard, matches);
			Vector3 safeComboCenter = ClampToViewportSafeZone(clearCenter);
			scoreManager?.RecordClear(matchCount);
			int baseScore = matchExecutor.ExecuteMatches(chessboard, matches, sourceShapeMainBlockTypeId);
			scoreManager?.Submit(baseScore, ScoreSource.LineClear, true, safeComboCenter);
			if (scoreManager != null && scoreManager.IsCombo)
			{
				Debug.Log($"[ComboSystem] GameSession 广播 ComboEvent: ComboCount={scoreManager.ComboCount}, OriginalPos={clearCenter}, SafePos={safeComboCenter}");
				eventBus?.Publish(new ComboEvent(scoreManager.ComboCount, baseScore, safeComboCenter, chessboard));
			}
			int blocksAfterClear = chessboard.GetFilledCellCount();
			if (blocksBeforeClear > 0 && blocksAfterClear == 0)
			{
				int chessboardIndex = Chessboards.IndexOf(chessboard);
				if (chessboardIndex >= 0)
				{
					scoreManager?.Submit(500, ScoreSource.GridClear, false, clearCenter);
					eventBus?.Publish(new GridClearedEvent(chessboard, chessboardIndex));
					eventBus?.Publish(new BeforeLayoutChangeEvent(chessboard, chessboardIndex));
					layoutManager.TrySwitchToNextLayout(chessboard, chessboardIndex);
				}
			}
			return true;
		}

		public bool ClearMatchesCreatedByBlockGroup(Chessboard chessboard, IReadOnlyList<Vector2Int> landedPositions)
		{
			if (State != 0 || matchExecutor == null || chessboard == null || landedPositions == null || landedPositions.Count == 0)
			{
				return false;
			}
			HashSet<Vector2Int> landed = new HashSet<Vector2Int>(landedPositions);
			List<MatchResult> matches = matchExecutor.FindMatches(chessboard);
			if (matches == null || matches.Count == 0)
			{
				return false;
			}
			int writeIndex = 0;
			for (int i = 0; i < matches.Count; i++)
			{
				MatchResult match = matches[i];
				bool createdByScatter = false;
				if (match != null)
				{
					for (int p = 0; p < match.PositionCount; p++)
					{
						if (landed.Contains(match.MatchedPositions[p]))
						{
							createdByScatter = true;
							break;
						}
					}
				}
				if (createdByScatter)
				{
					matches[writeIndex++] = match;
				}
				else
				{
					match?.Return();
				}
			}
			if (writeIndex < matches.Count)
			{
				matches.RemoveRange(writeIndex, matches.Count - writeIndex);
			}
			return CheckAndExecuteMatches(chessboard, null, matches);
		}

		private List<MatchResult> FindMatchesCreatedByPlacement(Chessboard chessboard, Shape shape, Vector2Int position)
		{
			List<MatchResult> matches = ((matchExecutor != null) ? matchExecutor.FindMatches(chessboard) : new List<MatchResult>());
			if (matches == null || matches.Count == 0 || shape == null)
			{
				return matches ?? new List<MatchResult>();
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			int placedBlockCount = Mathf.Min((offsets != null) ? offsets.Length : 0, (shape.Blocks != null) ? shape.Blocks.Length : 0);
			if (placedBlockCount == 0)
			{
				ReturnUncreatedMatches(matches, 0);
				return matches;
			}
			HashSet<Vector2Int> placedPositions = new HashSet<Vector2Int>();
			for (int i = 0; i < placedBlockCount; i++)
			{
				Vector2Int placed = position + offsets[i];
				if (chessboard.IsValidPosition(placed))
				{
					placedPositions.Add(placed);
				}
			}
			int writeIndex = 0;
			for (int j = 0; j < matches.Count; j++)
			{
				MatchResult match = matches[j];
				bool createdByPlacement = false;
				if (match != null && match.MatchedPositions != null)
				{
					for (int p = 0; p < match.PositionCount; p++)
					{
						if (placedPositions.Contains(match.MatchedPositions[p]))
						{
							createdByPlacement = true;
							break;
						}
					}
				}
				if (createdByPlacement)
				{
					matches[writeIndex++] = match;
				}
				else
				{
					match?.Return();
				}
			}
			if (writeIndex < matches.Count)
			{
				matches.RemoveRange(writeIndex, matches.Count - writeIndex);
			}
			return matches;
		}

		private static void ReturnUncreatedMatches(List<MatchResult> matches, int keepCount)
		{
			if (matches != null)
			{
				for (int i = keepCount; i < matches.Count; i++)
				{
					matches[i]?.Return();
				}
				if (keepCount < matches.Count)
				{
					matches.RemoveRange(keepCount, matches.Count - keepCount);
				}
			}
		}

		private Vector3 CalculateClearCenter(Chessboard chessboard, List<MatchResult> matches)
		{
			if (matches == null || matches.Count == 0)
			{
				return Vector3.zero;
			}
			float sumX = 0f;
			float sumY = 0f;
			int count = 0;
			foreach (MatchResult match in matches)
			{
				for (int i = 0; i < match.PositionCount; i++)
				{
					Vector2Int pos = match.MatchedPositions[i];
					sumX += (float)pos.x;
					sumY += (float)pos.y;
					count++;
				}
			}
			if (count == 0)
			{
				return Vector3.zero;
			}
			float cellSize = chessboard.ActualCellSize / 100f;
			float spacing = (chessboard.Config?.CellSpacing ?? 2f) / 100f;
			float localOffsetX = sumX / (float)count * (cellSize + spacing);
			float localOffsetY = sumY / (float)count * (cellSize + spacing);
			Vector3 boardWorldPos = ((FeedbackDispatcher.Instance != null) ? FeedbackDispatcher.Instance.GetWorldPosition(chessboard, Vector2Int.zero) : Vector3.zero);
			if (boardWorldPos != Vector3.zero)
			{
				Vector3 exactCenter = new Vector3(boardWorldPos.x + localOffsetX, boardWorldPos.y + localOffsetY, 0f);
				if (Camera.main != null)
				{
					Vector3 screenCenterWorld = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 0f));
					screenCenterWorld.z = 0f;
					exactCenter = Vector3.Lerp(exactCenter, screenCenterWorld, 0.3f);
				}
				return exactCenter;
			}
			return new Vector3(localOffsetX, localOffsetY, 0f);
		}

		public bool CheckGameOver()
		{
			if (awaitingGoalSettlement)
			{
				return false;
			}
			if (LevelConfig != null && !LevelConfig.EnableGameOverCheck)
			{
				return false;
			}
			Debug.Log($"[GameSession] CheckGameOver called, State={State}");
			if (State != 0)
			{
				return State == GameState.GameOver;
			}
			bool hasValidMove = HasAnyValidMove();
			Debug.Log($"[GameSession] CheckGameOver: hasValidMove={hasValidMove}");
			if (!hasValidMove)
			{
				if (AreAllShapeSlotsEmpty())
				{
					ShapeQueueManager obj = shapeQueueManager;
					if (obj != null && obj.IsBatchMode && shapeQueueManager.PendingInBatch > 0)
					{
						return false;
					}
				}
				Debug.Log("[GameSession] CheckGameOver: 触发游戏失败!");
				GameOver();
				return true;
			}
			return false;
		}

		private bool AreAllShapeSlotsEmpty()
		{
			foreach (Chessboard board in Chessboards)
			{
				if (board?.Config == null || !board.Config.AllowRemoveShape || board.IsEmpty())
				{
					continue;
				}
				return false;
			}
			return true;
		}

		public bool HasAnyValidMove()
		{
			return HasValidMoveFromShapeSlots();
		}

		private bool HasValidMoveFromShapeSlots()
		{
			if (cachedTargetBoards == null)
			{
				cachedTargetBoards = new List<Chessboard>(4);
			}
			else
			{
				cachedTargetBoards.Clear();
			}
			foreach (Chessboard board in Chessboards)
			{
				if (board?.Config != null && board.Config.AllowPlaceShape)
				{
					cachedTargetBoards.Add(board);
					Debug.Log($"[GameSession] 目标棋盘: {board.Config.Width}x{board.Config.Height}, 已填充={board.GetFilledCellCount()}");
				}
			}
			if (cachedTargetBoards.Count == 0)
			{
				Debug.Log("[GameSession] HasValidMoveFromShapeSlots: 没有目标棋盘");
				return false;
			}
			foreach (Chessboard sourceBoard in Chessboards)
			{
				if (sourceBoard?.Config == null || !sourceBoard.Config.AllowRemoveShape)
				{
					continue;
				}
				Debug.Log($"[GameSession] 检查形状槽: IsEmpty={sourceBoard.IsEmpty()}, FilledCount={sourceBoard.GetFilledCellCount()}");
				if (sourceBoard.IsEmpty())
				{
					continue;
				}
				if (layoutManager != null && layoutManager.TryGetSlotShape(sourceBoard, out var configuredSlotShape))
				{
					foreach (Chessboard targetBoard2 in cachedTargetBoards)
					{
						if (targetBoard2.CanPlaceShapeAnywhereWithRotation(configuredSlotShape))
						{
							return true;
						}
					}
					continue;
				}
				List<Shape> shapesOnGrid = ExtractAllShapesFromGrid(sourceBoard);
				Debug.Log($"[GameSession] 形状槽提取到 {shapesOnGrid?.Count ?? 0} 个形状");
				if (shapesOnGrid == null || shapesOnGrid.Count == 0)
				{
					continue;
				}
				foreach (Shape shapeOnGrid in shapesOnGrid)
				{
					Vector2Int[] offsets = shapeOnGrid.GetRotatedOffsets();
					Debug.Log($"[GameSession] 检查形状: 方块数={shapeOnGrid.Blocks?.Length}, 偏移数={offsets?.Length}");
					foreach (Chessboard targetBoard in cachedTargetBoards)
					{
						bool canPlace = targetBoard.CanPlaceShapeAnywhereWithRotation(shapeOnGrid);
						Debug.Log($"[GameSession] 目标棋盘检查: canPlace={canPlace}");
						if (canPlace)
						{
							return true;
						}
					}
				}
			}
			Debug.Log("[GameSession] HasValidMoveFromShapeSlots: 没有可放置的形状");
			return false;
		}

		private List<Shape> ExtractAllShapesFromGrid(Chessboard board)
		{
			if (cachedExtractedShapes == null)
			{
				cachedExtractedShapes = new List<Shape>(8);
			}
			else
			{
				cachedExtractedShapes.Clear();
			}
			if (board == null || board.IsEmpty())
			{
				return cachedExtractedShapes;
			}
			if (cachedGlobalVisited == null)
			{
				cachedGlobalVisited = new HashSet<Vector2Int>();
			}
			else
			{
				cachedGlobalVisited.Clear();
			}
			if (cachedPositions == null)
			{
				cachedPositions = new List<Vector2Int>(16);
			}
			if (cachedBlocks == null)
			{
				cachedBlocks = new List<Block>(16);
			}
			if (cachedQueue == null)
			{
				cachedQueue = new Queue<Vector2Int>(16);
			}
			Vector2Int[] directions = new Vector2Int[4]
			{
				Vector2Int.up,
				Vector2Int.down,
				Vector2Int.left,
				Vector2Int.right
			};
			for (int y = 0; y < board.Config.Height; y++)
			{
				for (int x = 0; x < board.Config.Width; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					if (cachedGlobalVisited.Contains(pos) || !board.HasBlockAt(pos))
					{
						continue;
					}
					cachedPositions.Clear();
					cachedBlocks.Clear();
					cachedQueue.Clear();
					cachedQueue.Enqueue(pos);
					cachedGlobalVisited.Add(pos);
					while (cachedQueue.Count > 0)
					{
						Vector2Int current = cachedQueue.Dequeue();
						Cell cell = board.GetCell(current);
						if (cell == null || !cell.CurrentBlock.HasValue || !cell.CurrentBlock.Value.IsValid)
						{
							continue;
						}
						cachedPositions.Add(current);
						cachedBlocks.Add(cell.CurrentBlock.Value);
						Vector2Int[] array = directions;
						foreach (Vector2Int dir in array)
						{
							Vector2Int neighbor = current + dir;
							if (board.IsValidPosition(neighbor) && !cachedGlobalVisited.Contains(neighbor) && board.HasBlockAt(neighbor))
							{
								cachedGlobalVisited.Add(neighbor);
								cachedQueue.Enqueue(neighbor);
							}
						}
					}
					if (cachedPositions.Count > 0)
					{
						Vector2Int anchor = cachedPositions[0];
						Vector2Int[] offsets = new Vector2Int[cachedPositions.Count];
						for (int i = 0; i < cachedPositions.Count; i++)
						{
							offsets[i] = cachedPositions[i] - anchor;
						}
						cachedExtractedShapes.Add(new Shape(cachedBlocks.ToArray(), offsets));
					}
				}
			}
			return cachedExtractedShapes;
		}

		public Chessboard GetChessboard(int index)
		{
			if (index < 0 || index >= Chessboards.Count)
			{
				return null;
			}
			return Chessboards[index];
		}

		public MatchExecutor GetMatchExecutor()
		{
			return matchExecutor;
		}

		public IEventBus GetEventBus()
		{
			return eventBus;
		}

		public ShapeFactory GetShapeFactory()
		{
			return shapeFactory;
		}

		public void SetExternalSlotShape(Chessboard chessboard, Shape shape)
		{
			layoutManager?.SetSlotShape(chessboard, shape);
		}

		public void SetExternalSlotOwnership(Chessboard chessboard, bool owned)
		{
			if (chessboard != null)
			{
				if (owned)
				{
					externallyOwnedSlotBoards.Add(chessboard);
				}
				else
				{
					externallyOwnedSlotBoards.Remove(chessboard);
				}
			}
		}

		public bool IsExternalSlotOwned(Chessboard chessboard)
		{
			return chessboard != null && externallyOwnedSlotBoards.Contains(chessboard);
		}

		public void SetExternalCollectionGoals(CollectionGoal[] goals)
		{
			if (LevelConfig != null)
			{
				LevelConfig.CollectionGoals = goals;
			}
			if (eventBus != null)
			{
				if (collectionTracker == null)
				{
					collectionTracker = new CollectionTracker();
					eventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyedForCollection);
				}
				collectionTracker.Initialize(goals, eventBus);
				shapeFactory?.SetCollectionTracker(collectionTracker);
				shapeFactory?.ReconcileGemReservations(Chessboards);
				shapeFactory?.TrimExcessGemQueue(Chessboards);
			}
		}

		public int ClearCompletedChallengeGemQueue(string blockTypeId)
		{
			if (!IsChallengeQueueValidationEnabled() || shapeFactory == null)
			{
				return 0;
			}
			return shapeFactory.ClearCompletedGemQueue(Chessboards, blockTypeId);
		}

		public Shape CreateShapeFromPool(Chessboard sourceChessboard = null)
		{
			if (externalShapeQueue != null && externalShapeQueue.IsActive)
			{
				if (externalShapeQueue.TryTakeNextSlot(out var externalShape))
				{
					if (externalShape != null)
					{
						return externalShape;
					}
					if (shapeQueueManager != null && shapeFactory != null && shapeQueueManager.TryGetRandomShape(out var fillVariant))
					{
						return shapeFactory.CreateFromVariant(fillVariant, sourceChessboard);
					}
					externalShapeQueue.RevertLastShape();
					Debug.LogWarning("[ExternalPreview] Failed to fill an empty external slot from the template random pool.");
					return null;
				}
				if (!externalShapeQueue.IsExhausted)
				{
					return null;
				}
				Debug.Log("[ExternalPreview] External rounds exhausted; switching to template random pool.");
				externalShapeQueue = null;
				if (shapeQueueManager != null && shapeFactory != null && shapeQueueManager.TryGetRandomShape(out var randomVariant))
				{
					return shapeFactory.CreateFromVariant(randomVariant, sourceChessboard);
				}
				return null;
			}
			if (shapeQueueManager == null || shapeFactory == null)
			{
				return null;
			}
			if (shapeQueueManager.TryGetNextShape(out var variant))
			{
				return shapeFactory.CreateFromVariant(variant, sourceChessboard);
			}
			return null;
		}

		public void RetryPendingChallengeCandidateRefill()
		{
			if (pendingChallengeCandidateRefill != null)
			{
				RefillChallengeCandidateSlotIfEmpty(pendingChallengeCandidateRefill);
			}
		}

		private bool IsNativeChallengeCandidateBoard(Chessboard chessboard)
		{
			return chessboard != null && Chessboards != null && Chessboards.Contains(chessboard) && chessboard.Config != null && chessboard.Config.AutoRefillWhenEmpty && chessboard.Config.AllowRemoveShape && !chessboard.Config.AllowPlaceShape;
		}

		private void RefillChallengeCandidateSlotIfEmpty(Chessboard chessboard)
		{
			if (!IsNativeChallengeCandidateBoard(chessboard))
			{
				return;
			}
			pendingChallengeCandidateRefill = chessboard;
			if (!chessboard.IsEmpty())
			{
				pendingChallengeCandidateRefill = null;
				return;
			}
			int chessboardIndex = Chessboards.IndexOf(chessboard);
			if (chessboardIndex >= 0)
			{
				RefillEmptyAutoFillGrid(chessboard, chessboardIndex);
				if (!chessboard.IsEmpty())
				{
					pendingChallengeCandidateRefill = null;
				}
			}
		}

		public void TryRefillAllEmptyAutoFillGrids()
		{
			for (int i = 0; i < Chessboards.Count; i++)
			{
				Chessboard chessboard = Chessboards[i];
				if (!(chessboard?.Config == null) && !IsExternalSlotOwned(chessboard) && chessboard.Config.AutoRefillWhenEmpty && chessboard.IsEmpty())
				{
					RefillEmptyAutoFillGrid(chessboard, i);
				}
			}
		}

		public void RefillEmptyAutoFillGrid(Chessboard chessboard, int chessboardIndex)
		{
			RefillEmptyAutoFillGridInternal(chessboard, chessboardIndex, false);
		}

		public void RefillExternallyOwnedSlotFromNativePool(Chessboard chessboard, int chessboardIndex)
		{
			RefillEmptyAutoFillGridInternal(chessboard, chessboardIndex, true);
		}

		private void RefillEmptyAutoFillGridInternal(Chessboard chessboard, int chessboardIndex, bool externalOwnerRequest)
		{
			if (chessboard == null || (IsExternalSlotOwned(chessboard) && !externalOwnerRequest))
			{
				return;
			}
			if (!chessboard.IsEmpty())
			{
				Debug.LogWarning($"[ShapeQueue] skip duplicate refill for non-empty slot {chessboardIndex} " + $"({chessboard.GetFilledCellCount()} cells).");
				return;
			}
			layoutManager?.SetSlotShape(chessboard, null);
			Shape shape = null;
			if ((externalShapeQueue == null || !externalShapeQueue.IsActive) && (IsChallengeQueueValidationEnabled() || IsTotalStepLimitEnabled()))
			{
				int maxTries = 100;
				for (int i = 0; i < maxTries; i++)
				{
					shape = CreateShapeFromPool(chessboard);
					if (shape == null)
					{
						break;
					}
					Vector2Int candidatePosition = ((shape != null) ? CalculateCenteredPosition(chessboard, shape) : Vector2Int.zero);
					if (IsShapePlacable(shape) && chessboard.CanPlaceShapeInternal(shape, candidatePosition))
					{
						break;
					}
					if (externalShapeQueue != null && externalShapeQueue.IsActive)
					{
						externalShapeQueue.RevertLastShape();
					}
					else
					{
						shapeQueueManager?.RevertLastShape();
					}
					shapeFactory?.ReleaseGemReservations(shape);
					shape = null;
				}
			}
			else
			{
				shape = CreateShapeFromPool(chessboard);
			}
			if (shape != null)
			{
				Vector2Int position = CalculateCenteredPosition(chessboard, shape);
				if (chessboard.CanPlaceShapeInternal(shape, position))
				{
					chessboard.PlaceShapeBySystem(shape, position);
					layoutManager?.SetSlotShape(chessboard, shape);
					eventBus?.Publish(new ShapeSlotRefilledEvent(chessboard, chessboardIndex, shape));
				}
				else if (externalShapeQueue != null && externalShapeQueue.IsActive)
				{
					externalShapeQueue.RevertLastShape();
					Debug.LogWarning($"[ExternalPreview] Output shape does not fit slot grid {chessboardIndex}; slot was left empty.");
				}
				else
				{
					shapeQueueManager?.RevertLastShape();
					shapeFactory?.ReleaseGemReservations(shape);
					Debug.LogWarning($"[ShapeQueue] Output shape does not fit source slot {chessboardIndex}; slot was left empty.");
				}
			}
		}

		private bool IsShapePlacable(Shape shape)
		{
			if (shape == null)
			{
				return false;
			}
			foreach (Chessboard board in Chessboards)
			{
				if (board?.Config != null && board.Config.AllowPlaceShape && board.CanPlaceShapeAnywhereWithRotation(shape))
				{
					return true;
				}
			}
			return false;
		}

		private bool IsChallengeQueueValidationEnabled()
		{
			return LevelConfig != null && LevelConfig.EnableSpecialMechanics;
		}

		private bool IsTotalStepLimitEnabled()
		{
			return LevelConfig != null && LevelConfig.EnableStepLimit && LevelConfig.StepLimit > 0;
		}

		public bool EnsureChallengeQueueShapesArePlaceable()
		{
			if (!IsChallengeQueueValidationEnabled() || (externalShapeQueue != null && externalShapeQueue.IsActive) || Chessboards == null)
			{
				return false;
			}
			bool changed = false;
			for (int i = 0; i < Chessboards.Count; i++)
			{
				Chessboard board = Chessboards[i];
				if (!(board?.Config == null) && board.Config.AutoRefillWhenEmpty && board.Config.AllowRemoveShape && !board.IsEmpty() && layoutManager != null && layoutManager.TryGetSlotShape(board, out var currentShape) && !IsCandidateSlotStateConsistent(board, currentShape))
				{
					string text = $"[ChallengeLevel] queue slot {i} is inconsistent with its single candidate ";
					object arg = board.GetFilledCellCount();
					Block[] blocks = currentShape.Blocks;
					Debug.LogWarning(text + $"(filled={arg}, expected={((blocks != null) ? blocks.Length : 0)}); " + "replacing it from the native pool.");
					board.Clear();
					layoutManager.SetSlotShape(board, null);
					RefillEmptyAutoFillGridInternal(board, i, false);
					changed = true;
				}
			}
			return changed;
		}

		private bool IsCandidateSlotStateConsistent(Chessboard board, Shape shape)
		{
			if (board == null || board.Config == null || shape == null)
			{
				return false;
			}
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			if (offsets == null || offsets.Length == 0)
			{
				return false;
			}
			int a = offsets.Length;
			Block[] blocks = shape.Blocks;
			int expectedBlockCount = Mathf.Min(a, (blocks != null) ? blocks.Length : 0);
			if (expectedBlockCount <= 0 || board.GetFilledCellCount() != expectedBlockCount)
			{
				return false;
			}
			Vector2Int anchor = CalculateCenteredPosition(board, shape);
			HashSet<Vector2Int> expectedPositions = new HashSet<Vector2Int>();
			for (int i = 0; i < expectedBlockCount; i++)
			{
				Vector2Int position = anchor + offsets[i];
				if (!expectedPositions.Add(position) || !board.IsValidPosition(position))
				{
					return false;
				}
			}
			for (int x = 0; x < board.Config.Width; x++)
			{
				for (int y = 0; y < board.Config.Height; y++)
				{
					bool occupied = board.HasBlockAt(new Vector2Int(x, y));
					bool expected = expectedPositions.Contains(new Vector2Int(x, y));
					if (occupied != expected)
					{
						return false;
					}
				}
			}
			return true;
		}

		private Vector2Int CalculateCenteredPosition(Chessboard chessboard, Shape shape)
		{
			Vector2Int[] offsets = shape.GetRotatedOffsets();
			if (offsets == null || offsets.Length == 0)
			{
				return Vector2Int.zero;
			}
			int minX = int.MaxValue;
			int minY = int.MaxValue;
			int maxX = int.MinValue;
			int maxY = int.MinValue;
			Vector2Int[] array = offsets;
			for (int i = 0; i < array.Length; i++)
			{
				Vector2Int offset = array[i];
				minX = Mathf.Min(minX, offset.x);
				maxX = Mathf.Max(maxX, offset.x);
				minY = Mathf.Min(minY, offset.y);
				maxY = Mathf.Max(maxY, offset.y);
			}
			int shapeWidth = maxX - minX + 1;
			int gridWidth = chessboard.Config.Width;
			int startX = (gridWidth - shapeWidth) / 2 - minX;
			int startY = -minY;
			return new Vector2Int(startX, startY);
		}

		public void AddScore(int score, ScoreSource source = ScoreSource.Bonus)
		{
			scoreManager?.Submit(score, source, false);
		}

		public void Reset()
		{
			ClearPendingGoalCollections();
			foreach (Chessboard chessboard in Chessboards)
			{
				chessboard.Clear();
			}
			statistics.Reset();
			scoreManager?.Reset();
			currentSteps = 0;
			SuccessfulPlacements = 0;
			if (LevelConfig != null && LevelConfig.EnableStepLimit && LevelConfig.StepLimit > 0)
			{
				eventBus?.Publish(new StepCountChangedEvent(currentSteps, LevelConfig.StepLimit));
			}
			SetState(GameState.Playing);
		}

		public void Cleanup()
		{
			ClearPendingGoalCollections();
			if (eventBus != null && collectionTracker != null)
			{
				eventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyedForCollection);
			}
			CleanupSpecialRuleConfigs();
			collectionTracker = null;
			externallyOwnedSlotBoards.Clear();
		}

		private void CleanupSpecialRuleConfigs()
		{
			foreach (Chessboard chessboard in Chessboards)
			{
				if (chessboard?.Config?.MatchRuleConfigs == null)
				{
					continue;
				}
				ScriptableObject[] matchRuleConfigs = chessboard.Config.MatchRuleConfigs;
				foreach (ScriptableObject ruleConfig in matchRuleConfigs)
				{
					if (ruleConfig is PlacementBonusLineMatchRuleConfig placementBonusRule)
					{
						placementBonusRule.CleanupScoring();
					}
				}
			}
		}

		private int CountAutoFillGrids(LevelConfig config)
		{
			if (config?.GridConfigs == null)
			{
				return 3;
			}
			int count = 0;
			HashSet<string> countedSlots = new HashSet<string>();
			GridConfigEntry[] gridConfigs = config.GridConfigs;
			foreach (GridConfigEntry gridEntry in gridConfigs)
			{
				if (!(gridEntry?.Config == null) && gridEntry.Config.AutoRefillWhenEmpty && !countedSlots.Contains(gridEntry.SlotId))
				{
					countedSlots.Add(gridEntry.SlotId);
					count++;
				}
			}
			return Mathf.Max(1, count);
		}
	}
}
