using System;
using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using MechanicPuzzle.Shared;
using MechanicPuzzle.Preview;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 游戏会话 - 管理游戏生命周期和协调各子系统
    /// </summary>
    public class GameSession
    {
        public LevelConfig LevelConfig { get; private set; }
        public List<Chessboard> Chessboards { get; private set; }
        public GameState State { get; private set; }

        // 子系统
        private IEventBus eventBus;
        private MatchExecutor matchExecutor;
        private ShapeFactory shapeFactory;
        private ShapeQueueManager shapeQueueManager;
        private ExternalShapeRoundQueue externalShapeQueue;
        private LayoutProgressionManager layoutManager;
        private GameStatistics statistics;
        private CollectionTracker collectionTracker;
        private ScoreManager scoreManager;
        // Candidate boards owned by an external runtime (the 1014 mechanic JSON
        // bridge) must never be refilled by the template's native queue. Keeping
        // this ownership in the session avoids relying on a mutable GridConfig
        // flag, which can be observed at different times by Unity and Luna.
        private readonly HashSet<Chessboard> externallyOwnedSlotBoards = new HashSet<Chessboard>();

        // A ChallengeLevel move is sourced from exactly one native candidate
        // slot. Keep that identity until the mechanic post-clear pass finishes
        // so a retry can never refill or replace the other two visible slots.
        private Chessboard pendingChallengeCandidateRefill;

        // 计步状态
        private int currentSteps = 0;
        public int CurrentSteps => currentSteps;
        // Counts committed shapes, independently of block count and move-limit UI.
        public int SuccessfulPlacements { get; private set; }
        private readonly HashSet<int> pendingGoalCollections = new HashSet<int>();
        private int nextGoalCollectionToken;
        private bool awaitingGoalSettlement;
        private bool pendingStepLimitAutoEnd;
        public int PendingGoalCollectionCount => pendingGoalCollections.Count;
        public bool IsAwaitingGoalSettlement => awaitingGoalSettlement;

        // 公开子系统访问
        public int TotalScore => statistics.TotalScore;
        public int TotalBlocksPlaced => statistics.TotalBlocksPlaced;
        public GameStatistics Statistics => statistics;
        public ShapeQueueManager ShapeQueueManager => shapeQueueManager;
        public CollectionTracker CollectionTracker => collectionTracker;
        public ScoreManager ScoreManager => scoreManager;

        public GameSession()
        {
            Chessboards = new List<Chessboard>();
            statistics = new GameStatistics();
            State = GameState.Playing;
        }

        /// <summary>
        /// 初始化游戏会话
        /// </summary>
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

            // The legacy 1014 bridge installs the JSON collection goals after
            // the base session has been created. Queue boards are filled
            // during that base-session initialization, so waiting until the
            // bridge's later SyncCollectionGoals call lets the first queue
            // produce gems without a budget. Seed gem goals from the embedded
            // legacy JSON before any candidate is created; the bridge will
            // still replace the complete goal list with its authoritative JSON
            // version afterward.
            SeedChallengeGemGoalsFromEmbeddedJson(config);

            // 初始化子系统
            shapeFactory = new ShapeFactory(config, eventBus);
            shapeQueueManager = new ShapeQueueManager(config);
            
            // 设置批次大小（等于自动填充Grid的数量）
            int autoFillGridCount = CountAutoFillGrids(config);
            shapeQueueManager.SetBatchSize(autoFillGridCount);

            if (this.externalShapeQueue != null && this.externalShapeQueue.IsActive && autoFillGridCount != 3)
            {
                Debug.LogWarning($"[ExternalPreview] Expected exactly 3 auto-fill output grids, found {autoFillGridCount}; using template output queue.");
                this.externalShapeQueue = null;
            }
            
            layoutManager = new LayoutProgressionManager(config, eventBus, shapeFactory, shapeQueueManager, this.externalShapeQueue);
            
            // 初始化分数管理器
            scoreManager = new ScoreManager(eventBus, statistics);
            
            // 创建消除执行器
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

            // 初始化收集追踪器（仅当有收集目标时）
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

            // ShapeFactory gates goal-backed ChallengeLevel queue specials
            // against the same tracker used by the Goals UI and collection
            // events. Legacy JSON goals can replace this tracker later via
            // SetExternalCollectionGoals.
            shapeFactory.SetCollectionTracker(collectionTracker);

            // 初始化棋盘
            externallyOwnedSlotBoards.Clear();
            pendingChallengeCandidateRefill = null;
            Chessboards.Clear();
            Chessboards.AddRange(layoutManager.InitializeChessboards());
            
            // 初始化特殊规则配置（如 PlacementBonusLineMatchRuleConfig）
            InitializeSpecialRuleConfigs();

            // 重置统计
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
                Debug.LogWarning($"[ChallengeLevel] Could not seed gem goals before queue initialization: {ex.Message}");
                return;
            }

            if (mechanicConfig?.target?.values == null || mechanicConfig.target.values.Count < 3)
            {
                return;
            }

            var mergedGoals = new List<CollectionGoal>();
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
                if (type != MechanicBlockTypes.Gem || variant < 1 || variant > 6)
                {
                    continue;
                }

                string blockTypeId = $"{type}_{variant}";
                int existingIndex = mergedGoals.FindIndex(goal =>
                    goal != null && string.Equals(goal.BlockTypeId, blockTypeId, StringComparison.OrdinalIgnoreCase));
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

        /// <summary>
        /// 初始化特殊规则配置（需要事件订阅的规则）
        /// </summary>
        private void InitializeSpecialRuleConfigs()
        {
            foreach (var chessboard in Chessboards)
            {
                if (chessboard?.Config?.MatchRuleConfigs == null) continue;
                
                foreach (var ruleConfig in chessboard.Config.MatchRuleConfigs)
                {
                    // 初始化 PlacementBonusLineMatchRuleConfig
                    if (ruleConfig is Configs.PlacementBonusLineMatchRuleConfig placementBonusRule)
                    {
                        placementBonusRule.InitializeScoring(eventBus, scoreManager);
                    }
                }
            }
        }

        #region 游戏状态管理

        public void SetState(GameState newState)
        {
            if (State == newState) return;

            GameState oldState = State;
            State = newState;

            eventBus?.Publish(new GameStateChangedEvent(newState, oldState));
        }

        public void Pause()
        {
            if (State == GameState.Playing)
                SetState(GameState.Paused);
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
            if (State == GameState.GameOver || State == GameState.Win) return;

            ClearPendingGoalCollections();
            SetState(GameState.GameOver);
            eventBus?.Publish(new GameOverEvent(reason, statistics.TotalScore, statistics.TotalBlocksPlaced, isPlayableAutoEnd));
        }

        public void GameWin()
        {
            if (State == GameState.GameOver || State == GameState.Win) return;

            ClearPendingGoalCollections();
            SetState(GameState.Win);
            eventBus?.Publish(new GameWinEvent(statistics.TotalScore, statistics.TotalBlocksPlaced));
        }

        /// <summary>
        /// A real mechanic clear has queued collection behind an animation.
        /// This token delays only move-limit adjudication, never collection.
        /// </summary>
        public int BeginPendingGoalCollection()
        {
            if (State != GameState.Playing || collectionTracker == null || collectionTracker.IsAllCompleted()) return 0;
            int token = ++nextGoalCollectionToken;
            pendingGoalCollections.Add(token);
            return token;
        }

        public void CompletePendingGoalCollection(int token)
        {
            if (token == 0 || !pendingGoalCollections.Remove(token)) return;
            TryFinalizePendingMoveLimit();
        }

        private void TryFinalizePendingMoveLimit()
        {
            if (!awaitingGoalSettlement || pendingGoalCollections.Count > 0 || State != GameState.Playing) return;
            bool autoEnd = pendingStepLimitAutoEnd;
            awaitingGoalSettlement = false;
            if (collectionTracker != null && collectionTracker.IsAllCompleted()) GameWin();
            else GameOver(GameOverReason.OutOfSteps, autoEnd);
        }

        private void EndAtMoveLimit(bool isPlayableAutoEnd)
        {
            if (pendingGoalCollections.Count > 0)
            {
                awaitingGoalSettlement = true;
                pendingStepLimitAutoEnd = isPlayableAutoEnd;
                return;
            }
            GameOver(GameOverReason.OutOfSteps, isPlayableAutoEnd);
        }

        private void ClearPendingGoalCollections()
        {
            awaitingGoalSettlement = false;
            pendingStepLimitAutoEnd = false;
            pendingGoalCollections.Clear();
        }

        /// <summary>
        /// 限制屏幕边缘安全区（Viewport Clamping）
        /// 防止特效生成在屏幕外
        /// </summary>
        private Vector3 ClampToViewportSafeZone(Vector3 worldPosition)
        {
            if (Camera.main == null) 
            {
                Debug.LogWarning("[ComboSystem] Camera.main is null! Cannot apply viewport clamping.");
                return worldPosition;
            }
            
            // 转换为视口坐标 (0~1)
            Vector3 viewportPos = Camera.main.WorldToViewportPoint(worldPosition);
            
            // 设定安全边界 (例如左右留出20%的空间，上下留白15%)
            // 根据实际测试，Playable中UI可能会更靠近边缘，需要更大的安全区
            float safeMinX = 0.35f;
            float safeMaxX = 0.65f;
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
                Debug.Log($"[ComboSystem] Viewport Clamped: Original({worldPosition}) -> Viewport({viewportPos}) -> Clamped({clampedWorldPos})");
                return new Vector3(clampedWorldPos.x, clampedWorldPos.y, worldPosition.z);
            }
            
            return worldPosition;
        }

        #endregion

        #region 收集目标处理

        /// <summary>
        /// 处理方块销毁事件（用于收集目标追踪）
        /// </summary>
        private void OnBlockDestroyedForCollection(BlockDestroyedEvent evt)
        {
            if (collectionTracker == null) return;
            if (State != GameState.Playing) return;

            // ChallengeLevel gems are collected by MechanicPreviewBridge so
            // that their 2_n variant, fly feedback, and goal binding stay in
            // one path. The native destruction event is still published for
            // the same cell, but must not register that gem a second time.
            if (IsChallengeQueueValidationEnabled()
                && evt?.Block.Type != null
                && IsChallengeGemTypeId(evt.Block.Type.TypeId))
            {
                return;
            }
            
            bool wasCompleted = collectionTracker.IsAllCompleted();
            collectionTracker.OnBlockDestroyed(evt);
            
            if (!wasCompleted && collectionTracker.IsAllCompleted())
            {
                GameWin();
            }
        }

        private static bool IsChallengeGemTypeId(string typeId)
        {
            if (string.IsNullOrEmpty(typeId))
            {
                return false;
            }

            string[] parts = typeId.Split('_');
            return parts.Length == 2
                && int.TryParse(parts[0], out int type)
                && type == MechanicBlockTypes.Gem
                && int.TryParse(parts[1], out int variant)
                && variant >= 1
                && variant <= 6;
        }

        #endregion

        #region 形状放置

        /// <summary>
        /// 尝试在指定棋盘放置形状
        /// </summary>
        public bool TryPlaceShape(Shape shape, Chessboard targetChessboard, Vector2Int position, string sourceShapeMainBlockTypeId = null, bool autoCheckGameOver = true, Chessboard sourceChessboard = null)
        {
            if (State != GameState.Playing || awaitingGoalSettlement) return false;
            if (shape == null || targetChessboard == null) return false;
            if (!Chessboards.Contains(targetChessboard)) return false;
            if (!targetChessboard.CanPlaceShape(shape, position))
            {
                if (Debug.isDebugBuild)
                {
                    Debug.LogWarning($"[GameSession] 放置被拒绝: position=({position.x},{position.y}), reason={targetChessboard.GetPlacementFailureReason(shape, position)}");
                }

                return false;
            }

            int shapeId = targetChessboard.PlaceShape(shape, position);
            if (shapeId <= 0) return false;
            SuccessfulPlacements++;

            // 更新统计
            int blockCount = shape.Blocks?.Length ?? 0;
            statistics.AddBlocksPlaced(blockCount);
            
            // 只允许本次放置新完成的行/列参与消除。
            // 特殊关卡会在初始化时保留完整的展示行（例如整行灯泡/普通块）。
            // 如果直接对整张棋盘 FindMatches，第一次放置任意方块都会把这些
            // 预先存在的完整行误判为本次消除。
            List<MatchResult> pendingMatches = FindMatchesCreatedByPlacement(
                targetChessboard,
                shape,
                position);
            bool willTriggerMatch = pendingMatches.Count > 0;
            
            // 检查是否需要跳过放置加分
            bool skipPlaceScore = false;
            if (willTriggerMatch)
            {
                skipPlaceScore = ShouldSkipPlaceScoreOnMatch(targetChessboard);
            }
            
            // 放置方块分数（每放置一个方块+1分）
            if (blockCount > 0 && !skipPlaceScore)
            {
                scoreManager?.Submit(blockCount, ScoreSource.BlockDestroy, false);
            }
            
            // 通知形状队列管理器（轮次锁定模式）
            if (externalShapeQueue != null && externalShapeQueue.IsActive)
                externalShapeQueue.OnShapePlaced();
            else
                shapeQueueManager?.OnShapePlaced();
            
            // ChallengeLevel never refreshes the whole visible queue after one
            // player move. Only the source candidate that was picked up is
            // eligible for replacement; 1004 keeps its existing all-empty-slot
            // behaviour.
            bool useTargetedChallengeRefill = IsChallengeQueueValidationEnabled()
                && (externalShapeQueue == null || !externalShapeQueue.IsActive)
                && IsNativeChallengeCandidateBoard(sourceChessboard);
            // In a step-limited clear, BlockGroup reserves its scatter cells
            // synchronously while CheckAndExecuteMatches publishes LinesCleared.
            // Delay this move's one refill until that reservation exists so the
            // replacement shape is checked against the resulting board state.
            bool deferStepLimitedRefillUntilAfterMatches = IsTotalStepLimitEnabled()
                && pendingMatches.Count > 0;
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

            // 触发事件
            eventBus?.Publish(new ShapePlacedEvent(shape, targetChessboard, position));

            // 检查消除并传入引发消除的方块类型
            bool hasMatch = CheckAndExecuteMatches(
                targetChessboard,
                sourceShapeMainBlockTypeId,
                pendingMatches);

            if (deferStepLimitedRefillUntilAfterMatches && State == GameState.Playing)
            {
                // Complete the deferred refill exactly once, after synchronous
                // LinesCleared handlers have reserved BlockGroup scatter cells.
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
                // Non-step-limited Challenge levels retain their existing retry
                // when the source slot could not be refilled before the clear.
                RefillChallengeCandidateSlotIfEmpty(sourceChessboard);
            }

            // 如果开启了严格连续限制，且本次放置没有触发任何消除，则触发空放逻辑中断 Combo
            if (!hasMatch)
            {
                scoreManager?.RecordEmptyPlacement();
            }

            // 关卡总步数和试玩提前尾卡是两个独立阈值：前者负责
            // Moves 显示/正常耗尽，后者只负责提前结束试玩。
            bool hasTotalStepLimit = IsTotalStepLimitEnabled();
            bool hasEarlyEndStepLimit = LevelConfig != null
                && LevelConfig.EnableEarlyEndStepLimit
                && LevelConfig.EarlyEndStepLimit > 0;
            if (hasTotalStepLimit || hasEarlyEndStepLimit)
            {
                currentSteps++;
                if (hasTotalStepLimit)
                {
                    eventBus?.Publish(new StepCountChangedEvent(currentSteps, LevelConfig.StepLimit));
                }

                // A real move limit takes precedence when both limits coincide.
                // Matches/goals above have already had a chance to win this move.
                if (hasTotalStepLimit && currentSteps >= LevelConfig.StepLimit)
                {
                    if (State == GameState.Playing)
                    {
                        EndAtMoveLimit(false);
                        return true;
                    }
                }

                if (hasEarlyEndStepLimit && currentSteps >= LevelConfig.EarlyEndStepLimit)
                {
                    // 步数耗尽。如果此时状态已经是Win（因为刚执行了消除导致收集完成），则不触发GameOver。
                    // 否则，触发GameOver。
                    if (State == GameState.Playing)
                    {
                        EndAtMoveLimit(true);
                        return true;
                    }
                }
            }

            // 检查游戏失败
            if (autoCheckGameOver)
                CheckGameOver();

            return true;
        }
        
        /// <summary>
        /// 检查是否应该在触发消除时跳过放置加分
        /// </summary>
        private bool ShouldSkipPlaceScoreOnMatch(Chessboard chessboard)
        {
            if (chessboard?.Config?.MatchRuleConfigs == null) return false;
            
            foreach (var ruleConfig in chessboard.Config.MatchRuleConfigs)
            {
                if (ruleConfig is LineMatchRuleConfig lineConfig && lineConfig.SkipPlaceScoreOnMatch)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 检查并执行消除
        /// </summary>
        private bool CheckAndExecuteMatches(
            Chessboard chessboard,
            string sourceShapeMainBlockTypeId = null,
            List<MatchResult> matches = null)
        {
            if (matchExecutor == null || chessboard == null) return false;

            if (matches == null)
            {
                matches = matchExecutor.FindMatches(chessboard);
            }

            if (matches == null || matches.Count == 0)
            {
                // 没有消除
                return false;
            }

            int blocksBeforeClear = chessboard.GetFilledCellCount();
            int matchCount = matches.Count;
            
            // 计算消除区域的中心点 (必须在 ExecuteMatches 之前计算，因为 matches 会被回收清空)
            Vector3 clearCenter = CalculateClearCenter(chessboard, matches);
            
            // 对 Combo 生成的中心点进行视口安全区限制 (防止生成在屏幕外部)
            Vector3 safeComboCenter = ClampToViewportSafeZone(clearCenter);
            
            // 记录连击（在 ExecuteMatches 前记录，以便消除事件能获取最新的连击数）
            scoreManager?.RecordClear(matchCount);
            
            // 执行消除，获取基础分数并传入引发消除的方块类型
            int baseScore = matchExecutor.ExecuteMatches(chessboard, matches, sourceShapeMainBlockTypeId);
            
            // 通过分数管理器提交分数（应用连击倍率）
            scoreManager?.Submit(baseScore, ScoreSource.LineClear, true, safeComboCenter);

            // 发布连击事件
            if (scoreManager != null && scoreManager.IsCombo)
            {
                Debug.Log($"[ComboSystem] GameSession 广播 ComboEvent: ComboCount={scoreManager.ComboCount}, OriginalPos={clearCenter}, SafePos={safeComboCenter}");
                eventBus?.Publish(new ComboEvent(scoreManager.ComboCount, baseScore, safeComboCenter, chessboard));
            }

            int blocksAfterClear = chessboard.GetFilledCellCount();

            // 全消除检测
            if (blocksBeforeClear > 0 && blocksAfterClear == 0)
            {
                int chessboardIndex = Chessboards.IndexOf(chessboard);
                if (chessboardIndex >= 0)
                {
                    // 全消奖励（不应用连击倍率）
                    scoreManager?.Submit(500, ScoreSource.GridClear, false, clearCenter);

                    eventBus?.Publish(new GridClearedEvent(chessboard, chessboardIndex));
                    eventBus?.Publish(new BeforeLayoutChangeEvent(chessboard, chessboardIndex));

                    layoutManager.TrySwitchToNextLayout(chessboard, chessboardIndex);
                }
            }

            return true;
        }

        /// <summary>Clear lines completed by blocks landing from a BlockGroup scatter.</summary>
        public bool ClearMatchesCreatedByBlockGroup(Chessboard chessboard, IReadOnlyList<Vector2Int> landedPositions)
        {
            if (State != GameState.Playing || matchExecutor == null || chessboard == null
                || landedPositions == null || landedPositions.Count == 0) return false;

            var landed = new HashSet<Vector2Int>(landedPositions);
            List<MatchResult> matches = matchExecutor.FindMatches(chessboard);
            if (matches == null || matches.Count == 0) return false;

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

                if (createdByScatter) matches[writeIndex++] = match;
                else match?.Return();
            }

            if (writeIndex < matches.Count) matches.RemoveRange(writeIndex, matches.Count - writeIndex);
            return CheckAndExecuteMatches(chessboard, matches: matches);
        }

        /// <summary>
        /// 返回由本次放置新产生的匹配，排除初始化时已经完整的行/列。
        /// 这也是特殊关卡与普通关卡共用的真实消除入口：特殊方块仍会
        /// 收到同一条 MatchExecutor/BeforeBlockClear 链路，只是不再被
        /// “与本次放置无关”的预置完整行误触发。
        /// </summary>
        private List<MatchResult> FindMatchesCreatedByPlacement(
            Chessboard chessboard,
            Shape shape,
            Vector2Int position)
        {
            List<MatchResult> matches = matchExecutor != null
                ? matchExecutor.FindMatches(chessboard)
                : new List<MatchResult>();

            if (matches == null || matches.Count == 0 || shape == null)
            {
                return matches ?? new List<MatchResult>();
            }

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            int placedBlockCount = Mathf.Min(
                offsets != null ? offsets.Length : 0,
                shape.Blocks != null ? shape.Blocks.Length : 0);
            if (placedBlockCount == 0)
            {
                ReturnUncreatedMatches(matches, 0);
                return matches;
            }

            var placedPositions = new HashSet<Vector2Int>();
            for (int i = 0; i < placedBlockCount; i++)
            {
                Vector2Int placed = position + offsets[i];
                if (chessboard.IsValidPosition(placed))
                {
                    placedPositions.Add(placed);
                }
            }

            int writeIndex = 0;
            for (int i = 0; i < matches.Count; i++)
            {
                MatchResult match = matches[i];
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
            if (matches == null)
            {
                return;
            }

            for (int i = keepCount; i < matches.Count; i++)
            {
                matches[i]?.Return();
            }

            if (keepCount < matches.Count)
            {
                matches.RemoveRange(keepCount, matches.Count - keepCount);
            }
        }
        
        /// <summary>
        /// 计算消除区域的中心点
        /// </summary>
        private Vector3 CalculateClearCenter(Chessboard chessboard, List<MatchResult> matches)
        {
            if (matches == null || matches.Count == 0)
                return Vector3.zero;
            
            float sumX = 0, sumY = 0;
            int count = 0;
            
            foreach (var match in matches)
            {
                for (int i = 0; i < match.PositionCount; i++)
                {
                    var pos = match.MatchedPositions[i];
                    sumX += pos.x;
                    sumY += pos.y;
                    count++;
                }
            }
            
            if (count == 0) return Vector3.zero;
            
            float cellSize = chessboard.ActualCellSize / 100f;
            float spacing = (chessboard.Config?.CellSpacing ?? 2f) / 100f;
            
            // 计算基于格子大小的局部偏移量
            float localOffsetX = (sumX / count) * (cellSize + spacing);
            float localOffsetY = (sumY / count) * (cellSize + spacing);
            
            // 加上棋盘自身在世界空间中的坐标
            Vector3 boardWorldPos = Feedback.FeedbackDispatcher.Instance != null 
                ? Feedback.FeedbackDispatcher.Instance.GetWorldPosition(chessboard, Vector2Int.zero) 
                : Vector3.zero;
            
            // 如果能获取到 GridView 的准确零点位置，就直接加上局部偏移
            if (boardWorldPos != Vector3.zero)
            {
                 // 注意：对于以左下角为原点的格子系，如果偏移量是正的，可能需要根据具体锚点做一些调整
                 // 为了保险起见，我们将中心点额外向屏幕中心靠拢一部分（混合方案）
                 Vector3 exactCenter = new Vector3(boardWorldPos.x + localOffsetX, boardWorldPos.y + localOffsetY, 0);
                 
                 // 获取相机中心点
                 if (Camera.main != null)
                 {
                     Vector3 screenCenterWorld = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 0f));
                     screenCenterWorld.z = 0; // 确保在2D平面上
                     
                     // 向中心点偏移 30% ，增加容错率
                     exactCenter = Vector3.Lerp(exactCenter, screenCenterWorld, 0.3f);
                 }
                 
                 return exactCenter;
            }

            return new Vector3(localOffsetX, localOffsetY, 0);
        }

        #endregion

        #region 游戏失败检测

        public bool CheckGameOver()
        {
            if (awaitingGoalSettlement) return false;
            // 如果配置中禁用了游戏失败检测，直接返回
            if (LevelConfig != null && !LevelConfig.EnableGameOverCheck)
            {
                return false;
            }
            
            // 开启步数限制时仍然需要检测是否无块可放。
            Debug.Log($"[GameSession] CheckGameOver called, State={State}");
            
            if (State != GameState.Playing) return State == GameState.GameOver;
            
            // 检查是否有任何有效移动
            bool hasValidMove = HasAnyValidMove();
            Debug.Log($"[GameSession] CheckGameOver: hasValidMove={hasValidMove}");
            
            if (!hasValidMove)
            {
                // 检查是否所有形状槽Grid都为空
                bool allShapeSlotsEmpty = AreAllShapeSlotsEmpty();
                
                // 如果所有形状槽都为空，且批次模式下还有待放置的形状，说明在等待填充
                if (allShapeSlotsEmpty && shapeQueueManager?.IsBatchMode == true && shapeQueueManager.PendingInBatch > 0)
                {
                    return false;
                }
                
                // 如果形状槽有形状但都无法放置，或者形状槽为空且没有待填充的形状，则游戏失败
                Debug.Log($"[GameSession] CheckGameOver: 触发游戏失败!");
                GameOver(GameOverReason.NoValidMoves);
                return true;
            }

            return false;
        }
        
        /// <summary>
        /// 检查所有形状槽Grid是否都为空
        /// </summary>
        private bool AreAllShapeSlotsEmpty()
        {
            foreach (var board in Chessboards)
            {
                if (board?.Config == null) continue;
                if (!board.Config.AllowRemoveShape) continue;
                
                if (!board.IsEmpty())
                {
                    return false;
                }
            }
            return true;
        }

        public bool HasAnyValidMove()
        {
            return HasValidMoveFromShapeSlots();
        }
        
        /// <summary>
        /// 检查形状槽Grid上的形状是否能放置到目标Grid
        /// </summary>
        private bool HasValidMoveFromShapeSlots()
        {
            // 使用缓存的列表避免每次调用都分配内存
            if (cachedTargetBoards == null)
                cachedTargetBoards = new List<Chessboard>(4);
            else
                cachedTargetBoards.Clear();
            
            // 找出所有允许放置的目标棋盘
            foreach (var board in Chessboards)
            {
                if (board?.Config != null && board.Config.AllowPlaceShape)
                {
                    cachedTargetBoards.Add(board);
                    Debug.Log($"[GameSession] 目标棋盘: {board.Config.Width}x{board.Config.Height}, 已填充={board.GetFilledCellCount()}");
                }
            }
            
            if (cachedTargetBoards.Count == 0) 
            {
                Debug.Log($"[GameSession] HasValidMoveFromShapeSlots: 没有目标棋盘");
                return false;
            }
            
            // 遍历所有形状槽Grid（AllowRemoveShape = true 的Grid）
            foreach (var sourceBoard in Chessboards)
            {
                if (sourceBoard?.Config == null) continue;
                if (!sourceBoard.Config.AllowRemoveShape) continue;
                
                Debug.Log($"[GameSession] 检查形状槽: IsEmpty={sourceBoard.IsEmpty()}, FilledCount={sourceBoard.GetFilledCellCount()}");
                
                if (sourceBoard.IsEmpty()) continue;

                // Configured/custom shapes can contain gaps. Keep their original definition for
                // game-over checks instead of splitting them into connected components.
                Shape configuredSlotShape;
                if (layoutManager != null && layoutManager.TryGetSlotShape(sourceBoard, out configuredSlotShape))
                {
                    foreach (var targetBoard in cachedTargetBoards)
                    {
                        if (targetBoard.CanPlaceShapeAnywhereWithRotation(configuredSlotShape)) return true;
                    }
                    continue;
                }
                
                // 获取这个Grid上的所有形状
                var shapesOnGrid = ExtractAllShapesFromGrid(sourceBoard);
                Debug.Log($"[GameSession] 形状槽提取到 {shapesOnGrid?.Count ?? 0} 个形状");
                
                if (shapesOnGrid == null || shapesOnGrid.Count == 0) continue;
                
                // 检查每个形状是否能放到任何目标棋盘
                foreach (var shapeOnGrid in shapesOnGrid)
                {
                    var offsets = shapeOnGrid.GetRotatedOffsets();
                    Debug.Log($"[GameSession] 检查形状: 方块数={shapeOnGrid.Blocks?.Length}, 偏移数={offsets?.Length}");
                    
                    foreach (var targetBoard in cachedTargetBoards)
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
            
            Debug.Log($"[GameSession] HasValidMoveFromShapeSlots: 没有可放置的形状");
            return false;
        }
        
        // 缓存的目标棋盘列表，避免每次检查都分配内存
        private List<Chessboard> cachedTargetBoards;
        
        /// <summary>
        /// 从Grid中提取所有形状（用于失败检测）
        /// Luna/WebGL 优化：使用缓存的集合避免频繁内存分配
        /// </summary>
        private List<Shape> ExtractAllShapesFromGrid(Chessboard board)
        {
            // 使用缓存的结果列表
            if (cachedExtractedShapes == null)
                cachedExtractedShapes = new List<Shape>(8);
            else
                cachedExtractedShapes.Clear();
            
            if (board == null || board.IsEmpty()) return cachedExtractedShapes;
            
            // 使用缓存的 HashSet
            if (cachedGlobalVisited == null)
                cachedGlobalVisited = new HashSet<Vector2Int>();
            else
                cachedGlobalVisited.Clear();
            
            // 使用缓存的临时列表
            if (cachedPositions == null)
                cachedPositions = new List<Vector2Int>(16);
            if (cachedBlocks == null)
                cachedBlocks = new List<Block>(16);
            if (cachedQueue == null)
                cachedQueue = new Queue<Vector2Int>(16);
            
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            
            // 遍历所有格子，找到所有不相连的形状
            for (int y = 0; y < board.Config.Height; y++)
            {
                for (int x = 0; x < board.Config.Width; x++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    if (cachedGlobalVisited.Contains(pos)) continue;
                    if (!board.HasBlockAt(pos)) continue;
                    
                    // 使用洪水填充找到这个形状的所有方块
                    cachedPositions.Clear();
                    cachedBlocks.Clear();
                    cachedQueue.Clear();
                    
                    cachedQueue.Enqueue(pos);
                    cachedGlobalVisited.Add(pos);
                    
                    while (cachedQueue.Count > 0)
                    {
                        var current = cachedQueue.Dequeue();
                        var cell = board.GetCell(current);
                        
                        if (cell?.CurrentBlock == null || !cell.CurrentBlock.Value.IsValid)
                            continue;
                        
                        cachedPositions.Add(current);
                        cachedBlocks.Add(cell.CurrentBlock.Value);
                        
                        foreach (var dir in directions)
                        {
                            var neighbor = current + dir;
                            if (!board.IsValidPosition(neighbor) || cachedGlobalVisited.Contains(neighbor))
                                continue;
                            
                            if (board.HasBlockAt(neighbor))
                            {
                                cachedGlobalVisited.Add(neighbor);
                                cachedQueue.Enqueue(neighbor);
                            }
                        }
                    }
                    
                    if (cachedPositions.Count > 0)
                    {
                        // 创建临时Shape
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
        
        // 缓存的集合，避免每次检查都分配内存
        private List<Shape> cachedExtractedShapes;
        private HashSet<Vector2Int> cachedGlobalVisited;
        private List<Vector2Int> cachedPositions;
        private List<Block> cachedBlocks;
        private Queue<Vector2Int> cachedQueue;

        #endregion

        #region 辅助方法

        public Chessboard GetChessboard(int index)
        {
            if (index < 0 || index >= Chessboards.Count) return null;
            return Chessboards[index];
        }

        public int ChessboardCount => Chessboards.Count;
        public MatchExecutor GetMatchExecutor() => matchExecutor;
        public IEventBus GetEventBus() => eventBus;
        public ShapeFactory GetShapeFactory() => shapeFactory;

        /// <summary>
        /// Allows a runtime level provider (for example the special-mechanic
        /// bridge) to keep the layout manager's configured slot shape in sync
        /// with the shape currently rendered in a candidate board.
        /// </summary>
        public void SetExternalSlotShape(Chessboard chessboard, Shape shape)
        {
            layoutManager?.SetSlotShape(chessboard, shape);
        }

        /// <summary>
        /// Gives an external queue exclusive ownership of a source-slot board.
        /// This is intentionally per-session/per-board so normal 1004 boards keep
        /// their original AutoRefillWhenEmpty behaviour.
        /// </summary>
        public void SetExternalSlotOwnership(Chessboard chessboard, bool owned)
        {
            if (chessboard == null)
            {
                return;
            }

            if (owned)
            {
                externallyOwnedSlotBoards.Add(chessboard);
            }
            else
            {
                externallyOwnedSlotBoards.Remove(chessboard);
            }
        }

        public bool IsExternalSlotOwned(Chessboard chessboard)
        {
            return chessboard != null && externallyOwnedSlotBoards.Contains(chessboard);
        }

        /// <summary>
        /// Installs collection goals supplied after the base template session
        /// was created (for example by the special-mechanic bridge). The
        /// normal session creates CollectionTracker from the initial
        /// LevelConfig; legacy JSON is intentionally applied later, so this
        /// method also creates and subscribes the tracker when needed.
        /// </summary>
        public void SetExternalCollectionGoals(CollectionGoal[] goals)
        {
            if (LevelConfig != null)
            {
                LevelConfig.CollectionGoals = goals;
            }

            if (eventBus == null)
            {
                return;
            }

            if (collectionTracker == null)
            {
                collectionTracker = new CollectionTracker();
                eventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyedForCollection);
            }

            collectionTracker.Initialize(goals, eventBus);
            shapeFactory?.SetCollectionTracker(collectionTracker);
            // ChallengeLevel installs the authoritative mechanic JSON goals
            // after the initial candidate boards have already been filled.
            // Count those visible gem cells before the next refill.  The
            // budget is based on total gems that have appeared, not only on
            // the number already collected, so a picked gem must not open a
            // new spawn slot.
            shapeFactory?.ReconcileGemReservations(Chessboards);
            // Sanitize only candidate-slot cells that exceeded the
            // authoritative ChallengeLevel gem budget. Authored main-board
            // gems are intentionally left untouched.
            shapeFactory?.TrimExcessGemQueue(Chessboards);
        }

        /// <summary>
        /// Removes completed ChallengeLevel gem visuals that are still
        /// present in native candidate slots. The monotonic generation budget
        /// stays in ShapeFactory, so this does not allow new gems to spawn.
        /// </summary>
        public int ClearCompletedChallengeGemQueue(string blockTypeId)
        {
            if (!IsChallengeQueueValidationEnabled() || shapeFactory == null)
            {
                return 0;
            }

            return shapeFactory.ClearCompletedGemQueue(Chessboards, blockTypeId);
        }

        /// <summary>
        /// 从形状队列创建形状
        /// </summary>
        public Shape CreateShapeFromPool(Chessboard sourceChessboard = null)
        {
            if (externalShapeQueue != null && externalShapeQueue.IsActive)
            {
                Shape externalShape;
                if (externalShapeQueue.TryTakeNextSlot(out externalShape))
                {
                    if (externalShape != null) return externalShape;

                    if (shapeQueueManager != null && shapeFactory != null && shapeQueueManager.TryGetRandomShape(out ShapeVariant fillVariant))
                        return shapeFactory.CreateFromVariant(fillVariant, sourceChessboard);

                    externalShapeQueue.RevertLastShape();
                    Debug.LogWarning("[ExternalPreview] Failed to fill an empty external slot from the template random pool.");
                    return null;
                }
                if (!externalShapeQueue.IsExhausted) return null;

                Debug.Log("[ExternalPreview] External rounds exhausted; switching to template random pool.");
                externalShapeQueue = null;
                if (shapeQueueManager != null && shapeFactory != null && shapeQueueManager.TryGetRandomShape(out ShapeVariant randomVariant))
                    return shapeFactory.CreateFromVariant(randomVariant, sourceChessboard);
                return null;
            }

            if (shapeQueueManager == null || shapeFactory == null) return null;
            
            if (shapeQueueManager.TryGetNextShape(out ShapeVariant variant))
            {
                return shapeFactory.CreateFromVariant(variant, sourceChessboard);
            }
            return null;
        }

        /// <summary>
        /// Retries only the candidate slot that was picked up for the current
        /// ChallengeLevel move. MechanicPreviewBridge calls this after special
        /// clear/gravity synchronization; it must never refresh sibling slots.
        /// </summary>
        public void RetryPendingChallengeCandidateRefill()
        {
            if (pendingChallengeCandidateRefill == null)
            {
                return;
            }

            RefillChallengeCandidateSlotIfEmpty(pendingChallengeCandidateRefill);
        }

        private bool IsNativeChallengeCandidateBoard(Chessboard chessboard)
        {
            return chessboard != null
                && Chessboards != null
                && Chessboards.Contains(chessboard)
                && chessboard.Config != null
                && chessboard.Config.AutoRefillWhenEmpty
                && chessboard.Config.AllowRemoveShape
                && !chessboard.Config.AllowPlaceShape;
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
            if (chessboardIndex < 0)
            {
                return;
            }

            RefillEmptyAutoFillGrid(chessboard, chessboardIndex);
            if (!chessboard.IsEmpty())
            {
                pendingChallengeCandidateRefill = null;
            }
        }
        
        /// <summary>
        /// 尝试填充所有空的自动填充Grid
        /// </summary>
        public void TryRefillAllEmptyAutoFillGrids()
        {
            for (int i = 0; i < Chessboards.Count; i++)
            {
                var chessboard = Chessboards[i];
                if (chessboard?.Config == null) continue;
                if (IsExternalSlotOwned(chessboard)) continue;
                
                // 只处理配置了自动填充且为空的Grid
                if (!chessboard.Config.AutoRefillWhenEmpty) continue;
                if (!chessboard.IsEmpty()) continue;
                
                RefillEmptyAutoFillGrid(chessboard, i);
            }

        }
        
        /// <summary>
        /// 填充空的自动填充Grid
        /// </summary>
        public void RefillEmptyAutoFillGrid(Chessboard chessboard, int chessboardIndex)
        {
            RefillEmptyAutoFillGridInternal(chessboard, chessboardIndex, false);
        }

        /// <summary>
        /// Lets the owner of an external slot explicitly request the template
        /// random-pool fallback without reopening the slot to automatic refills.
        /// </summary>
        public void RefillExternallyOwnedSlotFromNativePool(Chessboard chessboard, int chessboardIndex)
        {
            RefillEmptyAutoFillGridInternal(chessboard, chessboardIndex, true);
        }

        private void RefillEmptyAutoFillGridInternal(Chessboard chessboard, int chessboardIndex, bool externalOwnerRequest)
        {
            if (chessboard == null) return;
            if (IsExternalSlotOwned(chessboard) && !externalOwnerRequest) return;

            // A source slot must contain at most one candidate shape.  Several
            // asynchronous 1014 paths can request a refill in the same frame
            // (native placement, the mechanic post-clear coroutine, and Luna's
            // retry handoff).  The old method trusted every caller to have
            // checked IsEmpty(), so a second request could append another
            // shape on top of the existing cells at the same queue position.
            // Refilling a non-empty slot is never valid; leave its current
            // shape intact and let the next empty-slot pass handle it.
            if (!chessboard.IsEmpty())
            {
                Debug.LogWarning(
                    $"[ShapeQueue] skip duplicate refill for non-empty slot {chessboardIndex} " +
                    $"({chessboard.GetFilledCellCount()} cells)." );
                return;
            }

            // The previous slot shape has already been picked up.
            layoutManager?.SetSlotShape(chessboard, null);
            
            Shape shape = null;
            
            // ChallengeLevel's native pool may retry; an externally authored
            // queue keeps its authored order and is intentionally untouched.
            if ((externalShapeQueue == null || !externalShapeQueue.IsActive) &&
                (IsChallengeQueueValidationEnabled() || IsTotalStepLimitEnabled()))
            {
                // 最多尝试 100 次，防止死循环
                int maxTries = 100;
                for (int i = 0; i < maxTries; i++)
                {
                    shape = CreateShapeFromPool(chessboard);
                    if (shape == null) break;
                    
                    Vector2Int candidatePosition = shape != null
                        ? CalculateCenteredPosition(chessboard, shape)
                        : Vector2Int.zero;
                    if (IsShapePlacable(shape)
                        && chessboard.CanPlaceShapeInternal(shape, candidatePosition))
                    {
                        break;
                    }
                    else
                    {
                        // 形状被拒绝，撤销获取计数
                        if (externalShapeQueue != null && externalShapeQueue.IsActive)
                            externalShapeQueue.RevertLastShape();
                        else
                            shapeQueueManager?.RevertLastShape();
                        shapeFactory?.ReleaseGemReservations(shape);
                        shape = null;
                    }
                }
            }
            else
            {
                shape = CreateShapeFromPool(chessboard);
            }

            if (shape == null)
            {
                return;
            }
            
            // 计算居中位置
            var position = CalculateCenteredPosition(chessboard, shape);
            
            // 使用系统方法放置，绕过AllowPlaceShape检查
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
        
        /// <summary>
        /// 检查形状是否可以放置在任何目标棋盘上
        /// </summary>
        private bool IsShapePlacable(Shape shape)
        {
            if (shape == null) return false;
            
            foreach (var board in Chessboards)
            {
                if (board?.Config != null && board.Config.AllowPlaceShape)
                {
                    if (board.CanPlaceShapeAnywhereWithRotation(shape))
                    {
                        return true;
                    }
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
            return LevelConfig != null
                && LevelConfig.EnableStepLimit
                && LevelConfig.StepLimit > 0;
        }

        /// <summary>
        /// Verifies that each native candidate board still contains exactly its
        /// tracked shape. This is an integrity repair only: a healthy visible
        /// candidate must not be replaced merely because the main board changed
        /// and that shape is temporarily difficult to place.
        /// </summary>
        public bool EnsureChallengeQueueShapesArePlaceable()
        {
            if (!IsChallengeQueueValidationEnabled()
                || (externalShapeQueue != null && externalShapeQueue.IsActive)
                || Chessboards == null)
            {
                return false;
            }

            bool changed = false;
            for (int i = 0; i < Chessboards.Count; i++)
            {
                Chessboard board = Chessboards[i];
                if (board?.Config == null
                    || !board.Config.AutoRefillWhenEmpty
                    || !board.Config.AllowRemoveShape
                    || board.IsEmpty())
                {
                    continue;
                }

                if (layoutManager == null || !layoutManager.TryGetSlotShape(board, out Shape currentShape))
                {
                    continue;
                }

                if (IsCandidateSlotStateConsistent(board, currentShape))
                {
                    continue;
                }

                Debug.LogWarning(
                    $"[ChallengeLevel] queue slot {i} is inconsistent with its single candidate " +
                    $"(filled={board.GetFilledCellCount()}, expected={currentShape.Blocks?.Length ?? 0}); " +
                    "replacing it from the native pool.");
                board.Clear();
                layoutManager.SetSlotShape(board, null);
                RefillEmptyAutoFillGridInternal(board, i, false);
                changed = true;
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

            int expectedBlockCount = Mathf.Min(offsets.Length, shape.Blocks?.Length ?? 0);
            if (expectedBlockCount <= 0 || board.GetFilledCellCount() != expectedBlockCount)
            {
                return false;
            }

            Vector2Int anchor = CalculateCenteredPosition(board, shape);
            var expectedPositions = new HashSet<Vector2Int>();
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
        
        /// <summary>
        /// 计算形状放置位置（水平居中，底部贴合）
        /// </summary>
        private Vector2Int CalculateCenteredPosition(Chessboard chessboard, Shape shape)
        {
            var offsets = shape.GetRotatedOffsets();
            if (offsets == null || offsets.Length == 0)
                return Vector2Int.zero;

            int minX = int.MaxValue, minY = int.MaxValue;
            int maxX = int.MinValue, maxY = int.MinValue;

            foreach (var offset in offsets)
            {
                minX = Mathf.Min(minX, offset.x);
                maxX = Mathf.Max(maxX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxY = Mathf.Max(maxY, offset.y);
            }

            int shapeWidth = maxX - minX + 1;

            int gridWidth = chessboard.Config.Width;

            // 水平居中
            int startX = (gridWidth - shapeWidth) / 2 - minX;
            // 底部贴合：形状最低点放在y=0
            int startY = -minY;

            return new Vector2Int(startX, startY);
        }

        /// <summary>
        /// 添加分数（外部调用，如道具奖励等）
        /// </summary>
        public void AddScore(int score, ScoreSource source = ScoreSource.Bonus)
        {
            scoreManager?.Submit(score, source, false);
        }

        public void Reset()
        {
            ClearPendingGoalCollections();
            foreach (var chessboard in Chessboards)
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
        
        /// <summary>
        /// 清理资源，取消事件订阅
        /// </summary>
        public void Cleanup()
        {
            ClearPendingGoalCollections();
            if (eventBus != null && collectionTracker != null)
            {
                eventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyedForCollection);
            }
            
            // 清理特殊规则配置
            CleanupSpecialRuleConfigs();
            
            collectionTracker = null;
            externallyOwnedSlotBoards.Clear();
        }
        
        /// <summary>
        /// 清理特殊规则配置
        /// </summary>
        private void CleanupSpecialRuleConfigs()
        {
            foreach (var chessboard in Chessboards)
            {
                if (chessboard?.Config?.MatchRuleConfigs == null) continue;
                
                foreach (var ruleConfig in chessboard.Config.MatchRuleConfigs)
                {
                    if (ruleConfig is Configs.PlacementBonusLineMatchRuleConfig placementBonusRule)
                    {
                        placementBonusRule.CleanupScoring();
                    }
                }
            }
        }
        
        /// <summary>
        /// 计算配置中自动填充Grid的数量
        /// </summary>
        private int CountAutoFillGrids(LevelConfig config)
        {
            if (config?.GridConfigs == null) return 3; // 默认值
            
            int count = 0;
            var countedSlots = new HashSet<string>();
            
            foreach (var gridEntry in config.GridConfigs)
            {
                if (gridEntry?.Config == null) continue;
                if (!gridEntry.Config.AutoRefillWhenEmpty) continue;
                
                // 每个SlotId只计算一次（因为同一个槽位可能有多个布局）
                if (!countedSlots.Contains(gridEntry.SlotId))
                {
                    countedSlots.Add(gridEntry.SlotId);
                    count++;
                }
            }
            
            return Mathf.Max(1, count); // 至少为1
        }

        #endregion
    }
}
