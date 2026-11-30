using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Feedback;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using DG.Tweening;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    // Keep this source touched so an already-open Unity editor performs a full script refresh.
    public class MechanicPreviewBridge : MonoBehaviour
    {
        private const float BlockGroupScatterStartDelay = 0.7f;
        private const float ToasterBreadFlyEventTime = 0.4667f;
        private const string ToasterBreadFlyEventName = "bread_fly";
        private const string ToasterBreadFlyBoneName = "show_fly";
        private const string GiftBoxBearFlyEventName = "giftbox_bear_fly";
        private const string GiftBoxBearFlyBoneName = "bear_free";
        private const float CurtainCollectionClickCooldown = 0.25f;

        private class PendingMechanicCollectionFly
        {
            public Chessboard chessboard;
            public Vector2Int position;
            public MechanicBlock block;
            public LevelConfig levelConfig;
            public GameSession session;
            public Vector3? flyWorldScale;
            public int goalSettlementToken;
            public bool collectionAnimationStarted;
            public MechanicOverlayView collectionAnimationOwner;
        }

        private struct GravitySourceVisual
        {
            public Sprite sprite;
            public Color color;
            public Vector3 scale;
            public int sortingLayerId;
            public int sortingOrder;
        }

        [SerializeField] private TextAsset mechanicLevelJson;
        [SerializeField] private string resourcesLevelPath = "MechanicLevels/demo_level";
        [SerializeField] private int targetChessboardIndex;
        [SerializeField] private int firstCandidateChessboardIndex = 1;
        [SerializeField] private bool applyOnStart = true;
        [SerializeField] private bool clearBoardBeforeApply = true;
        // Candidate/source boards are owned by GameSession's normal LevelConfig
        // ShapeLibrary/ShapeVariants/Rounds pipeline.  The legacy mechanic JSON
        // blockQueue is kept only for wire compatibility and is not a runtime
        // source of candidate shapes.
        [SerializeField] private bool showOverlayView = true;
        [SerializeField] private bool syncStepCountToRemainingMoves = true;
        [SerializeField] private bool syncTargetsToCollectionGoals = true;
        [SerializeField] private float gravitySecondsPerCell = 0.08f;
        [SerializeField] private float gravityMinDuration = 0.08f;
        [SerializeField] private float clearWaveSecondsPerCell = 0.06f;
        [SerializeField] private bool watchCommandLineLevelFile = true;
        [SerializeField] private float commandLineLevelPollInterval = 0.25f;
        [SerializeField] private MechanicVisualRegistry visualRegistry;
        [SerializeField] private List<MechanicTargetBinding> targetBindings = new List<MechanicTargetBinding>();

        private const string MechanicLevelArgumentName = "--mechanic-level";

        public MechanicBoardRuntime Runtime { get; private set; }

        private IEventBus eventBus;
        private int pendingPickedCandidateSlot = -1;
        private MechanicOverlayView overlayView;
        private MechanicClickInputRouter clickInputRouter;
        private bool postClearMechanicUpdateScheduled;
        private bool postClearMechanicUpdatePending;
        private int postClearMechanicUpdateGeneration;
        private Chessboard scheduledPostClearMechanicChessboard;
        private bool resumePostClearMechanicOnEnable;
        private Chessboard resumePostClearMechanicChessboard;
        private bool resumePostClearMechanicPending;
        private bool deferRabbitReservationReleaseDuringDisableRecovery;
        private int lastJewelryBoxToggleStep = -1;
        private int lastGopherMoveStep;
        private int mechanicStepCounter;
        private string commandLineLevelPath;
        private DateTime commandLineLevelLastWriteUtc;
        private Coroutine commandLineLevelWatchCoroutine;
        private Coroutine postClearMechanicUpdateCoroutine;
        private readonly HashSet<int> pendingClearedRows = new HashSet<int>();
        private readonly HashSet<int> pendingClearedColumns = new HashSet<int>();
        private readonly Dictionary<int, HashSet<Vector2Int>> jewelryBoxToggleExclusionsByStep = new Dictionary<int, HashSet<Vector2Int>>();
        private readonly HashSet<Vector2Int> pendingJewelryBoxUnlockAfterHit = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> pendingJewelryBoxStateChangeAnimations = new HashSet<Vector2Int>();
        private readonly HashSet<int> processedCupHolderRows = new HashSet<int>();
        private readonly HashSet<int> processedCupHolderColumns = new HashSet<int>();
        private readonly HashSet<int> processedCrystalHits = new HashSet<int>();
        private readonly List<int> crystalLineHitKeys = new List<int>(8);
        private readonly HashSet<int> processedPipeHits = new HashSet<int>();
        private readonly HashSet<int> pendingGravityBlockedColumns = new HashSet<int>();
        private readonly List<Vector2Int> lastPlacedCells = new List<Vector2Int>();
        private readonly HashSet<int> clearWaveRows = new HashSet<int>();
        private readonly HashSet<int> clearWaveColumns = new HashSet<int>();
        private readonly Dictionary<int, float> nextCurtainCollectionClickTime = new Dictionary<int, float>();
        private readonly List<PendingMechanicCollectionFly> pendingMechanicCollectionFlys = new List<PendingMechanicCollectionFly>();
        private readonly HashSet<PendingMechanicCollectionFly> unsettledGoalCollections = new HashSet<PendingMechanicCollectionFly>();
        private Coroutine goalSettlementWatchCoroutine;
        private readonly Dictionary<Chessboard, HashSet<int>> rabbitPlacementReservationTokens = new Dictionary<Chessboard, HashSet<int>>();
        private sealed class BlockGroupScatterReservation
        {
            public Chessboard board;
            public int token;

            public BlockGroupScatterReservation(Chessboard board, int token)
            {
                this.board = board;
                this.token = token;
            }
        }

        private readonly Dictionary<MechanicBoardRuntime.BlockGroupScatterRequest, BlockGroupScatterReservation> blockGroupScatterReservations =
            new Dictionary<MechanicBoardRuntime.BlockGroupScatterRequest, BlockGroupScatterReservation>();
        private int blockGroupScatterGeneration;
        private int activeRabbitPreGravityFenceToken;
        private Chessboard activeRabbitPreGravityFenceBoard;
        private HashSet<Vector2Int> activeRabbitPreGravityFenceCells = new HashSet<Vector2Int>();
        private int queuedRabbitPreGravityFenceToken;
        private Chessboard queuedRabbitPreGravityFenceBoard;
        private HashSet<Vector2Int> queuedRabbitPreGravityFenceCells = new HashSet<Vector2Int>();
        private bool postClearWorkerGravityStarted;
        private Sequence activeGravitySpriteFallSequence;
        private readonly HashSet<GameObject> activeGravitySpriteFallObjects = new HashSet<GameObject>();
        private Vector2Int clearWavePlacedPosition;
        private bool hasClearWavePlacedPosition;
        private bool clearWaveTimingActive;
        private int clearWaveRevision;
        private bool mailboxBatchCloseResolved;
        private bool mailboxBatchShouldClose;
        private bool hasAppliedConfiguredLevel;

        public bool IsReady => hasAppliedConfiguredLevel && Runtime != null;

        private void OnEnable()
        {
            MatchExecutor.BeforeBlockClear += TryConsumeMechanicBeforeNativeClear;
            RecoverBlockGroupScatterReservations();
            if (resumePostClearMechanicOnEnable)
            {
                var initializer = SceneInitializer.Instance;
                Chessboard currentTarget = GetTargetChessboard(initializer);
                if (resumePostClearMechanicChessboard == null)
                {
                    resumePostClearMechanicOnEnable = false;
                    resumePostClearMechanicPending = false;
                }
                else
                if (resumePostClearMechanicChessboard != null
                    && currentTarget != null
                    && resumePostClearMechanicChessboard != currentTarget)
                {
                    // The old worker belonged to a board that has since been
                    // replaced. Never replay it against the newly loaded level.
                    resumePostClearMechanicOnEnable = false;
                    resumePostClearMechanicChessboard = null;
                    resumePostClearMechanicPending = false;
                }
                else if (TrySynchronizeRuntimeToChessboard(resumePostClearMechanicChessboard, initializer))
                {
                    bool hadPendingWork = resumePostClearMechanicPending;
                    ReleaseRabbitPlacementReservationsForBoard(resumePostClearMechanicChessboard);
                    resumePostClearMechanicOnEnable = false;
                    resumePostClearMechanicChessboard = null;
                    resumePostClearMechanicPending = false;
                    SchedulePostClearMechanicUpdate();
                    if (hadPendingWork)
                    {
                        SchedulePostClearMechanicUpdate();
                    }
                    return;
                }
                else
                {
                    // Keep both retry marker and reservations until this sync can
                    // safely restore the board on a later enable.
                    return;
                }
            }

            ReleaseSyncedRabbitPlacementReservations(
                SyncRuntimeForActiveRabbitPlacementReservations());
        }

        private void OnDisable()
        {
            CancelPendingGoalCollections();
            blockGroupScatterGeneration++;
            MatchExecutor.BeforeBlockClear -= TryConsumeMechanicBeforeNativeClear;
            RecoverBlockGroupScatterReservations();
            bool hadUnfinishedWorker = postClearMechanicUpdateScheduled
                || postClearMechanicUpdatePending
                || postClearMechanicUpdateCoroutine != null
                || resumePostClearMechanicOnEnable;
            bool hadPendingWork = postClearMechanicUpdatePending || resumePostClearMechanicPending;
            Chessboard workerChessboard = scheduledPostClearMechanicChessboard ?? resumePostClearMechanicChessboard;
            deferRabbitReservationReleaseDuringDisableRecovery = true;
            try
            {
                StopPostClearMechanicUpdateWorker();
                if (hadUnfinishedWorker)
                {
                    resumePostClearMechanicOnEnable = true;
                    resumePostClearMechanicChessboard = workerChessboard;
                    resumePostClearMechanicPending |= hadPendingWork;
                    if (TrySynchronizeRuntimeToChessboard(workerChessboard, SceneInitializer.Instance))
                    {
                        ReleaseRabbitPlacementReservationsForBoard(workerChessboard);
                    }
                }
                else if (rabbitPlacementReservationTokens.Count > 0)
                {
                    ReleaseSyncedRabbitPlacementReservations(
                        SyncRuntimeForActiveRabbitPlacementReservations());
                }
            }
            finally
            {
                deferRabbitReservationReleaseDuringDisableRecovery = false;
            }
        }

        private IEnumerator Start()
        {
            if (visualRegistry == null)
            {
                visualRegistry = Resources.Load<MechanicVisualRegistry>("Config/Mechanic/MechanicVisualRegistry");
            }

            if (!applyOnStart)
            {
                yield break;
            }

            yield return WaitForSceneSession();
            if (!hasAppliedConfiguredLevel)
            {
                ApplyConfiguredLevelToCurrentSession();
            }
            StartCommandLineLevelWatcher();
        }

        private IEnumerator WaitForSceneSession()
        {
            const int maxFrames = 60;
            int frame = 0;
            while (frame < maxFrames)
            {
                var initializer = SceneInitializer.Instance;
                if (initializer != null && initializer.Session != null && initializer.Session.Chessboards != null && initializer.Session.Chessboards.Count > 0)
                {
                    yield break;
                }

                frame++;
                yield return null;
            }
        }

        public void ApplyConfiguredLevelToCurrentSession(string jsonOverride = null)
        {
            var initializer = SceneInitializer.Instance;
            if (initializer == null || initializer.Session == null)
            {
                Debug.LogError("[MechanicPreviewBridge] SceneInitializer session is not ready.");
                return;
            }

            if (visualRegistry == null)
            {
                visualRegistry = Resources.Load<MechanicVisualRegistry>("Config/Mechanic/MechanicVisualRegistry");
            }

            Debug.Log($"[MechanicPreviewBridge] Applying mechanic level. targetChessboardIndex={targetChessboardIndex}, firstCandidateChessboardIndex={firstCandidateChessboardIndex}, sessionChessboards={initializer.Session.Chessboards?.Count ?? 0}, gridViews={initializer.GridViews?.Count ?? 0}, level={initializer.LevelConfig?.name}");
            RestorePlayingStateForReload(initializer.Session);
            string json = !string.IsNullOrWhiteSpace(jsonOverride) ? jsonOverride : LoadJsonText();
            GridView targetGridView = null;
            Chessboard targetChessboard = initializer.Session.GetChessboard(targetChessboardIndex);
            targetGridView = FindGridViewForChessboard(initializer, targetChessboard);
            Debug.Log(
                $"[MechanicPreviewBridge] target binding: sessionIndex={targetChessboardIndex}, " +
                $"board={targetChessboard}, viewIndex={FindGridViewIndex(initializer, targetGridView)}, " +
                $"viewBoard={(targetGridView != null ? targetGridView.Chessboard : null)}, " +
                $"sameBoard={targetGridView != null && targetGridView.Chessboard == targetChessboard}");
            if (targetGridView != null)
            {
                // The template board is rendered before this bridge is
                // created. Keep that old board out of the first visible frame
                // while the legacy JSON and overlay are applied.
                targetGridView.gameObject.SetActive(false);
            }

            try
            {
                ApplyJsonToSession(json, initializer.Session, targetChessboardIndex);
                BindEvents(initializer.EventBus);

                if (targetGridView != null && targetGridView.Chessboard == targetChessboard)
                {
                    Debug.Log($"[MechanicPreviewBridge] Updating target GridView for session index={targetChessboardIndex}, gridViewChessboardSize={targetGridView.Chessboard?.Config?.Width}x{targetGridView.Chessboard?.Config?.Height}");
                    // The template view may already have rendered the
                    // LevelConfig board before the legacy JSON is applied. A
                    // dirty-only update can miss a cell when initialization
                    // consumed its flag, so force every CellView through the
                    // new chessboard state before rebinding the overlay.
                    targetGridView.RefreshAll();
                }
                else
                {
                    Debug.LogWarning($"[MechanicPreviewBridge] No GridView is bound to target session chessboard index {targetChessboardIndex}; refusing to refresh a view by list index.");
                }

                // Candidate/source boards are intentionally not populated from
                // the legacy mechanic JSON anymore.  The native LevelConfig
                // queue owns them, but a WebGL/Luna scene can finish the
                // challenge bridge one frame after GameSession's initial view
                // pass.  Reconcile only empty native slots here; this is
                // idempotent and never replaces an authored/current shape.
                EnsureNativeCandidateQueue(initializer);

                RefreshOverlay(initializer);
                hasAppliedConfiguredLevel = Runtime != null;
            }
            finally
            {
                // The special playable board must remain visible even when a
                // WebGL reload entered the bridge with the view already
                // inactive.  Restoring only the previous activeSelf value
                // leaves a blank blue screen after a partial deserialization.
                if (targetGridView != null)
                {
                    targetGridView.gameObject.SetActive(true);
                }

            }
        }

        private void EnsureNativeCandidateQueue(SceneInitializer initializer)
        {
            GameSession session = initializer?.Session;
            if (session?.Chessboards == null)
            {
                return;
            }

            // Initial native shapes were created before the mechanic board was
            // applied. Verify their serialized board state, but do not replace
            // healthy visible candidates based on temporary board availability.
            session.EnsureChallengeQueueShapesArePlaceable();

            for (int slot = 0; slot < 3; slot++)
            {
                int chessboardIndex = firstCandidateChessboardIndex + slot;
                if (chessboardIndex < 0 || chessboardIndex >= session.Chessboards.Count)
                {
                    continue;
                }

                Chessboard board = session.Chessboards[chessboardIndex];
                if (board?.Config == null || !board.Config.AutoRefillWhenEmpty)
                {
                    string boardSize = board == null || board.Config == null
                        ? "null"
                        : board.Config.Width + "x" + board.Config.Height;
                    Debug.LogWarning(
                        $"[ChallengeLevel] native queue slot {slot} is not auto-refillable: " +
                        $"index={chessboardIndex}, board={boardSize}, " +
                        $"autoRefill={board?.Config?.AutoRefillWhenEmpty}");
                    continue;
                }

                if (board.IsEmpty())
                {
                    session.RefillEmptyAutoFillGrid(board, chessboardIndex);
                }

                FindGridViewForChessboard(initializer, board)?.RefreshAll();
                string queueInfo = session.ShapeQueueManager != null
                    ? session.ShapeQueueManager.GetDebugInfo()
                    : "unavailable";
                Debug.Log(
                    $"[ChallengeLevel] native queue slot {slot}: " +
                    $"filled={board.GetFilledCellCount()}, " +
                    $"queue={queueInfo}");
            }
        }

        private static GridView FindGridViewForChessboard(SceneInitializer initializer, Chessboard chessboard)
        {
            if (initializer == null || chessboard == null || initializer.GridViews == null)
            {
                return null;
            }

            for (int i = 0; i < initializer.GridViews.Count; i++)
            {
                GridView view = initializer.GridViews[i];
                if (view != null && view.Chessboard == chessboard)
                {
                    return view;
                }
            }

            return null;
        }

        private static int FindGridViewIndex(SceneInitializer initializer, GridView target)
        {
            if (initializer == null || target == null || initializer.GridViews == null)
            {
                return -1;
            }

            for (int i = 0; i < initializer.GridViews.Count; i++)
            {
                if (initializer.GridViews[i] == target)
                {
                    return i;
                }
            }

            return -1;
        }

        private void RestorePlayingStateForReload(GameSession session)
        {
            if (session == null || session.State == GameState.Playing)
            {
                return;
            }

            Debug.Log($"[MechanicPreviewBridge] Restoring session state from {session.State} to Playing before applying mechanic level.");
            session.SetState(GameState.Playing);
        }

        public void ApplyJsonToSession(string json, GameSession session, int chessboardIndex = 0)
        {
            if (session == null)
            {
                Debug.LogError("[MechanicPreviewBridge] GameSession is null.");
                return;
            }

            if (session.Chessboards == null || chessboardIndex < 0 || chessboardIndex >= session.Chessboards.Count)
            {
                Debug.LogError($"[MechanicPreviewBridge] Chessboard index {chessboardIndex} is invalid.");
                return;
            }

            MechanicLevelConfig mechanicConfig;
            try
            {
                mechanicConfig = MechanicJsonCodec.FromJson(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MechanicPreviewBridge] Mechanic JSON parse failed; no level was applied. {ex.Message}");
                return;
            }
            Debug.Log($"[MechanicPreviewBridge] Loaded mechanic JSON. length={json?.Length ?? 0}, version={mechanicConfig.version}, boardRows={mechanicConfig.board?.Count ?? 0}, queueCount={mechanicConfig.blockQueue?.Count ?? 0}, curtains={mechanicConfig.curtains?.Count ?? 0}");
            var errors = MechanicValidator.Validate(mechanicConfig);
            foreach (string error in errors)
            {
                Debug.LogError("[MechanicPreviewBridge] " + error);
            }

            if (errors.Count > 0)
            {
                Debug.LogError("[MechanicPreviewBridge] Mechanic JSON rejected; no partial level was applied.");
                return;
            }

            // Keep this check immediately before mutating the session so a
            // malformed target list is visible in the same log batch as the
            // JSON that produced it. It deliberately remains diagnostic-only:
            // the middle-platform protocol may add an explicit spawn section
            // later, and the bridge must not invent one here.
            LogUnrepresentedCollectionTargets(mechanicConfig);
            ResetTransientStateForLevelApply();

            Chessboard chessboard = session.Chessboards[chessboardIndex];
            Debug.Log($"[MechanicPreviewBridge] Target chessboard index={chessboardIndex}, size={chessboard.Config.Width}x{chessboard.Config.Height}, beforeFilled={chessboard.GetFilledCellCount()}");
            nextCurtainCollectionClickTime.Clear();
            Runtime = MechanicProjectAdapter.ApplyLevelToExistingChessboard(
                mechanicConfig,
                session.LevelConfig,
                chessboard,
                visualRegistry,
                clearBoardBeforeApply);
            // The replacement level has populated the reused chessboard. Its
            // new occupancy now supersedes all scatter flights from the old level.
            ReleaseAllBlockGroupScatterReservations();
            SyncStepCount(mechanicConfig.stepCount, session);
            SyncCollectionGoals(mechanicConfig, session);
            Debug.Log($"[MechanicPreviewBridge] Target chessboard index={chessboardIndex}, afterFilled={chessboard.GetFilledCellCount()}, runtimeCreated={Runtime != null}");
        }

        /// <summary>
        /// Reports target types that are not represented by any board/curtain entry.
        /// The original mechanic runtime only creates special targets from explicit
        /// board entities (for example TargetBox items come from a type 6 TargetBox),
        /// so this diagnostic prevents an impossible target list from looking like an
        /// asset-loading failure. It intentionally does not reject the JSON: a future
        /// middle-platform protocol may define a separate spawn rule.
        /// </summary>
        private void LogUnrepresentedCollectionTargets(MechanicLevelConfig mechanicConfig)
        {
            if (mechanicConfig?.target?.values == null || mechanicConfig.target.values.Count < 3)
            {
                return;
            }

            var representedTypes = new HashSet<int>();
            if (mechanicConfig.board != null)
            {
                foreach (List<List<int>> row in mechanicConfig.board)
                {
                    if (row == null)
                    {
                        continue;
                    }

                    foreach (List<int> cell in row)
                    {
                        if (cell == null || cell.Count < 2)
                        {
                            continue;
                        }

                        representedTypes.Add(cell[0]);
                        if (cell.Count >= 4)
                        {
                            representedTypes.Add(cell[2]);
                        }
                    }
                }
            }

            if (mechanicConfig.curtains != null)
            {
                foreach (MechanicCurtainConfig curtain in mechanicConfig.curtains)
                {
                    if (curtain != null)
                    {
                        representedTypes.Add(curtain.type);
                    }
                }
            }

            var missing = new List<string>();
            for (int i = 0; i + 2 < mechanicConfig.target.values.Count; i += 3)
            {
                int type = mechanicConfig.target.values[i];
                int variant = mechanicConfig.target.values[i + 1];
                int count = mechanicConfig.target.values[i + 2];
                if (!representedTypes.Contains(type))
                {
                    missing.Add($"{type}_{variant} x{count}");
                }
            }

            if (missing.Count > 0)
            {
                Debug.LogWarning(
                    "[MechanicPreviewBridge] Collection targets have no explicit board/curtain entity: "
                    + string.Join(", ", missing)
                    + ". Under the original runtime these targets cannot be collected unless the protocol supplies a spawn rule.");
            }
        }

        private void SyncStepCount(int stepCount, GameSession session)
        {
            if (!syncStepCountToRemainingMoves || session == null)
            {
                return;
            }

            // 1014 使用模板内置的 StepCountDisplay，它读取
            // GameSession.LevelConfig.StepLimit 并监听 StepCountChangedEvent。
            // 这里同步的是关卡 JSON 总步数；试玩提前跳尾卡使用独立的
            // EarlyEndStepLimit，不能覆盖或替代总步数。
            int effectiveStepCount = Mathf.Max(0, stepCount);
            if (session.LevelConfig != null)
            {
                session.LevelConfig.EnableStepLimit = effectiveStepCount > 0;
                session.LevelConfig.StepLimit = effectiveStepCount;
                SceneInitializer.Instance?.EventBus?.Publish(new StepCountChangedEvent(
                    session.CurrentSteps,
                    effectiveStepCount));
            }

            var remainingMovesController = FindObjectOfType<RemainingMovesController>();
            if (remainingMovesController == null)
            {
                Debug.Log("[MechanicPreviewBridge] StepCountDisplay/GameSession stepCount synced; RemainingMovesController is not present in this scene.");
                return;
            }

            remainingMovesController.SetInitialMoves(effectiveStepCount);
            Debug.Log($"[MechanicPreviewBridge] Synced effective stepCount={effectiveStepCount} (json={stepCount}) to RemainingMovesController.");
        }

        private void SyncCollectionGoals(MechanicLevelConfig mechanicConfig, GameSession session)
        {
            if (!syncTargetsToCollectionGoals)
            {
                // Legacy special levels have no second, serialized goal source:
                // their JSON target is the authoritative target definition.
                // Keep the field for backwards-compatible scene data, but do
                // not allow it to disable the only runtime collection chain.
                Debug.LogWarning("[MechanicPreviewBridge] syncTargetsToCollectionGoals is disabled; forcing JSON targets for the legacy special level.");
            }

            if (mechanicConfig?.target?.values == null)
            {
                Debug.LogWarning("[MechanicPreviewBridge] Mechanic target values is null; collection goals were not synced.");
                return;
            }

            CollectionGoal[] goals = BuildCollectionGoals(mechanicConfig.target, session.LevelConfig);
            session.SetExternalCollectionGoals(goals);

            IEventBus bus = SceneInitializer.Instance?.EventBus;

            var displays = FindObjectsOfType<CollectionGoalDisplay>();
            foreach (var display in displays)
            {
                display.Initialize(bus, session.LevelConfig, session.LevelConfig.BlockTypeCollection);
            }

            FeedbackDispatcher.Instance?.RefreshCollectionTargets();

            Debug.Log($"[MechanicPreviewBridge] Synced {goals.Length} JSON targets to CollectionGoals, refreshed {displays.Length} CollectionGoalDisplay component(s), and refreshed FeedbackDispatcher targets.");
        }

        private CollectionGoal[] BuildCollectionGoals(MechanicTargetConfig target, LevelConfig levelConfig)
        {
            var goals = new List<CollectionGoal>();
            List<int> values = target.values;
            for (int i = 0; i + 2 < values.Count; i += 3)
            {
                int type = values[i];
                int variant = values[i + 1];
                int count = values[i + 2];
                MechanicTargetBinding binding = FindTargetBinding(type, variant);
                string blockTypeId = ResolveTargetBlockTypeId(levelConfig, type, variant, binding);

                goals.Add(new CollectionGoal
                {
                    BlockTypeId = blockTypeId,
                    RequiredCount = Mathf.Max(1, count),
                    GoalIconSprite = ResolveGoalIcon(levelConfig, blockTypeId, binding, type, variant),
                    FlyIconSprite = ResolveFlyIcon(levelConfig, blockTypeId, binding, type, variant)
                });

                Debug.Log($"[MechanicPreviewBridge] Target ({type},{variant},{count}) -> CollectionGoal BlockTypeId={blockTypeId}");
            }

            return goals.ToArray();
        }

        private MechanicTargetBinding FindTargetBinding(int type, int variant)
        {
            if (targetBindings == null)
            {
                return null;
            }

            foreach (var binding in targetBindings)
            {
                if (binding != null && binding.Matches(type, variant))
                {
                    return binding;
                }
            }

            return null;
        }

        private string ResolveTargetBlockTypeId(LevelConfig levelConfig, int type, int variant, MechanicTargetBinding binding)
        {
            int targetVariant = NormalizeCollectionTargetVariant(type, variant);
            if (targetVariant != variant)
            {
                binding = FindTargetBinding(type, targetVariant) ?? binding;
            }

            string registryBlockTypeId = MechanicVisualResolver.GetBlockTypeId(visualRegistry, type, targetVariant);
            if (!string.IsNullOrEmpty(registryBlockTypeId))
            {
                return registryBlockTypeId;
            }

            if (binding != null && !string.IsNullOrEmpty(binding.blockTypeId))
            {
                return binding.blockTypeId;
            }

            if (type != MechanicBlockTypes.Normal)
            {
                string mechanicTypeId = $"{type}_{targetVariant}";
                BlockTypeCollection collection = levelConfig?.BlockTypeCollection;
                BlockTypeData exactType = collection?.GetType(mechanicTypeId)
                    ?? collection?.GetType(type.ToString())
                    ?? collection?.GetType(MechanicBlockDefs.Get(type, targetVariant).name.Replace(" ", string.Empty));

                return !string.IsNullOrEmpty(exactType?.TypeId) ? exactType.TypeId : mechanicTypeId;
            }

            BlockTypeData blockType = MechanicProjectBlockMapper.ResolveProjectBlockType(levelConfig, type, targetVariant);
            if (blockType != null && !string.IsNullOrEmpty(blockType.TypeId))
            {
                return blockType.TypeId;
            }

            return $"{type}_{targetVariant}";
        }

        private static int NormalizeCollectionTargetVariant(int type, int variant)
        {
            // Match the original client: an already-hatched one-cell cat
            // (BirdNest 9_5) is collected into the BirdNest 9_1 goal.
            return type == MechanicBlockTypes.BirdNest ? 1 : variant;
        }

        private Sprite ResolveGoalIcon(LevelConfig levelConfig, string blockTypeId, MechanicTargetBinding binding, int type, int variant)
        {
            Sprite registrySprite = MechanicVisualResolver.GetSprite(
                visualRegistry,
                MechanicBlockDefs.CreateRuntimeBlock(type, variant),
                MechanicVisualPurpose.Goal);
            if (registrySprite != null)
            {
                return registrySprite;
            }

            if (binding?.goalIconSprite != null)
            {
                return binding.goalIconSprite;
            }

            return levelConfig?.BlockTypeCollection?.GetType(blockTypeId)?.Sprite
                ?? ResolveMechanicIconSprite(blockTypeId);
        }

        private Sprite ResolveFlyIcon(LevelConfig levelConfig, string blockTypeId, MechanicTargetBinding binding, int type, int variant)
        {
            Sprite registrySprite = MechanicVisualResolver.GetSprite(
                visualRegistry,
                MechanicBlockDefs.CreateRuntimeBlock(type, variant),
                MechanicVisualPurpose.Fly);
            if (registrySprite != null)
            {
                return registrySprite;
            }

            if (binding?.flyIconSprite != null)
            {
                return binding.flyIconSprite;
            }

            return binding?.goalIconSprite
                ?? levelConfig?.BlockTypeCollection?.GetType(blockTypeId)?.Sprite
                ?? ResolveMechanicIconSprite(blockTypeId);
        }

        private Sprite ResolveMechanicIconSprite(string blockTypeId)
        {
            if (!TryParseMechanicBlockTypeId(blockTypeId, out int type, out int variant))
            {
                return null;
            }

            string spriteKey = MechanicBlockDefs.Get(type, variant).spriteKey;
            return string.IsNullOrEmpty(spriteKey) ? null : Resources.Load<Sprite>(spriteKey);
        }

        /// <summary>
        /// Candidate shapes are provided by the native LevelConfig queue. This
        /// bridge deliberately does not expose the legacy mechanic JSON queue.
        /// </summary>
        public bool TryGetCandidateShapeForBoard(Chessboard sourceChessboard, out Shape shape)
        {
            shape = null;
            // Do not resurrect the removed legacy JSON queue through the tutorial
            // hand.  The native candidate board is the single source of truth.
            return false;
        }

        private void RefreshOverlay(SceneInitializer initializer)
        {
            if (!showOverlayView || Runtime == null || initializer?.GridViews == null || initializer?.Session?.Chessboards == null || targetChessboardIndex < 0 || targetChessboardIndex >= initializer.Session.Chessboards.Count)
            {
                return;
            }

            GridView gridView = FindGridViewForChessboard(
                initializer,
                initializer.Session.Chessboards[targetChessboardIndex]);
            if (gridView == null)
            {
                Debug.LogWarning($"[MechanicPreviewBridge] Overlay refresh skipped: no GridView is bound to session chessboard index {targetChessboardIndex}.");
                return;
            }

            if (overlayView == null)
            {
                var overlayObj = new GameObject("MechanicOverlayView");
                overlayObj.transform.SetParent(gridView.transform, false);
                overlayView = overlayObj.AddComponent<MechanicOverlayView>();
            }

            overlayView.Bind(gridView, Runtime, visualRegistry);
            BindClickInput(gridView);
        }

        private void BindClickInput(GridView gridView)
        {
            if (gridView == null)
            {
                return;
            }

            if (clickInputRouter == null)
            {
                clickInputRouter = overlayView.GetComponent<MechanicClickInputRouter>();
                if (clickInputRouter == null)
                {
                    clickInputRouter = overlayView.gameObject.AddComponent<MechanicClickInputRouter>();
                }
            }

            clickInputRouter.Bind(gridView, HandleMechanicCellClick);
        }

        private void HandleMechanicCellClick(Vector2Int gridPosition)
        {
            if (Runtime == null || overlayView == null)
            {
                return;
            }

            if (Runtime.IsInside(gridPosition.x, gridPosition.y))
            {
                var cell = Runtime.cells[gridPosition.x, gridPosition.y];
                if (cell != null && cell.HasCrystalPath && cell.baseBlock != null && MechanicBlockTypes.IsCrystal(cell.baseBlock.type))
                {
                    return;
                }
            }

            if (!Runtime.TryCreateClickAnimationRequest(gridPosition.x, gridPosition.y, out var request))
            {
                return;
            }

            overlayView.PlayAnimationRequest(request);
        }

        private void BindEvents(IEventBus nextEventBus)
        {
            if (eventBus == nextEventBus)
            {
                return;
            }

            UnbindEvents();
            eventBus = nextEventBus;
            if (eventBus == null)
            {
                return;
            }

            eventBus.Subscribe<ShapePickedUpEvent>(OnShapePickedUp);
            eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
            eventBus.Subscribe<MatchFoundEvent>(OnMatchFound);
            eventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyed);
            eventBus.Subscribe<BlockClearVisualReachedEvent>(OnBlockClearVisualReached);
            eventBus.Subscribe<LinesClearedEvent>(OnLinesCleared);
            eventBus.Subscribe<LineClearPreviewEvent>(OnLineClearPreview);
            eventBus.Subscribe<CollectionProgressChangedEvent>(OnCollectionProgressChanged);
        }

        private void UnbindEvents()
        {
            if (eventBus == null)
            {
                return;
            }

            eventBus.Unsubscribe<ShapePickedUpEvent>(OnShapePickedUp);
            eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
            eventBus.Unsubscribe<MatchFoundEvent>(OnMatchFound);
            eventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyed);
            eventBus.Unsubscribe<BlockClearVisualReachedEvent>(OnBlockClearVisualReached);
            eventBus.Unsubscribe<LinesClearedEvent>(OnLinesCleared);
            eventBus.Unsubscribe<LineClearPreviewEvent>(OnLineClearPreview);
            eventBus.Unsubscribe<CollectionProgressChangedEvent>(OnCollectionProgressChanged);
            eventBus = null;
            pendingClearedRows.Clear();
            pendingClearedColumns.Clear();
            processedCupHolderRows.Clear();
            processedCupHolderColumns.Clear();
            processedCrystalHits.Clear();
            processedPipeHits.Clear();
            lastPlacedCells.Clear();
            ResetMailBoxBatchState();
        }

        private void OnShapePickedUp(ShapePickedUpEvent evt)
        {
            pendingPickedCandidateSlot = -1;
            var initializer = SceneInitializer.Instance;
            if (evt == null || evt.SourceChessboard == null || initializer?.Session?.Chessboards == null)
            {
                return;
            }

            for (int slot = 0; slot < 3; slot++)
            {
                int chessboardIndex = firstCandidateChessboardIndex + slot;
                if (chessboardIndex >= 0 && chessboardIndex < initializer.Session.Chessboards.Count && initializer.Session.Chessboards[chessboardIndex] == evt.SourceChessboard)
                {
                    pendingPickedCandidateSlot = slot;
                    return;
                }
            }
        }

        private void OnShapePlaced(ShapePlacedEvent evt)
        {
            var initializer = SceneInitializer.Instance;
            bool placedOnTarget = IsTargetChessboard(evt?.TargetChessboard, initializer);
            if (placedOnTarget)
            {
                CaptureLastPlacedCells(evt.Shape, evt.Position);
            }

            if (pendingPickedCandidateSlot >= 0 && placedOnTarget)
            {
                Runtime?.ApplyPlacedShapeFootprint(evt.Shape, evt.Position);
            }

            pendingPickedCandidateSlot = -1;
            if (placedOnTarget)
            {
                overlayView?.ClearPreviewTipAnimations();
                mechanicStepCounter++;
                CaptureBlockedJewelryBoxesForCurrentStep();
                SchedulePostClearMechanicUpdate();
                RefreshOverlay(initializer);
            }
        }

        private void OnMatchFound(MatchFoundEvent evt)
        {
            if (evt?.Match == null || Runtime == null)
            {
                return;
            }

            var initializer = SceneInitializer.Instance;
            if (initializer?.Session?.Chessboards == null || targetChessboardIndex < 0 || targetChessboardIndex >= initializer.Session.Chessboards.Count)
            {
                return;
            }

            if (evt.Chessboard != initializer.Session.Chessboards[targetChessboardIndex])
            {
                return;
            }

            string matchType = evt.Match.MatchType;
            if (string.IsNullOrEmpty(matchType))
            {
                return;
            }

            if (matchType.StartsWith("Row_") && int.TryParse(matchType.Substring(4), out int row))
            {
                pendingClearedRows.Add(row);
            }
            else if (matchType.StartsWith("Column_") && int.TryParse(matchType.Substring(7), out int column))
            {
                pendingClearedColumns.Add(column);
            }
        }

        private void OnBlockDestroyed(BlockDestroyedEvent evt)
        {
            if (evt == null || Runtime == null)
            {
                return;
            }

            var initializer = SceneInitializer.Instance;
            if (initializer?.Session?.Chessboards == null || targetChessboardIndex < 0 || targetChessboardIndex >= initializer.Session.Chessboards.Count)
            {
                return;
            }

            if (evt.Chessboard != initializer.Session.Chessboards[targetChessboardIndex])
            {
                return;
            }

            Vector2Int pos = evt.Position;
            if (!Runtime.IsInside(pos.x, pos.y))
            {
                return;
            }

            var cell = Runtime.cells[pos.x, pos.y];
            if (cell == null || (cell.baseBlock == null && !cell.HasMultiCell))
            {
                return;
            }

            // A curtain consumes the native clear before this event is normally
            // published. Keep the base protected if another clear path publishes
            // the event while the curtain is still present.
            if (cell.HasCurtain)
            {
                return;
            }

            if (cell.HasOverlay)
            {
                MechanicBlock overlayBlock = cell.overlayBlock;
                MechanicBlock originalOverlay = new MechanicBlock
                {
                    type = overlayBlock.type,
                    variant = overlayBlock.variant,
                    hp = overlayBlock.hp,
                    state = overlayBlock.state,
                    visualVariant = overlayBlock.visualVariant,
                    color = overlayBlock.color,
                    direction = overlayBlock.direction,
                    isOverlay = overlayBlock.isOverlay,
                    projectBlockTypeId = overlayBlock.projectBlockTypeId
                };

                MechanicResolver.TriggerOverlay(new MechanicTriggerContext
                {
                    board = Runtime,
                    cell = cell,
                    block = overlayBlock,
                    isOverlay = true
                });

                RecordJewelryBoxOverlayRemovalForCurrentStep(pos, cell);

                SchedulePostClearMechanicUpdate();
                return;
            }

            if (Runtime.IsBaseInteractionBlocked(pos.x, pos.y))
            {
                return;
            }

            MechanicBlock mechanicBlock = cell.baseBlock ?? Runtime.GetMultiCellOwnerAt(pos.x, pos.y)?.block;
            if (mechanicBlock == null)
            {
                return;
            }

            if (TryConsumeCrystalOncePerClear(evt.Chessboard, pos, initializer))
            {
                SchedulePostClearMechanicUpdate();
                return;
            }

            // A crystal base without a successfully built path (for example an
            // authored single-cell crystal or a path whose extension direction
            // is incomplete) still follows the client's base-collect rule.  In
            // that case the path consumer above has nothing to intercept, so
            // collect the base here instead of letting the native clear silently
            // remove it without updating Goals.
            if (MechanicBlockTypes.IsCrystal(mechanicBlock.type) && !cell.HasCrystalPath)
            {
                Runtime.RemoveBase(pos.x, pos.y);
                MechanicBlock crystalTarget = mechanicBlock.Clone();
                crystalTarget.variant = 1;
                crystalTarget.visualVariant = 1;
                CollectMechanicTargetWithoutFly(
                    crystalTarget,
                    initializer?.LevelConfig,
                    initializer?.Session,
                    refreshDisplayImmediately: true);
                SchedulePostClearMechanicUpdate();
                return;
            }

            if (TryConsumePipeOncePerClear(evt.Chessboard, pos, initializer))
            {
                SchedulePostClearMechanicUpdate();
                return;
            }

            bool rowCleared = pendingClearedRows.Contains(pos.y);
            bool columnCleared = pendingClearedColumns.Contains(pos.x);
            bool wasClosedMailBox = mechanicBlock.type == MechanicBlockTypes.MailBox && mechanicBlock.visualVariant == 2;
            bool wasLockedJewelryBox = mechanicBlock.type == MechanicBlockTypes.JewelryBox && mechanicBlock.variant == 2;
            bool handledByMechanic = Runtime.TriggerBaseFromLineClearEvent(pos.x, pos.y, rowCleared, columnCleared);
            if (handledByMechanic && wasLockedJewelryBox)
            {
                AddJewelryBoxToggleExclusionForCurrentStep(pos);
                pendingJewelryBoxUnlockAfterHit.Add(pos);
            }

            if (handledByMechanic && mechanicBlock.type == MechanicBlockTypes.MailBox)
            {
                if (!wasClosedMailBox)
                {
                    QueueMailBoxAnimationAndCollectionFly(evt.Chessboard, pos, mechanicBlock, initializer.LevelConfig, initializer.Session);
                }
            }
            else if (handledByMechanic && mechanicBlock.type == MechanicBlockTypes.FruitBasket && !cell.HasBase)
            {
                CollectMechanicTargetWithoutFly(
                    mechanicBlock,
                    initializer.LevelConfig,
                    initializer.Session,
                    refreshDisplayImmediately: true);
            }
            else if (handledByMechanic && mechanicBlock.type == MechanicBlockTypes.JewelryBox && !cell.HasBase)
            {
                QueueMechanicCollectionFlyAfterDie(evt.Chessboard, pos, mechanicBlock, initializer.LevelConfig, initializer.Session);
            }
            else if (handledByMechanic && mechanicBlock.type == MechanicBlockTypes.Rabbit && !cell.HasBase)
            {
                QueueMechanicCollectionFlyAfterDie(evt.Chessboard, pos, mechanicBlock, initializer.LevelConfig, initializer.Session);
            }
            else if (handledByMechanic && mechanicBlock.type == MechanicBlockTypes.BirdNest && mechanicBlock.hp <= 0 && !cell.HasBase)
            {
                QueueMechanicCollectionFlyAfterDie(evt.Chessboard, pos, mechanicBlock, initializer.LevelConfig, initializer.Session);
            }
            else if (handledByMechanic && MechanicBlockTypes.IsCrystal(mechanicBlock.type) && !cell.HasBase)
            {
                if (mechanicBlock.variant >= 1 && mechanicBlock.variant <= 4)
                {
                    MechanicBlock crystalTarget = mechanicBlock.Clone();
                    crystalTarget.variant = 1;
                    crystalTarget.visualVariant = 1;
                    CollectMechanicTargetWithoutFly(
                        crystalTarget,
                        initializer.LevelConfig,
                        initializer.Session,
                        refreshDisplayImmediately: true);
                }
            }
            else if (handledByMechanic && mechanicBlock.type == MechanicBlockTypes.Gem)
            {
                // Queue gems are mirrored into Runtime as type 2_n. Reuse the
                // existing mechanic collection path so the matching 2_n goal,
                // goal counter and fly feedback are updated together.
                CollectAndPlayMechanicCollectionFly(
                    evt.Chessboard,
                    pos,
                    mechanicBlock,
                    initializer.LevelConfig,
                    initializer.Session);
            }

            if (!handledByMechanic)
            {
                Runtime.RemoveBase(pos.x, pos.y);
            }

            SchedulePostClearMechanicUpdate();
        }

        private void RecordJewelryBoxOverlayRemovalForCurrentStep(Vector2Int position, MechanicCell cell)
        {
            if (cell == null
                || cell.HasOverlay
                || cell.baseBlock?.type != MechanicBlockTypes.JewelryBox)
            {
                return;
            }

            AddJewelryBoxToggleExclusionForCurrentStep(position);
        }

        private void AddJewelryBoxToggleExclusionForCurrentStep(Vector2Int position)
        {
            if (!jewelryBoxToggleExclusionsByStep.TryGetValue(mechanicStepCounter, out HashSet<Vector2Int> exclusions))
            {
                exclusions = new HashSet<Vector2Int>();
                jewelryBoxToggleExclusionsByStep[mechanicStepCounter] = exclusions;
            }

            exclusions.Add(position);
        }

        private void CaptureBlockedJewelryBoxesForCurrentStep()
        {
            if (Runtime?.cells == null)
            {
                return;
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    MechanicCell cell = Runtime.cells[x, y];
                    if (cell?.baseBlock?.type == MechanicBlockTypes.JewelryBox
                        && Runtime.IsBaseInteractionBlocked(x, y))
                    {
                        AddJewelryBoxToggleExclusionForCurrentStep(new Vector2Int(x, y));
                    }
                }
            }
        }

        private void OnBlockClearVisualReached(BlockClearVisualReachedEvent evt)
        {
            if (evt == null || Runtime == null || evt.SnapshotClaimed)
            {
                return;
            }

            var initializer = SceneInitializer.Instance;
            if (!IsTargetChessboard(evt.Chessboard, initializer)
                || !Runtime.IsInside(evt.Position.x, evt.Position.y))
            {
                return;
            }

            // Claiming the snapshot transfers visual ownership from the sequential clear
            // animation to the curtain fly at the exact frame the clear wave reaches it.
            evt.SnapshotClaimed = TryPlayCurtainGetForClearedBlock(
                evt.Block,
                evt.Position,
                initializer);
        }

        private bool TryConsumeMechanicBeforeNativeClear(Chessboard chessboard, Vector2Int pos, Block block)
        {
            if (Runtime == null)
            {
                return false;
            }

            var initializer = SceneInitializer.Instance;
            if (!IsTargetChessboard(chessboard, initializer))
            {
                return false;
            }

            if (!Runtime.IsInside(pos.x, pos.y))
            {
                return false;
            }

            var cell = Runtime.cells[pos.x, pos.y];
            if (cell == null)
            {
                return false;
            }

            if (TryConsumeCurtainBeforeNativeClear(pos, block))
            {
                SchedulePostClearMechanicUpdate();
                return true;
            }

            if (cell.HasOverlay)
            {
                MechanicBlock overlayBlock = cell.overlayBlock;
                MechanicBlock originalOverlay = CloneMechanicBlock(overlayBlock);
                bool stopBase = MechanicResolver.TriggerOverlay(new MechanicTriggerContext
                {
                    board = Runtime,
                    cell = cell,
                    block = overlayBlock,
                    isOverlay = true
                });

                RecordJewelryBoxOverlayRemovalForCurrentStep(pos, cell);

                if (!stopBase)
                {
                    return false;
                }

                SchedulePostClearMechanicUpdate();
                return true;
            }

            if (Runtime.IsBaseInteractionBlocked(pos.x, pos.y))
            {
                return true;
            }

            if (TryConsumeCupHolderBeforeNativeClear(chessboard, pos, initializer))
            {
                SchedulePostClearMechanicUpdate();
                return true;
            }

            if (TryConsumeCrystalOncePerClear(chessboard, pos, initializer))
            {
                SchedulePostClearMechanicUpdate();
                return true;
            }

            if (TryConsumePipeOncePerClear(chessboard, pos, initializer))
            {
                SchedulePostClearMechanicUpdate();
                return true;
            }

            // A damaged wooden crate remains occupied until its last hit. Handle
            // surviving hits before MatchExecutor clears the native cell; waiting
            // for the animation worker to rebuild the board leaves a temporarily
            // empty cell that can make a subsequent placement miss a full line.
            if (cell.baseBlock != null
                && cell.baseBlock.type == MechanicBlockTypes.FruitBasket
                && cell.baseBlock.hp > 1)
            {
                bool rowCleared = pendingClearedRows.Contains(pos.y);
                bool columnCleared = pendingClearedColumns.Contains(pos.x);
                if (Runtime.TriggerBaseFromLineClearEvent(pos.x, pos.y, rowCleared, columnCleared))
                {
                    SchedulePostClearMechanicUpdate();
                    return true;
                }
            }

            if (!Runtime.TryConsumeMultiCellClear(pos.x, pos.y, out MechanicMultiCellClearResult result))
            {
                return false;
            }

            if (result.collectedBlock != null)
            {
                if (result.collectedBlock.type == MechanicBlockTypes.GiftBox)
                {
                    QueueMechanicCollectionFlyAfterDie(
                        chessboard,
                        result.collectionPosition,
                        result.collectedBlock,
                        initializer?.LevelConfig,
                        initializer?.Session);
                }
                else
                {
                    CollectAndPlayMechanicCollectionFly(
                        chessboard,
                        result.collectionPosition,
                        result.collectedBlock,
                        initializer?.LevelConfig,
                        initializer?.Session);
                }
            }

            SchedulePostClearMechanicUpdate();
            return true;
        }

        private bool TryConsumeCurtainBeforeNativeClear(Vector2Int pos, Block block)
        {
            if (Runtime == null || !Runtime.IsInside(pos.x, pos.y))
            {
                return false;
            }

            var cell = Runtime.cells[pos.x, pos.y];
            if (cell == null || !cell.HasCurtain)
            {
                return false;
            }

            int color = ResolveBlockColorVariant(block);
            bool damaged = Runtime.DamageCurtainAt(pos.x, pos.y, color, 1);
            if (damaged)
            {
                overlayView?.RefreshCurtainCount(cell.curtainOwnerId);
            }

            return damaged;
        }

        private bool TryPlayCurtainGetForClearedBlock(Block block, Vector2Int sourcePosition, SceneInitializer initializer)
        {
            int color = ResolveBlockColorVariant(block);
            if (Runtime == null || color <= 0)
            {
                return false;
            }

            MechanicCurtainRuntimeEntity target = null;
            foreach (var curtainCandidate in Runtime.CurtainEntities)
            {
                if (curtainCandidate != null && !curtainCandidate.isDying && curtainCandidate.color == color)
                {
                    // A clear of one normal colour belongs to one curtain
                    // target.  Multiple curtains may share a colour in an
                    // authored test level, but the client does not fan one
                    // collected block out to every same-colour curtain. Keep
                    // the first authored/entity id as the deterministic owner.
                    if (target == null || curtainCandidate.id < target.id)
                    {
                        target = curtainCandidate;
                    }
                }
            }

            if (target == null)
            {
                return false;
            }

            GridView gridView = GetTargetGridView(initializer);
            HideCollectedSourceBlock(gridView, sourcePosition);
            if (overlayView == null || gridView == null)
            {
                DamageCurtainByOwnerAndRefresh(target.id, color);

                PlayPendingMechanicAnimations(gridView);
                return true;
            }

            int ownerId = target.id;
            bool started = overlayView.PlayCurtainGetFly(
                sourcePosition,
                target,
                color,
                () => PlayCurtainCollectionClickIfReady(ownerId),
                () =>
                {
                    DamageCurtainByOwnerAndRefresh(ownerId, color);
                    PlayPendingMechanicAnimations(gridView);
                });

            if (!started)
            {
                DamageCurtainByOwnerAndRefresh(ownerId, color);
                PlayPendingMechanicAnimations(gridView);
            }

            return true;
        }

        private bool DamageCurtainByOwnerAndRefresh(int ownerId, int color)
        {
            bool damaged = Runtime != null
                && Runtime.DamageCurtainByOwner(ownerId, color, 1);
            if (damaged)
            {
                overlayView?.RefreshCurtainCount(ownerId);
            }

            return damaged;
        }

        private void HideCollectedSourceBlock(GridView gridView, Vector2Int sourcePosition)
        {
            gridView?.GetCellView(sourcePosition)?.SetBlockVisualVisible(false);
        }

        private void PlayCurtainCollectionClickIfReady(int ownerId)
        {
            if (Runtime == null || overlayView == null || ownerId <= 0)
            {
                return;
            }

            MechanicCurtainRuntimeEntity curtain = null;
            foreach (var curtainCandidate in Runtime.CurtainEntities)
            {
                if (curtainCandidate != null && curtainCandidate.id == ownerId)
                {
                    curtain = curtainCandidate;
                    break;
                }
            }

            // The death animation is the feedback for the final collected block and must
            // not be interrupted by a click animation.
            nextCurtainCollectionClickTime.TryGetValue(ownerId, out float nextClickTime);
            if (curtain == null || curtain.isDying || Time.unscaledTime < nextClickTime)
            {
                return;
            }

            if (!Runtime.TryCreateClickAnimationRequest(curtain.anchorX, curtain.anchorY, out var request))
            {
                return;
            }

            nextCurtainCollectionClickTime[ownerId] = Time.unscaledTime + CurtainCollectionClickCooldown;
            overlayView.PlayAnimationRequest(request);
        }

        private int ResolveBlockColorVariant(Block block)
        {
            string typeId = block.IsValid && block.Type != null ? block.Type.TypeId : null;
            if (TryResolveNormalVariantFromRegistry(typeId, out int registryVariant))
            {
                return EditorNormalVariantToCurtainColor(registryVariant);
            }

            if (TryParseNormalVariant(typeId, out int parsedVariant))
            {
                return parsedVariant;
            }

            return 0;
        }

        private static int EditorNormalVariantToCurtainColor(int normalVariant)
        {
            // MoreBlockPuzzleEditor normal variants:
            // 1 yellow, 2 green, 3 purple, 4 cyan, 5 blue, 6 orange, 7 red.
            // Curtain skins/config colors:
            // 1 red, 2 yellow, 3 blue, 4 green, 5 orange, 6 purple, 7 cyan.
            switch (normalVariant)
            {
                case 1: return 2;
                case 2: return 4;
                case 3: return 6;
                case 4: return 7;
                case 5: return 3;
                case 6: return 5;
                case 7: return 1;
                default: return 0;
            }
        }

        private bool TryResolveNormalVariantFromRegistry(string typeId, out int variant)
        {
            if (!string.IsNullOrEmpty(typeId) && visualRegistry != null && visualRegistry.bindings != null)
            {
                foreach (var binding in visualRegistry.bindings)
                {
                    if (binding != null
                        && binding.type == MechanicBlockTypes.Normal
                        && string.Equals(binding.blockTypeId, typeId, StringComparison.OrdinalIgnoreCase))
                    {
                        variant = binding.variant;
                        return true;
                    }
                }
            }

            variant = 0;
            return false;
        }

        private static bool TryParseNormalVariant(string typeId, out int variant)
        {
            variant = 0;
            if (string.IsNullOrEmpty(typeId))
            {
                return false;
            }

            if (int.TryParse(typeId, out int numericVariant) && numericVariant >= 1 && numericVariant <= 8)
            {
                // Legacy/native numeric ids use the curtain color order directly.
                variant = numericVariant;
                return true;
            }

            // Editor mechanic ids use its palette order and need conversion.
            if (TryParsePrefixedNormalVariant(typeId, "1_", out int editorVariant))
            {
                variant = EditorNormalVariantToCurtainColor(editorVariant);
                return true;
            }

            // Native block ids already use red/yellow/blue/green/orange/purple/cyan.
            if (TryParsePrefixedNormalVariant(typeId, "normal_", out variant)
                || TryParsePrefixedNormalVariant(typeId, "block_", out variant))
            {
                return true;
            }

            switch (typeId.ToLowerInvariant())
            {
                case "red":
                    variant = 1;
                    return true;
                case "yellow":
                    variant = 2;
                    return true;
                case "blue":
                    variant = 3;
                    return true;
                case "green":
                    variant = 4;
                    return true;
                case "orange":
                    variant = 5;
                    return true;
                case "purpel":
                case "purple":
                    variant = 6;
                    return true;
                case "skyblue":
                    variant = 7;
                    return true;
                default:
                    return false;
            }
        }

        private void OnLineClearPreview(LineClearPreviewEvent evt)
        {
            var initializer = SceneInitializer.Instance;
            if (evt == null || !IsTargetChessboard(evt.Chessboard, initializer))
            {
                overlayView?.ClearPreviewTipAnimations();
                return;
            }

            overlayView?.PlayPreviewTipAnimations(evt.PreviewRows, evt.PreviewColumns);
        }

        private static bool TryParsePrefixedNormalVariant(string typeId, string prefix, out int variant)
        {
            variant = 0;
            if (!typeId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string suffix = typeId.Substring(prefix.Length);
            if (int.TryParse(suffix, out int parsedVariant) && parsedVariant >= 1 && parsedVariant <= 8)
            {
                variant = parsedVariant;
                return true;
            }

            return false;
        }

        private bool TryConsumePipeOncePerClear(Chessboard chessboard, Vector2Int pos, SceneInitializer initializer)
        {
            if (Runtime == null || !Runtime.IsInside(pos.x, pos.y))
            {
                return false;
            }

            var cell = Runtime.cells[pos.x, pos.y];
            if (cell == null || !cell.HasPipePath)
            {
                return false;
            }

            int ownerId = cell.pipePathOwnerId;
            int hitKey = ResolvePipeHitKey(ownerId, pos);
            if (hitKey != 0 && !processedPipeHits.Add(hitKey))
            {
                return true;
            }

            if (!Runtime.TryConsumePipeClear(pos.x, pos.y, out MechanicPipeClearResult pipeResult))
            {
                return false;
            }

            pendingGravityBlockedColumns.Add(pos.x);
            pendingGravityBlockedColumns.Add(pipeResult.collectionPosition.x);

            if (pipeResult.collectedBlock != null)
            {
                CollectMechanicTargetWithoutFly(pipeResult.collectedBlock, initializer?.LevelConfig, initializer?.Session);
            }

            return true;
        }

        private int ResolvePipeHitKey(int ownerId, Vector2Int pos)
        {
            if (ownerId <= 0)
            {
                return 0;
            }

            if (pendingClearedRows.Count > 0 || pendingClearedColumns.Count > 0)
            {
                return ownerId;
            }

            return ownerId * 100 + 99;
        }

        private bool TryConsumeCrystalOncePerClear(Chessboard chessboard, Vector2Int pos, SceneInitializer initializer)
        {
            if (Runtime == null || !Runtime.IsInside(pos.x, pos.y))
            {
                return false;
            }

            var cell = Runtime.cells[pos.x, pos.y];
            if (cell == null || !cell.HasCrystalPath)
            {
                return false;
            }

            int ownerId = cell.crystalPathOwnerId;

            // A multi-line clear is delivered one native cell at a time.  If
            // the first cell happens to remove this path's tail, a later cell
            // from another cleared row can already look empty and would never
            // reach this method.  Snapshot all line hits for the path before
            // consuming any tail so the result depends on the cleared lines,
            // not on MatchExecutor's cell iteration order.
            if (pendingClearedRows.Count > 0 || pendingClearedColumns.Count > 0)
            {
                MechanicCrystalPathEntity pathEntity = FindCrystalPathEntity(ownerId);
                if (pathEntity != null && pathEntity.cells != null && pathEntity.cells.Count > 0)
                {
                    crystalLineHitKeys.Clear();
                    for (int i = 0; i < pathEntity.cells.Count; i++)
                    {
                        int lineKey = ResolveCrystalHitKey(ownerId, pathEntity.cells[i]);
                        if (lineKey == 0 || lineKey == ownerId * 100 + 99 || crystalLineHitKeys.Contains(lineKey))
                        {
                            continue;
                        }

                        crystalLineHitKeys.Add(lineKey);
                    }

                    bool handledLineHit = crystalLineHitKeys.Count > 0;
                    int maxRemovals = Mathf.Max(0, pathEntity.cells.Count - 1);
                    int consumed = 0;
                    for (int i = 0; i < crystalLineHitKeys.Count && consumed < maxRemovals; i++)
                    {
                        int lineKey = crystalLineHitKeys[i];
                        if (!processedCrystalHits.Add(lineKey))
                        {
                            continue;
                        }

                        if (pathEntity.cells.Count == 0)
                        {
                            break;
                        }

                        Vector2Int triggerPosition = pathEntity.cells[0];
                        if (!Runtime.TryConsumeCrystalClear(triggerPosition.x, triggerPosition.y, out MechanicCrystalClearResult batchCrystalResult))
                        {
                            break;
                        }

                        pendingGravityBlockedColumns.Add(triggerPosition.x);
                        pendingGravityBlockedColumns.Add(batchCrystalResult.collectionPosition.x);
                        if (batchCrystalResult.blockedColumns != null)
                        {
                            for (int blockedIndex = 0; blockedIndex < batchCrystalResult.blockedColumns.Count; blockedIndex++)
                            {
                                pendingGravityBlockedColumns.Add(batchCrystalResult.blockedColumns[blockedIndex]);
                            }
                        }

                        if (batchCrystalResult.collectedBlock != null)
                        {
                            // Crystal paths are collected directly by the runtime and
                            // do not have a collection-fly completion callback.  The
                            // goal display can therefore be in delayed-update mode
                            // without ever receiving the usual fly completion tick.
                            // Refresh it at the moment the final path segment is
                            // actually collected.
                            CollectMechanicTargetWithoutFly(
                                batchCrystalResult.collectedBlock,
                                initializer?.LevelConfig,
                                initializer?.Session,
                                refreshDisplayImmediately: true);
                        }

                        consumed++;
                    }

                    // If the line metadata did not contain a matching row or
                    // column (this can happen when the native board reports
                    // the clear before the bridge receives MatchFound), do not
                    // drop the crystal hit.  Fall through to the per-hit path
                    // below so the segment is still consumed and a completed
                    // path can still emit its collection result.
                    if (handledLineHit)
                    {
                        return true;
                    }
                }
            }

            int hitKey = ResolveCrystalHitKey(ownerId, pos);
            if (hitKey != 0 && !processedCrystalHits.Add(hitKey))
            {
                return true;
            }

            if (!Runtime.TryConsumeCrystalClear(pos.x, pos.y, out MechanicCrystalClearResult crystalResult))
            {
                return false;
            }

            pendingGravityBlockedColumns.Add(pos.x);
            pendingGravityBlockedColumns.Add(crystalResult.collectionPosition.x);
            if (crystalResult.blockedColumns != null)
            {
                for (int i = 0; i < crystalResult.blockedColumns.Count; i++)
                {
                    pendingGravityBlockedColumns.Add(crystalResult.blockedColumns[i]);
                }
            }

            if (crystalResult.collectedBlock != null)
            {
                // Crystal collection is direct (there is no fly animation that
                // would later release CollectionGoalDisplay's delayed counter).
                CollectMechanicTargetWithoutFly(
                    crystalResult.collectedBlock,
                    initializer?.LevelConfig,
                    initializer?.Session,
                    refreshDisplayImmediately: true);
            }

            return true;
        }

        private MechanicCrystalPathEntity FindCrystalPathEntity(int ownerId)
        {
            if (Runtime == null || ownerId <= 0 || Runtime.CrystalPathEntities == null)
            {
                return null;
            }

            foreach (MechanicCrystalPathEntity entity in Runtime.CrystalPathEntities)
            {
                if (entity != null && entity.id == ownerId)
                {
                    return entity;
                }
            }

            return null;
        }

        private int ResolveCrystalHitKey(int ownerId, Vector2Int pos)
        {
            if (ownerId <= 0)
            {
                return 0;
            }

            // Match the original client: one path segment is consumed for
            // each cleared row/column.  The line coordinate is part of the
            // key so a multi-line clear can consume multiple segments from
            // the same crystal path instead of collapsing to one hit.
            if (pendingClearedRows.Contains(pos.y))
            {
                return ownerId * 100 + pos.y + 1;
            }

            if (pendingClearedColumns.Contains(pos.x))
            {
                return ownerId * 100 + 20 + pos.x + 1;
            }

            return ownerId * 100 + 99;
        }

        private void CaptureLastPlacedCells(Shape shape, Vector2Int anchor)
        {
            pendingClearedRows.Clear();
            pendingClearedColumns.Clear();
            processedCupHolderRows.Clear();
            processedCupHolderColumns.Clear();
            processedCrystalHits.Clear();
            processedPipeHits.Clear();
            pendingGravityBlockedColumns.Clear();
            lastPlacedCells.Clear();
            ResetMailBoxBatchState();
            if (shape == null)
            {
                return;
            }

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            int blockCount = Mathf.Min(offsets?.Length ?? 0, shape.Blocks?.Length ?? 0);
            for (int i = 0; i < blockCount; i++)
            {
                lastPlacedCells.Add(anchor + offsets[i]);
            }
        }

        private bool TryConsumeCupHolderBeforeNativeClear(Chessboard chessboard, Vector2Int pos, SceneInitializer initializer)
        {
            MechanicMultiCellEntity cupHolderOwner = Runtime.GetMultiCellOwnerAt(pos.x, pos.y);
            if (cupHolderOwner?.block == null || cupHolderOwner.block.type != MechanicBlockTypes.CupHolder)
            {
                MechanicBlock childBlock = Runtime.cells[pos.x, pos.y]?.baseBlock;
                if (childBlock == null || childBlock.type != MechanicBlockTypes.CupHolder || childBlock.hp != 0)
                {
                    return false;
                }

                MechanicBlock cupTarget = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.CupHolder, 1);
                // CupHolder bulbs are removed before MatchExecutor publishes
                // BlockDestroyedEvent, so there is no collection-fly completion
                // callback to release CollectionGoalDisplay's delayed counter.
                // Refresh this direct-collection target immediately instead.
                CollectMechanicTargetWithoutFly(
                    cupTarget,
                    initializer?.LevelConfig,
                    initializer?.Session,
                    refreshDisplayImmediately: true);
                Runtime.RemoveBase(pos.x, pos.y);
                return true;
            }

            int collected = 0;
            if (pendingClearedRows.Contains(pos.y) && processedCupHolderRows.Add(pos.y))
            {
                collected += Runtime.ConsumeCupHolderCupsOnLine(true, pos.y, lastPlacedCells);
            }

            if (pendingClearedColumns.Contains(pos.x) && processedCupHolderColumns.Add(pos.x))
            {
                collected += Runtime.ConsumeCupHolderCupsOnLine(false, pos.x, lastPlacedCells);
            }

            if (collected > 0)
            {
                MechanicBlock cupTarget = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.CupHolder, 1);
                for (int i = 0; i < collected; i++)
                {
                    CollectMechanicTargetWithoutFly(
                        cupTarget,
                        initializer?.LevelConfig,
                        initializer?.Session,
                        refreshDisplayImmediately: true);
                }
            }

            return true;
        }
        private static MechanicBlock CloneMechanicBlock(MechanicBlock block)
        {
            if (block == null)
            {
                return null;
            }

            return new MechanicBlock
            {
                type = block.type,
                variant = block.variant,
                hp = block.hp,
                state = block.state,
                visualVariant = block.visualVariant,
                color = block.color,
                direction = block.direction,
                isOverlay = block.isOverlay,
                projectBlockTypeId = block.projectBlockTypeId
            };
        }

        private void OnLinesCleared(LinesClearedEvent evt)
        {
            if (evt == null)
            {
                return;
            }

            var initializer = SceneInitializer.Instance;
            if (initializer?.Session?.Chessboards == null || targetChessboardIndex < 0 || targetChessboardIndex >= initializer.Session.Chessboards.Count)
            {
                return;
            }

            if (evt.Chessboard != initializer.Session.Chessboards[targetChessboardIndex])
            {
                return;
            }

            // Select destinations after every cell in this clear has been
            // processed, then fence them before the next player input.
            ReservePendingBlockGroupScatterTargets(evt.Chessboard);

            clearWaveRows.Clear();
            clearWaveColumns.Clear();
            if (evt.ClearedRows != null)
            {
                clearWaveRows.UnionWith(evt.ClearedRows);
            }
            if (evt.ClearedColumns != null)
            {
                clearWaveColumns.UnionWith(evt.ClearedColumns);
            }
            clearWavePlacedPosition = evt.PlacedPosition;
            hasClearWavePlacedPosition = evt.HasPlacedPosition;
            clearWaveTimingActive = clearWaveRows.Count > 0 || clearWaveColumns.Count > 0;
            clearWaveRevision++;

            // BlockDestroyedEvent handlers have already applied the mechanic
            // clear effects by the time LinesClearedEvent is published. Refresh
            // the fence here so its columns reflect the post-clear Runtime while
            // keeping any current/queued token owned by the other worker phase.
            RefreshRabbitPreGravityPlacementFence(
                postClearMechanicUpdateScheduled && postClearWorkerGravityStarted);

            pendingClearedRows.Clear();
            pendingClearedColumns.Clear();
            processedCupHolderRows.Clear();
            processedCupHolderColumns.Clear();
            processedCrystalHits.Clear();
            processedPipeHits.Clear();
            lastPlacedCells.Clear();
            ResetMailBoxBatchState();
        }

        private void OnCollectionProgressChanged(CollectionProgressChangedEvent evt)
        {
            if (evt == null || !evt.IsGoalCompleted)
            {
                return;
            }

            var initializer = SceneInitializer.Instance;
            int clearedGemCells = initializer?.Session?.ClearCompletedChallengeGemQueue(evt.BlockTypeId) ?? 0;
            if (clearedGemCells > 0 && initializer?.GridViews != null)
            {
                foreach (var gridView in initializer.GridViews)
                {
                    gridView?.RefreshAll();
                }
            }

            if (Runtime == null)
            {
                return;
            }

            string mailBoxTargetId = ResolveMailBoxTargetBlockTypeId(initializer?.LevelConfig);
            if (string.IsNullOrEmpty(mailBoxTargetId) || !string.Equals(evt.BlockTypeId, mailBoxTargetId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (CloseOpenMailBoxes())
            {
                SchedulePostClearMechanicUpdate();
            }
        }

        private string ResolveMailBoxTargetBlockTypeId(LevelConfig levelConfig)
        {
            MechanicTargetBinding binding = FindTargetBinding(MechanicBlockTypes.MailBox, 1);
            return ResolveTargetBlockTypeId(levelConfig, MechanicBlockTypes.MailBox, 1, binding);
        }

        private bool CloseOpenMailBoxes()
        {
            if (Runtime?.cells == null)
            {
                return false;
            }

            bool changed = false;
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    MechanicBlock block = Runtime.cells[x, y]?.baseBlock;
                    if (block == null || block.type != MechanicBlockTypes.MailBox || block.visualVariant == 2)
                    {
                        continue;
                    }

                    int fromVariant = block.visualVariant > 0 ? block.visualVariant : block.variant;
                    block.visualVariant = 2;
                    block.state = 2;
                    Runtime.EnqueueAnimation(block, x, y, MechanicAnimationAction.StateChanged, fromVariant, 2);
                    changed = true;
                }
            }

            return changed;
        }

        private void QueueMailBoxAnimationAndCollectionFly(
            Chessboard chessboard,
            Vector2Int position,
            MechanicBlock mailBox,
            LevelConfig levelConfig,
            GameSession session)
        {
            if (Runtime == null || mailBox == null)
            {
                return;
            }

            bool shouldClose = ShouldCloseMailBoxBatch(levelConfig, session);
            int fromVariant = mailBox.visualVariant > 0 ? mailBox.visualVariant : mailBox.variant;
            int toVariant = shouldClose ? 2 : fromVariant;
            QueueMechanicCollectionFlyAfterDie(chessboard, position, mailBox, levelConfig, session);

            if (shouldClose)
            {
                mailBox.visualVariant = toVariant;
                mailBox.state = toVariant;
                Runtime.EnqueueAnimation(mailBox, position.x, position.y, MechanicAnimationAction.DieNoDestroy, fromVariant, toVariant);
                return;
            }

            Runtime.EnqueueAnimation(mailBox, position.x, position.y, MechanicAnimationAction.Hit, fromVariant, toVariant);
        }

        private bool ShouldCloseMailBoxBatch(LevelConfig levelConfig, GameSession session)
        {
            if (mailboxBatchCloseResolved)
            {
                return mailboxBatchShouldClose;
            }

            mailboxBatchCloseResolved = true;
            int remaining = GetRemainingMailBoxTargetCount(levelConfig, session);
            if (remaining <= 0)
            {
                mailboxBatchShouldClose = false;
                return false;
            }

            int batchHitCount = CountOpenMailBoxesInCurrentClearBatch();
            mailboxBatchShouldClose = batchHitCount >= remaining;
            return mailboxBatchShouldClose;
        }

        private int GetRemainingMailBoxTargetCount(LevelConfig levelConfig, GameSession session)
        {
            if (session?.CollectionTracker == null)
            {
                return 0;
            }

            MechanicTargetBinding binding = FindTargetBinding(MechanicBlockTypes.MailBox, 1);
            string blockTypeId = ResolveTargetBlockTypeId(levelConfig, MechanicBlockTypes.MailBox, 1, binding);
            var progress = session.CollectionTracker.GetProgress(blockTypeId);
            return Mathf.Max(0, progress.required - progress.current);
        }

        private int CountOpenMailBoxesInCurrentClearBatch()
        {
            if (Runtime?.cells == null)
            {
                return 1;
            }

            int count = 0;
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    if (!pendingClearedRows.Contains(y) && !pendingClearedColumns.Contains(x))
                    {
                        continue;
                    }

                    MechanicBlock block = Runtime.cells[x, y]?.baseBlock;
                    if (block != null && block.type == MechanicBlockTypes.MailBox && block.visualVariant != 2)
                    {
                        count++;
                    }
                }
            }

            return Mathf.Max(1, count);
        }

        private void ResetMailBoxBatchState()
        {
            mailboxBatchCloseResolved = false;
            mailboxBatchShouldClose = false;
        }

        private void CollectAndPlayMechanicCollectionFly(
            Chessboard chessboard,
            Vector2Int position,
            MechanicBlock mechanicBlock,
            LevelConfig levelConfig,
            GameSession session,
            Vector3? cachedFlyWorldScale = null,
            Vector3? flyStartWorldPosition = null)
        {
            if (chessboard == null || mechanicBlock == null)
            {
                return;
            }

            CollectMechanicTargetWithoutFly(mechanicBlock, levelConfig, session);

            int targetVariant = NormalizeCollectionTargetVariant(mechanicBlock.type, mechanicBlock.variant);
            MechanicTargetBinding binding = FindTargetBinding(mechanicBlock.type, targetVariant);
            string targetBlockTypeId = ResolveTargetBlockTypeId(levelConfig, mechanicBlock.type, mechanicBlock.variant, binding);
            if (string.IsNullOrEmpty(targetBlockTypeId))
            {
                return;
            }

            BlockTypeData flyBlockType = CreateMechanicFlyBlockType(targetBlockTypeId, mechanicBlock, levelConfig);
            if (flyBlockType == null)
            {
                Debug.LogWarning($"[MechanicPreviewBridge] Mechanic target BlockTypeId '{targetBlockTypeId}' was not found; collection fly event was skipped.");
                return;
            }

            var visual = MechanicVisualResolver.Resolve(visualRegistry, mechanicBlock, MechanicVisualPurpose.Board);
            GameObject flySpinePrefab = !string.IsNullOrEmpty(visual.flyAnimation) ? visual.spinePrefab : null;
            Vector3? flyWorldScale = cachedFlyWorldScale;
            if (flyWorldScale == null
                && flySpinePrefab != null
                && overlayView != null
                && overlayView.TryGetSpineVisualScale(position.x, position.y, mechanicBlock.type, out Vector3 sourceScale))
            {
                flyWorldScale = sourceScale;
            }

            FeedbackDispatcher.Instance?.PlayCollectionFlyToTarget(
                chessboard,
                position,
                flyBlockType,
                targetBlockTypeId,
                flySpinePrefab,
                visual.flyAnimation,
                visual.landAnimation,
                visual.flyStartBoneName,
                flyWorldScale,
                flyStartWorldPosition);
        }

        private BlockTypeData CreateMechanicFlyBlockType(string blockTypeId, MechanicBlock mechanicBlock, LevelConfig levelConfig)
        {
            if (mechanicBlock == null)
            {
                return null;
            }

            Sprite flySprite = MechanicVisualResolver.GetSprite(visualRegistry, mechanicBlock, MechanicVisualPurpose.Fly);
            if (flySprite != null)
            {
                BlockTypeData configured = levelConfig?.BlockTypeCollection?.GetType(blockTypeId);
                return new BlockTypeData
                {
                    TypeId = blockTypeId,
                    Color = configured?.Color ?? Color.white,
                    Sprite = flySprite,
                    BackgroundSprite = configured?.BackgroundSprite
                };
            }

            return CreateMechanicCollectionBlockType(blockTypeId, mechanicBlock);
        }

        private BlockTypeData CreateMechanicCollectionBlockType(string blockTypeId, MechanicBlock mechanicBlock)
        {
            if (mechanicBlock == null)
            {
                return null;
            }

            BlockTypeData registryBlockType = MechanicVisualResolver.CreateBlockTypeData(visualRegistry, SceneInitializer.Instance?.LevelConfig, mechanicBlock, blockTypeId);
            if (registryBlockType != null)
            {
                registryBlockType.TypeId = string.IsNullOrEmpty(blockTypeId) ? registryBlockType.TypeId : blockTypeId;
                return registryBlockType;
            }

            string spriteKey = MechanicBlockDefs.Get(mechanicBlock.type, mechanicBlock.variant).spriteKey;
            Sprite sprite = string.IsNullOrEmpty(spriteKey) ? null : Resources.Load<Sprite>(spriteKey);
            if (sprite == null)
            {
                return null;
            }

            return new BlockTypeData
            {
                TypeId = string.IsNullOrEmpty(blockTypeId) ? $"{mechanicBlock.type}_{mechanicBlock.variant}" : blockTypeId,
                Color = Color.white,
                Sprite = sprite
            };
        }

        private bool IsResolvedMechanicBlockType(BlockTypeData blockType, string blockTypeId, MechanicBlock mechanicBlock)
        {
            if (blockType == null || mechanicBlock == null)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(blockTypeId) && blockType.TypeId == blockTypeId)
            {
                return true;
            }

            string expectedId = $"{mechanicBlock.type}_{mechanicBlock.variant}";
            return blockType.TypeId == expectedId
                || blockType.TypeId == mechanicBlock.type.ToString()
                || blockType.TypeId == MechanicBlockDefs.Get(mechanicBlock.type, mechanicBlock.variant).name.Replace(" ", string.Empty);
        }

        private bool TryParseMechanicBlockTypeId(string blockTypeId, out int type, out int variant)
        {
            type = 0;
            variant = 0;
            if (string.IsNullOrEmpty(blockTypeId))
            {
                return false;
            }

            string[] parts = blockTypeId.Split('_');
            return parts.Length == 2
                && int.TryParse(parts[0], out type)
                && int.TryParse(parts[1], out variant);
        }

        private void CollectMechanicTargetWithoutFly(
            MechanicBlock mechanicBlock,
            LevelConfig levelConfig,
            GameSession session,
            bool refreshDisplayImmediately = false)
        {
            if (mechanicBlock == null || session?.CollectionTracker == null)
            {
                return;
            }

            int targetVariant = NormalizeCollectionTargetVariant(mechanicBlock.type, mechanicBlock.variant);
            MechanicTargetBinding binding = FindTargetBinding(mechanicBlock.type, targetVariant);
            string blockTypeId = ResolveTargetBlockTypeId(levelConfig, mechanicBlock.type, mechanicBlock.variant, binding);
            if (MechanicBlockTypes.IsCrystal(mechanicBlock.type))
            {
                string canonicalCrystalId = $"{mechanicBlock.type}_1";
                // Prefer the canonical crystal goal whenever it is actually
                // present. This prevents a stale inspector binding from
                // resolving a crystal to another valid goal id (and reducing
                // the wrong counter).
                if (session.CollectionTracker.GetProgress(canonicalCrystalId).required > 0)
                {
                    blockTypeId = canonicalCrystalId;
                }
            }

            bool wasCompleted = session.CollectionTracker.IsAllCompleted();
            bool collected = session.CollectionTracker.Collect(blockTypeId);
            // Each crystal type reports its own canonical base variant (type_1),
            // but an older inspector binding can still resolve the runtime
            // visual to a different project id.  Keep the canonical fallback
            // so the mechanic goal and the runtime collection cannot silently
            // diverge just because that optional binding is stale.
            if (!collected && MechanicBlockTypes.IsCrystal(mechanicBlock.type))
            {
                string canonicalCrystalId = $"{mechanicBlock.type}_1";
                if (!string.Equals(blockTypeId, canonicalCrystalId, StringComparison.OrdinalIgnoreCase))
                {
                    collected = session.CollectionTracker.Collect(canonicalCrystalId);
                    if (collected)
                    {
                        blockTypeId = canonicalCrystalId;
                    }
                }
            }

            if (collected
                && refreshDisplayImmediately
                && CollectionGoalDisplay.Instance != null
                && CollectionGoalDisplay.Instance.DelayedUpdateMode)
            {
                CollectionGoalDisplay.Instance.UpdateGoalProgress(blockTypeId);
            }

            if (collected && !wasCompleted && session.CollectionTracker.IsAllCompleted())
            {
                session.GameWin();
            }
        }

        private void PlayMechanicCollectionFlyOnly(Chessboard chessboard, Vector2Int position, MechanicBlock flyBlock, MechanicBlock targetBlock, LevelConfig levelConfig)
        {
            if (chessboard == null || flyBlock == null || targetBlock == null)
            {
                return;
            }

            int targetVariant = NormalizeCollectionTargetVariant(targetBlock.type, targetBlock.variant);
            MechanicTargetBinding targetBinding = FindTargetBinding(targetBlock.type, targetVariant);
            string targetBlockTypeId = ResolveTargetBlockTypeId(levelConfig, targetBlock.type, targetBlock.variant, targetBinding);

            MechanicTargetBinding flyBinding = FindTargetBinding(flyBlock.type, flyBlock.variant);
            string flyBlockTypeId = ResolveTargetBlockTypeId(levelConfig, flyBlock.type, flyBlock.variant, flyBinding);
            BlockTypeData flyBlockType = levelConfig?.BlockTypeCollection?.GetType(flyBlockTypeId)
                ?? MechanicProjectBlockMapper.ResolveProjectBlockType(levelConfig, visualRegistry, flyBlock.type, flyBlock.variant);

            if (flyBlockType == null || !IsResolvedMechanicBlockType(flyBlockType, flyBlockTypeId, flyBlock))
            {
                flyBlockType = CreateMechanicCollectionBlockType(flyBlockTypeId, flyBlock);
            }

            FeedbackDispatcher.Instance?.PlayCollectionFlyToTarget(chessboard, position, flyBlockType, targetBlockTypeId);
        }

        private void SchedulePostClearMechanicUpdate()
        {
            bool queuedFence = postClearMechanicUpdateScheduled && postClearWorkerGravityStarted;
            RefreshRabbitPreGravityPlacementFence(queuedFence);

            if (postClearMechanicUpdateScheduled)
            {
                postClearMechanicUpdatePending = true;
                return;
            }

            postClearMechanicUpdateScheduled = true;
            postClearWorkerGravityStarted = false;
            scheduledPostClearMechanicChessboard = GetTargetChessboard(SceneInitializer.Instance);
            // A fresh event has now re-enqueued this work explicitly.
            resumePostClearMechanicOnEnable = false;
            resumePostClearMechanicChessboard = null;
            resumePostClearMechanicPending = false;
            int generation = ++postClearMechanicUpdateGeneration;
            postClearMechanicUpdateCoroutine = StartCoroutine(ApplyPostClearMechanics(generation));
        }

        private void CompletePostClearMechanicUpdate(int generation)
        {
            if (generation != postClearMechanicUpdateGeneration)
            {
                return;
            }

            postClearMechanicUpdateCoroutine = null;
            postClearMechanicUpdateScheduled = false;
            postClearWorkerGravityStarted = false;
            scheduledPostClearMechanicChessboard = null;
            if (!postClearMechanicUpdatePending)
            {
                return;
            }

            postClearMechanicUpdatePending = false;
            SchedulePostClearMechanicUpdate();
        }

        private void CancelPostClearMechanicUpdates()
        {
            bool wasDeferred = deferRabbitReservationReleaseDuringDisableRecovery;
            deferRabbitReservationReleaseDuringDisableRecovery = true;
            try
            {
                StopPostClearMechanicUpdateWorker();
                ReleaseAllRabbitPlacementReservations();
            }
            finally
            {
                deferRabbitReservationReleaseDuringDisableRecovery = wasDeferred;
            }
        }

        private void StopPostClearMechanicUpdateWorker()
        {
            if (postClearMechanicUpdateCoroutine != null)
            {
                StopCoroutine(postClearMechanicUpdateCoroutine);
                postClearMechanicUpdateCoroutine = null;
            }

            postClearMechanicUpdateScheduled = false;
            postClearMechanicUpdatePending = false;
            postClearMechanicUpdateGeneration++;
            postClearWorkerGravityStarted = false;
            scheduledPostClearMechanicChessboard = null;
            overlayView?.CancelGravityFallVisuals();
            CancelGravitySpriteFallVisuals();
        }

        private IEnumerator ApplyPostClearMechanics(int generation)
        {
            bool workerCompletedNormally = false;
            try
            {
                yield return null;
                if (generation != postClearMechanicUpdateGeneration)
                {
                    workerCompletedNormally = true;
                    yield break;
                }

                var initializer = SceneInitializer.Instance;
                if (initializer?.Session?.Chessboards == null || targetChessboardIndex < 0 || targetChessboardIndex >= initializer.Session.Chessboards.Count)
                {
                    CompletePostClearMechanicUpdate(generation);
                    workerCompletedNormally = true;
                    yield break;
                }

                Chessboard chessboard = initializer.Session.Chessboards[targetChessboardIndex];
                if (chessboard == null)
                {
                    CompletePostClearMechanicUpdate(generation);
                    workerCompletedNormally = true;
                    yield break;
                }

                int clearWaveRevisionAtStart = clearWaveRevision;
                GridView gridView = GetTargetGridView(initializer);
                int step = mechanicStepCounter;
                int firstPendingToggleStep = Mathf.Max(1, lastJewelryBoxToggleStep + 1);
                for (int toggleStep = firstPendingToggleStep; toggleStep <= step; toggleStep++)
                {
                    jewelryBoxToggleExclusionsByStep.TryGetValue(toggleStep, out HashSet<Vector2Int> excludedPositions);
                    Runtime?.ToggleJewelryBoxes(excludedPositions);
                    lastJewelryBoxToggleStep = toggleStep;
                    jewelryBoxToggleExclusionsByStep.Remove(toggleStep);
                }

                while (step >= 3 && lastGopherMoveStep <= step - 3)
                {
                    if (Runtime == null)
                    {
                        break;
                    }

                    lastGopherMoveStep += 3;
                    // A true result means either a relocation was started or this
                    // pass was queued behind active relocation reservations. A
                    // false result (for example, no gophers on the board) still
                    // consumes this scheduled step.
                    Runtime.MoveGophersRandomly();
                }

                SyncRuntimeBaseBlocksToChessboard(chessboard, initializer.LevelConfig);
                // Special elements can intercept MatchExecutor's native clear, so
                // retry only the source slot left empty by this move after sync.
                // The other two visible candidates remain stable.
                initializer.Session.RetryPendingChallengeCandidateRefill();
                gridView?.UpdateDirtyCells();
                PreviewPendingMechanicVisualStates();
                RefreshOverlay(initializer);
                yield return null;
                IEnumerator pendingAnimations = PlayPendingMechanicAnimationsBeforeGravity(gridView, generation);
                while (pendingAnimations.MoveNext())
                {
                    yield return pendingAnimations.Current;
                }
                if (generation == postClearMechanicUpdateGeneration
                    && clearWaveRevisionAtStart == clearWaveRevision)
                {
                    clearWaveTimingActive = false;
                    clearWaveRows.Clear();
                    clearWaveColumns.Clear();
                }
                IEnumerator crystalAnimations = WaitForBlockingCrystalPathAnimations(gridView, generation);
                while (crystalAnimations.MoveNext())
                {
                    yield return crystalAnimations.Current;
                }

                // Events can change blockers while the crystal path is animating.
                // Recompute the broad fence from the latest Runtime immediately before
                // applying gravity; this call and gravity remain in one no-yield turn.
                RefreshRabbitPreGravityPlacementFence(queuedFence: false);
                postClearWorkerGravityStarted = false;
                List<MechanicBoardRuntime.PenguinGravityResult> rabbitResults = MechanicResolver.ApplyRabbitGravity(Runtime);
                List<MechanicBoardRuntime.PenguinGravityResult> penguinResults = MechanicResolver.ApplyPenguinGravity(Runtime);
                var gravityResults = new List<MechanicBoardRuntime.PenguinGravityResult>();
                gravityResults.AddRange(rabbitResults);
                gravityResults.AddRange(penguinResults);

                List<int> reservationTokens = ReserveRabbitGravityPaths(chessboard, rabbitResults);
                Dictionary<Vector2Int, GravitySourceVisual> rabbitSourceVisuals = CaptureRabbitGravitySourceVisuals(gridView, rabbitResults);

                // If a pre-gravity event already queued another pass, transfer a
                // fresh post-gravity fence to that pass before releasing this
                // worker's fence. This overlaps the exact path tokens without a
                // placement-open frame between workers.
                if (postClearMechanicUpdatePending)
                {
                    RefreshRabbitPreGravityPlacementFence(queuedFence: true);
                }

                bool rabbitOccupancySynced = SyncRabbitGravityOccupancyToChessboard(chessboard, rabbitResults);
                if (rabbitOccupancySynced && gridView != null)
                {
                    gridView.UpdateDirtyCells();
                    ReleaseRabbitPreGravityPlacementFence(queuedFence: false);
                }

                postClearWorkerGravityStarted = true;
                if (rabbitOccupancySynced)
                {
                    IEnumerator gravityTweens = PlayGravityTweens(
                        gridView,
                        gravityResults,
                        chessboard,
                        initializer.LevelConfig,
                        initializer.Session,
                        rabbitSourceVisuals);
                    while (gravityTweens.MoveNext())
                    {
                        yield return gravityTweens.Current;
                    }
                }
                else if (rabbitResults.Count > 0)
                {
                    // Keep both reservation layers closed if native occupancy
                    // could not be established. The authoritative final sync
                    // below repairs the board before any token can be released.
                    Debug.LogError("[MechanicPreviewBridge] Rabbit fall occupancy sync failed; keeping placement reservations until the final board sync.");
                }
                else
                {
                    IEnumerator gravityTweens = PlayGravityTweens(
                        gridView,
                        gravityResults,
                        chessboard,
                        initializer.LevelConfig,
                        initializer.Session,
                        rabbitSourceVisuals);
                    while (gravityTweens.MoveNext())
                    {
                        yield return gravityTweens.Current;
                    }
                }

                bool finalNativeSyncSucceeded = SyncRuntimeBaseBlocksToChessboard(chessboard, initializer.LevelConfig);

                // Gravity can create room for the one source candidate that could
                // not be refilled earlier. Retry that slot only; never replace the
                // two untouched candidates merely because the board changed.
                initializer.Session.RetryPendingChallengeCandidateRefill();
                if (gridView != null)
                {
                    gridView.UpdateDirtyCells();
                }
                else
                {
                    finalNativeSyncSucceeded = false;
                }

                if (!finalNativeSyncSucceeded)
                {
                    RecoverInterruptedPostClearMechanicWorker(generation);
                    workerCompletedNormally = true;
                    yield break;
                }

                PreviewPendingMechanicVisualStates();
                RefreshOverlay(initializer);
                PlayPendingMechanicAnimations(gridView);

                ReleaseRabbitPlacementReservations(chessboard, reservationTokens);
                if (postClearMechanicUpdatePending)
                {
                    RefreshRabbitPreGravityPlacementFence(queuedFence: true);
                    ReleaseRabbitPlacementReservationsExcept(
                        chessboard,
                        queuedRabbitPreGravityFenceToken);
                    PromoteQueuedRabbitPreGravityFence();
                }
                else
                {
                    ReleaseRabbitPlacementReservationsExcept(chessboard, keepToken: 0);
                }

                CompletePostClearMechanicUpdate(generation);
                workerCompletedNormally = true;
            }
            finally
            {
                if (!workerCompletedNormally
                    && !deferRabbitReservationReleaseDuringDisableRecovery
                    && generation == postClearMechanicUpdateGeneration)
                {
                    RecoverInterruptedPostClearMechanicWorker(generation);
                }
            }
        }

        private void RecoverInterruptedPostClearMechanicWorker(int generation)
        {
            if (deferRabbitReservationReleaseDuringDisableRecovery
                || generation != postClearMechanicUpdateGeneration)
            {
                return;
            }

            bool hadPendingWork = postClearMechanicUpdatePending;
            Chessboard attemptedWorkerChessboard = scheduledPostClearMechanicChessboard;
            var initializer = SceneInitializer.Instance;
            Chessboard chessboard = null;
            bool synchronized = false;
            try
            {
                overlayView?.CancelGravityFallVisuals();
                CancelGravitySpriteFallVisuals();

                Chessboard currentTargetChessboard = GetTargetChessboard(initializer);
                chessboard = attemptedWorkerChessboard ?? currentTargetChessboard;
                synchronized = chessboard != null
                    && chessboard == currentTargetChessboard
                    && SyncRuntimeBaseBlocksToChessboard(chessboard, initializer.LevelConfig);
                if (synchronized)
                {
                    GridView gridView = GetTargetGridView(initializer);
                    if (gridView == null)
                    {
                        synchronized = false;
                    }
                    else
                    {
                        gridView.UpdateDirtyCells();
                        RefreshOverlay(initializer);
                    }
                }
            }
            catch (Exception recoveryException)
            {
                Debug.LogException(recoveryException);
                synchronized = false;
            }

            if (synchronized)
            {
                if (rabbitPlacementReservationTokens.TryGetValue(chessboard, out HashSet<int> activeTokens))
                {
                    ReleaseRabbitPlacementReservations(chessboard, new List<int>(activeTokens));
                }
            }

            // A failed repair keeps the tokens closed, but never leaves a dead
            // coroutine marked as the active worker. A later event/OnEnable can
            // retry the authoritative sync and release them safely.
            postClearMechanicUpdateCoroutine = null;
            postClearMechanicUpdateScheduled = false;
            postClearMechanicUpdatePending = false;
            postClearWorkerGravityStarted = false;
            postClearMechanicUpdateGeneration++;

            if (synchronized)
            {
                if (resumePostClearMechanicChessboard == chessboard)
                {
                    resumePostClearMechanicOnEnable = false;
                    resumePostClearMechanicChessboard = null;
                    resumePostClearMechanicPending = false;
                }
                SchedulePostClearMechanicUpdate();
                if (hadPendingWork)
                {
                    SchedulePostClearMechanicUpdate();
                }
            }
            else
            {
                // Retain the interrupted worker identity after its coroutine
                // exits, so a later disable/enable can retry the sync and resume.
                resumePostClearMechanicOnEnable = true;
                resumePostClearMechanicChessboard = chessboard ?? attemptedWorkerChessboard;
                resumePostClearMechanicPending |= hadPendingWork;
            }
        }

        private void ResetTransientStateForLevelApply()
        {
            CancelPendingGoalCollections();
            blockGroupScatterGeneration++;
            CancelPostClearMechanicUpdates();
            resumePostClearMechanicOnEnable = false;
            resumePostClearMechanicChessboard = null;
            resumePostClearMechanicPending = false;
            pendingPickedCandidateSlot = -1;
            mechanicStepCounter = 0;
            lastJewelryBoxToggleStep = -1;
            lastGopherMoveStep = 0;
            pendingClearedRows.Clear();
            pendingClearedColumns.Clear();
            processedCupHolderRows.Clear();
            processedCupHolderColumns.Clear();
            jewelryBoxToggleExclusionsByStep.Clear();
            pendingJewelryBoxUnlockAfterHit.Clear();
            pendingJewelryBoxStateChangeAnimations.Clear();
            processedCrystalHits.Clear();
            processedPipeHits.Clear();
            pendingGravityBlockedColumns.Clear();
            lastPlacedCells.Clear();
            clearWaveRows.Clear();
            clearWaveColumns.Clear();
            clearWaveRevision = 0;
            nextCurtainCollectionClickTime.Clear();
            pendingMechanicCollectionFlys.Clear();
            hasClearWavePlacedPosition = false;
            clearWaveTimingActive = false;
            ResetMailBoxBatchState();
            Runtime?.ClearPendingNativeClearSuppression();
            overlayView?.ClearForLevelReload();
        }

        private List<int> ReserveRabbitGravityPaths(
            Chessboard chessboard,
            List<MechanicBoardRuntime.PenguinGravityResult> rabbitResults)
        {
            var tokens = new List<int>();
            if (chessboard == null || rabbitResults == null)
            {
                return tokens;
            }

            for (int i = 0; i < rabbitResults.Count; i++)
            {
                MechanicBoardRuntime.PenguinGravityResult result = rabbitResults[i];
                int firstY = Mathf.Min(result.fromY, result.toY);
                int lastY = Mathf.Max(result.fromY, result.toY);
                var path = new List<Vector2Int>(lastY - firstY + 1);
                for (int y = firstY; y <= lastY; y++)
                {
                    path.Add(new Vector2Int(result.toX, y));
                }

                int token = chessboard.ReservePlacementCells(path);
                if (token <= 0)
                {
                    continue;
                }

                tokens.Add(token);
                TrackRabbitPlacementReservationToken(chessboard, token);
            }

            return tokens;
        }

        private void TrackRabbitPlacementReservationToken(Chessboard chessboard, int token)
        {
            if (chessboard == null || token <= 0)
            {
                return;
            }

            if (!rabbitPlacementReservationTokens.TryGetValue(chessboard, out HashSet<int> activeTokens))
            {
                activeTokens = new HashSet<int>();
                rabbitPlacementReservationTokens.Add(chessboard, activeTokens);
            }

            activeTokens.Add(token);
        }

        private void RefreshRabbitPreGravityPlacementFence(bool queuedFence)
        {
            if (Runtime?.cells == null)
            {
                return;
            }

            var initializer = SceneInitializer.Instance;
            if (initializer?.Session?.Chessboards == null
                || targetChessboardIndex < 0
                || targetChessboardIndex >= initializer.Session.Chessboards.Count)
            {
                return;
            }

            Chessboard chessboard = initializer.Session.Chessboards[targetChessboardIndex];
            if (chessboard == null)
            {
                return;
            }

            var cells = new HashSet<Vector2Int>();
            for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
            {
                for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
                {
                    MechanicBlock block = Runtime.cells[x, y]?.baseBlock;
                    if (block == null || block.type != MechanicBlockTypes.Rabbit)
                    {
                        continue;
                    }

                    // Rabbit gravity only moves vertically within its column. Keep
                    // every possible landing cell and transit slot closed while
                    // the worker is waiting for clear/crystal animations.
                    for (int reservedY = 0; reservedY <= y; reservedY++)
                    {
                        cells.Add(new Vector2Int(x, reservedY));
                    }
                }
            }

            int oldToken = queuedFence ? queuedRabbitPreGravityFenceToken : activeRabbitPreGravityFenceToken;
            Chessboard oldBoard = queuedFence ? queuedRabbitPreGravityFenceBoard : activeRabbitPreGravityFenceBoard;
            HashSet<Vector2Int> oldCells = queuedFence ? queuedRabbitPreGravityFenceCells : activeRabbitPreGravityFenceCells;
            if (cells.Count > 0
                && oldBoard == chessboard
                && oldToken > 0
                && oldCells != null
                && oldCells.SetEquals(cells))
            {
                return;
            }

            int nextToken = 0;
            if (cells.Count > 0)
            {
                // Acquire the new footprint before releasing the old one, so a
                // changed Rabbit column is never exposed between event callbacks.
                nextToken = chessboard.ReservePlacementCells(cells);
                if (nextToken <= 0)
                {
                    return;
                }

                TrackRabbitPlacementReservationToken(chessboard, nextToken);
            }

            if (queuedFence)
            {
                queuedRabbitPreGravityFenceToken = nextToken;
                queuedRabbitPreGravityFenceBoard = nextToken > 0 ? chessboard : null;
                queuedRabbitPreGravityFenceCells = cells;
            }
            else
            {
                activeRabbitPreGravityFenceToken = nextToken;
                activeRabbitPreGravityFenceBoard = nextToken > 0 ? chessboard : null;
                activeRabbitPreGravityFenceCells = cells;
            }

            if (oldToken > 0 && oldBoard != null)
            {
                ReleaseRabbitPlacementReservations(oldBoard, new List<int> { oldToken });
            }
        }

        private void ReleaseRabbitPreGravityPlacementFence(bool queuedFence)
        {
            int token = queuedFence ? queuedRabbitPreGravityFenceToken : activeRabbitPreGravityFenceToken;
            Chessboard chessboard = queuedFence ? queuedRabbitPreGravityFenceBoard : activeRabbitPreGravityFenceBoard;
            if (queuedFence)
            {
                queuedRabbitPreGravityFenceToken = 0;
                queuedRabbitPreGravityFenceBoard = null;
                queuedRabbitPreGravityFenceCells = new HashSet<Vector2Int>();
            }
            else
            {
                activeRabbitPreGravityFenceToken = 0;
                activeRabbitPreGravityFenceBoard = null;
                activeRabbitPreGravityFenceCells = new HashSet<Vector2Int>();
            }

            if (token > 0 && chessboard != null)
            {
                ReleaseRabbitPlacementReservations(chessboard, new List<int> { token });
            }
        }

        private void PromoteQueuedRabbitPreGravityFence()
        {
            int queuedToken = queuedRabbitPreGravityFenceToken;
            Chessboard queuedBoard = queuedRabbitPreGravityFenceBoard;
            HashSet<Vector2Int> queuedCells = queuedRabbitPreGravityFenceCells;
            if (queuedToken <= 0 || queuedBoard == null)
            {
                ReleaseRabbitPreGravityPlacementFence(queuedFence: true);
                return;
            }

            // The queued token is already active on Chessboard before the old
            // worker fence is released. Move ownership without changing its token.
            ReleaseRabbitPreGravityPlacementFence(queuedFence: false);
            activeRabbitPreGravityFenceToken = queuedToken;
            activeRabbitPreGravityFenceBoard = queuedBoard;
            activeRabbitPreGravityFenceCells = queuedCells ?? new HashSet<Vector2Int>();
            queuedRabbitPreGravityFenceToken = 0;
            queuedRabbitPreGravityFenceBoard = null;
            queuedRabbitPreGravityFenceCells = new HashSet<Vector2Int>();
        }

        private Dictionary<Vector2Int, GravitySourceVisual> CaptureRabbitGravitySourceVisuals(
            GridView gridView,
            List<MechanicBoardRuntime.PenguinGravityResult> rabbitResults)
        {
            var visuals = new Dictionary<Vector2Int, GravitySourceVisual>();
            if (gridView == null || rabbitResults == null)
            {
                return visuals;
            }

            for (int i = 0; i < rabbitResults.Count; i++)
            {
                MechanicBoardRuntime.PenguinGravityResult result = rabbitResults[i];
                var sourceCell = gridView.GetCellView(new Vector2Int(result.fromX, result.fromY));
                SpriteRenderer renderer = sourceCell != null ? sourceCell.GetBlockRenderer() : null;
                if (renderer == null || renderer.sprite == null || !renderer.enabled)
                {
                    continue;
                }

                visuals[new Vector2Int(result.fromX, result.fromY)] = new GravitySourceVisual
                {
                    sprite = renderer.sprite,
                    color = renderer.color,
                    scale = renderer.transform.localScale,
                    sortingLayerId = renderer.sortingLayerID,
                    sortingOrder = renderer.sortingOrder
                };
            }

            return visuals;
        }

        private bool SyncRabbitGravityOccupancyToChessboard(
            Chessboard chessboard,
            List<MechanicBoardRuntime.PenguinGravityResult> rabbitResults)
        {
            if (chessboard == null || Runtime?.cells == null)
            {
                return false;
            }

            if (rabbitResults == null || rabbitResults.Count == 0)
            {
                return true;
            }

            // Clear all sources first so multiple Rabbits in one column can land
            // on another Rabbit's former source cell in this same sync.
            for (int i = 0; i < rabbitResults.Count; i++)
            {
                MechanicBoardRuntime.PenguinGravityResult result = rabbitResults[i];
                chessboard.ClearCell(new Vector2Int(result.fromX, result.fromY));
            }

            bool synced = true;
            for (int i = 0; i < rabbitResults.Count; i++)
            {
                MechanicBoardRuntime.PenguinGravityResult result = rabbitResults[i];
                if (!chessboard.PlaceSingleBlockBySystem(
                    new Vector2Int(result.toX, result.toY),
                    MechanicProjectBlockMapper.CreateInvisibleOccupancyBlock()))
                {
                    synced = false;
                }
            }

            return synced;
        }

        private void ReleaseRabbitPlacementReservations(Chessboard chessboard, List<int> tokens)
        {
            if (chessboard == null || tokens == null)
            {
                return;
            }

            for (int i = 0; i < tokens.Count; i++)
            {
                int token = tokens[i];
                chessboard.ReleasePlacementReservation(token);
                if (token == activeRabbitPreGravityFenceToken && activeRabbitPreGravityFenceBoard == chessboard)
                {
                    activeRabbitPreGravityFenceToken = 0;
                    activeRabbitPreGravityFenceBoard = null;
                    activeRabbitPreGravityFenceCells.Clear();
                }

                if (token == queuedRabbitPreGravityFenceToken && queuedRabbitPreGravityFenceBoard == chessboard)
                {
                    queuedRabbitPreGravityFenceToken = 0;
                    queuedRabbitPreGravityFenceBoard = null;
                    queuedRabbitPreGravityFenceCells.Clear();
                }

                if (rabbitPlacementReservationTokens.TryGetValue(chessboard, out HashSet<int> activeTokens))
                {
                    activeTokens.Remove(token);
                    if (activeTokens.Count == 0)
                    {
                        rabbitPlacementReservationTokens.Remove(chessboard);
                    }
                }
            }
        }

        private void ReleaseRabbitPlacementReservationsExcept(Chessboard chessboard, int keepToken)
        {
            if (chessboard == null
                || !rabbitPlacementReservationTokens.TryGetValue(chessboard, out HashSet<int> activeTokens)
                || activeTokens == null)
            {
                return;
            }

            var tokensToRelease = new List<int>();
            foreach (int token in activeTokens)
            {
                if (token != keepToken)
                {
                    tokensToRelease.Add(token);
                }
            }

            ReleaseRabbitPlacementReservations(chessboard, tokensToRelease);
        }

        private void ReleaseAllRabbitPlacementReservations()
        {
            foreach (KeyValuePair<Chessboard, HashSet<int>> pair in rabbitPlacementReservationTokens)
            {
                if (pair.Key == null || pair.Value == null)
                {
                    continue;
                }

                foreach (int token in pair.Value)
                {
                    pair.Key.ReleasePlacementReservation(token);
                }
            }

            rabbitPlacementReservationTokens.Clear();
            activeRabbitPreGravityFenceToken = 0;
            activeRabbitPreGravityFenceBoard = null;
            activeRabbitPreGravityFenceCells.Clear();
            queuedRabbitPreGravityFenceToken = 0;
            queuedRabbitPreGravityFenceBoard = null;
            queuedRabbitPreGravityFenceCells.Clear();
        }

        private HashSet<Chessboard> SyncRuntimeForActiveRabbitPlacementReservations()
        {
            var synchronizedBoards = new HashSet<Chessboard>();
            if (Runtime?.cells == null || rabbitPlacementReservationTokens.Count == 0)
            {
                return synchronizedBoards;
            }

            var initializer = SceneInitializer.Instance;
            if (initializer?.Session?.Chessboards == null)
            {
                return synchronizedBoards;
            }

            GridView gridView = GetTargetGridView(initializer);
            if (gridView == null)
            {
                return synchronizedBoards;
            }

            foreach (KeyValuePair<Chessboard, HashSet<int>> pair in rabbitPlacementReservationTokens)
            {
                if (pair.Key == null
                    || pair.Value == null
                    || pair.Value.Count == 0
                    || !IsTargetChessboard(pair.Key, initializer))
                {
                    continue;
                }

                if (!SyncRuntimeBaseBlocksToChessboard(pair.Key, initializer.LevelConfig))
                {
                    continue;
                }

                gridView?.UpdateDirtyCells();
                synchronizedBoards.Add(pair.Key);
            }

            if (synchronizedBoards.Count > 0)
            {
                RefreshOverlay(initializer);
            }

            return synchronizedBoards;
        }

        private void ReleaseSyncedRabbitPlacementReservations(HashSet<Chessboard> synchronizedBoards)
        {
            if (synchronizedBoards == null || synchronizedBoards.Count == 0)
            {
                return;
            }

            foreach (Chessboard chessboard in synchronizedBoards)
            {
                if (chessboard != null
                    && rabbitPlacementReservationTokens.TryGetValue(chessboard, out HashSet<int> activeTokens))
                {
                    ReleaseRabbitPlacementReservations(chessboard, new List<int>(activeTokens));
                }
            }
        }

        private void PreviewPendingMechanicVisualStates()
        {
            if (overlayView == null)
            {
                return;
            }

            var requests = new List<MechanicAnimationRequest>();
            var pendingRequests = Runtime?.PeekAnimationRequests();
            if (pendingRequests != null)
            {
                for (int i = 0; i < pendingRequests.Count; i++)
                {
                    requests.Add(pendingRequests[i]);
                }
            }

            PruneObsoleteStateChangeRequests(requests);
            overlayView.PreviewVisualStateOverrides(requests);
        }

        private void PlayPendingMechanicAnimations(GridView gridView)
        {
            PlayPendingMechanicAnimations(gridView, null);
        }

        private IEnumerator PlayPendingMechanicAnimationsBeforeGravity(GridView gridView, int generation)
        {
            int completedAnimations = 0;
            void CompleteAnimation()
            {
                completedAnimations++;
            }

            int scheduledAnimations = PlayPendingMechanicAnimations(
                gridView,
                CompleteAnimation);

            while (generation == postClearMechanicUpdateGeneration)
            {
                // A clear can arrive while another mechanic is playing. Start its
                // animation in the same pre-gravity phase instead of leaving it
                // behind the longest animation in the current batch. The worker
                // still waits for all affected visuals before moving the board.
                if ((postClearMechanicUpdatePending || pendingJewelryBoxStateChangeAnimations.Count > 0)
                    && Runtime?.PeekAnimationRequests()?.Count > 0)
                {
                    scheduledAnimations += PlayPendingMechanicAnimations(
                        gridView,
                        CompleteAnimation);
                }

                if (completedAnimations >= scheduledAnimations)
                {
                    yield break;
                }

                yield return null;
            }
        }

        private IEnumerator WaitForBlockingCrystalPathAnimations(GridView gridView, int generation)
        {
            if (pendingGravityBlockedColumns.Count == 0)
            {
                yield break;
            }

            int completedAnimations = 0;
            int scheduledAnimations = 0;
            void CompleteAnimation()
            {
                completedAnimations++;
            }

            while (generation == postClearMechanicUpdateGeneration)
            {
                // Other mechanics may be hit while a crystal path is still
                // blocking gravity. Play those requests during this wait too.
                if (postClearMechanicUpdatePending
                    && Runtime?.PeekAnimationRequests()?.Count > 0)
                {
                    scheduledAnimations += PlayPendingMechanicAnimations(
                        gridView,
                        CompleteAnimation);
                }

                bool crystalStillBlocking = overlayView != null
                    && overlayView.HasBlockingCrystalPathAnimationInColumns(pendingGravityBlockedColumns);
                if (!crystalStillBlocking && completedAnimations >= scheduledAnimations)
                {
                    break;
                }

                yield return null;
            }

            pendingGravityBlockedColumns.Clear();
        }

        private int PlayPendingMechanicAnimations(
            GridView gridView,
            Action onAnimationComplete)
        {
            if (Runtime == null || gridView == null)
            {
                return 0;
            }

            var requests = new List<MechanicAnimationRequest>();
            requests.AddRange(Runtime.ConsumeAnimationRequests());
            if (requests == null || requests.Count == 0)
            {
                return 0;
            }

            PruneObsoleteStateChangeRequests(requests);

            if (!clearWaveTimingActive || clearWaveSecondsPerCell <= 0f)
            {
                return PlayMechanicAnimationRequests(
                    gridView,
                    requests,
                    onAnimationComplete);
            }

            var requestGroups = new SortedDictionary<float, List<MechanicAnimationRequest>>();
            foreach (MechanicAnimationRequest request in requests)
            {
                float waveDelay = GetMechanicClearWaveDelay(request);
                if (!requestGroups.TryGetValue(waveDelay, out List<MechanicAnimationRequest> group))
                {
                    group = new List<MechanicAnimationRequest>();
                    requestGroups.Add(waveDelay, group);
                }
                group.Add(request);
            }

            foreach (KeyValuePair<float, List<MechanicAnimationRequest>> pair in requestGroups)
            {
                if (pair.Key <= 0.0001f)
                {
                    PlayMechanicAnimationRequests(
                        gridView,
                        pair.Value,
                        onAnimationComplete);
                }
                else
                {
                    StartCoroutine(PlayMechanicAnimationRequestsDelayed(
                        pair.Key,
                        gridView,
                        pair.Value,
                        onAnimationComplete));
                }
            }

            return requests.Count;
        }

        private int PlayMechanicAnimationRequests(
            GridView gridView,
            List<MechanicAnimationRequest> requests,
            Action onAnimationComplete)
        {
            if (gridView == null || requests == null || requests.Count == 0)
            {
                return 0;
            }

            foreach (var request in requests)
            {
                PendingMechanicCollectionFly pendingFly = TakePendingMechanicCollectionFly(request);

                Func<Action, Action> wrapForCompletion = onComplete =>
                {
                    bool completed = false;
                    return () =>
                    {
                        if (completed)
                        {
                            return;
                        }

                        completed = true;
                        onComplete?.Invoke();
                        onAnimationComplete?.Invoke();
                    };
                };

                if (IsBirdNestScatterRequest(request))
                {
                    MechanicBoardRuntime.BirdNestScatterRequest scatterRequest = Runtime.TakeBirdNestScatterRequest(request.x, request.y);
                    Runtime.ResolveBirdNestScatterTargets(scatterRequest);
                    int nextScatterTarget = 0;

                    Action<string> playNextScatterCat = eventName =>
                    {
                        if ((eventName != "cat1" && eventName != "cat2" && eventName != "cat3")
                            || scatterRequest == null
                            || nextScatterTarget >= scatterRequest.targetCells.Count)
                        {
                            return;
                        }

                        Vector2Int target = scatterRequest.targetCells[nextScatterTarget++];
                        PlayBirdNestScatter(scatterRequest, new[] { target });
                    };

                    Action playScatterAfterNestDeath = () =>
                    {
                        if (scatterRequest == null || nextScatterTarget >= scatterRequest.targetCells.Count)
                        {
                            return;
                        }

                        var remainingTargets = new List<Vector2Int>();
                        while (nextScatterTarget < scatterRequest.targetCells.Count)
                        {
                            remainingTargets.Add(scatterRequest.targetCells[nextScatterTarget++]);
                        }

                        PlayBirdNestScatter(scatterRequest, remainingTargets);
                    };

                    if (overlayView != null)
                    {
                        overlayView.PlayAnimationRequest(
                            request,
                            wrapForCompletion(playScatterAfterNestDeath),
                            playNextScatterCat);
                    }
                    else
                    {
                        wrapForCompletion(playScatterAfterNestDeath)?.Invoke();
                    }

                    continue;
                }

                if (IsBlockGroupScatterRequest(request))
                {
                    MechanicBoardRuntime.BlockGroupScatterRequest scatterRequest = Runtime.TakeBlockGroupScatterRequest(request.x, request.y);
                    MechanicBoardRuntime scatterRuntime = Runtime;
                    int scatterGeneration = blockGroupScatterGeneration;
                    bool scatterStarted = false;
                    Action startBlockGroupScatter = () =>
                    {
                        if (scatterStarted || Runtime != scatterRuntime
                            || blockGroupScatterGeneration != scatterGeneration)
                        {
                            return;
                        }

                        scatterStarted = true;
                        PlayBlockGroupScatter(scatterRequest);
                    };

                    if (overlayView != null)
                    {
                        overlayView.PlayAnimationRequest(request, wrapForCompletion(null));
                        DOVirtual.DelayedCall(BlockGroupScatterStartDelay, () => startBlockGroupScatter());
                    }
                    else
                    {
                        wrapForCompletion(null)?.Invoke();
                        startBlockGroupScatter();
                    }

                    continue;
                }

                if (pendingFly != null)
                {
                    pendingFly.collectionAnimationStarted = true;
                    pendingFly.collectionAnimationOwner = overlayView;
                    bool flyStarted = false;
                    Action<Vector3?> playFly = startWorldPosition =>
                    {
                        if (flyStarted)
                        {
                            return;
                        }

                        flyStarted = true;
                        try
                        {
                            CollectAndPlayMechanicCollectionFly(
                                pendingFly.chessboard,
                                pendingFly.position,
                                pendingFly.block,
                                pendingFly.levelConfig,
                                pendingFly.session,
                                pendingFly.flyWorldScale,
                                startWorldPosition);
                        }
                        finally
                        {
                            CompletePendingGoalCollection(pendingFly);
                        }
                    };

                    bool isToasterFly = request.type == MechanicBlockTypes.MailBox;
                    bool isGiftBoxFly = request.type == MechanicBlockTypes.GiftBox;
                    Action<string> handleCollectionFlyEvent = eventName =>
                    {
                        bool isToasterEvent = isToasterFly && eventName == ToasterBreadFlyEventName;
                        bool isGiftBoxEvent = isGiftBoxFly && eventName == GiftBoxBearFlyEventName;
                        if (!isToasterEvent && !isGiftBoxEvent)
                        {
                            return;
                        }

                        string flyBoneName = isGiftBoxEvent
                            ? GiftBoxBearFlyBoneName
                            : ToasterBreadFlyBoneName;
                        Vector3? startWorldPosition = null;
                        if (overlayView != null
                            && overlayView.TryGetSpineBoneWorldPosition(
                                request.x,
                                request.y,
                                request.type,
                                flyBoneName,
                                out Vector3 boneWorldPosition))
                        {
                            startWorldPosition = boneWorldPosition;
                        }

                        playFly(startWorldPosition);
                    };

                    if (overlayView != null)
                    {
                        overlayView.PlayAnimationRequest(
                            request,
                            wrapForCompletion(() => playFly(null)),
                            isToasterFly || isGiftBoxFly ? handleCollectionFlyEvent : null,
                            isToasterFly ? ToasterBreadFlyEventName : null,
                            isToasterFly ? ToasterBreadFlyEventTime : -1f);
                    }
                    else
                    {
                        wrapForCompletion(() => playFly(null))?.Invoke();
                    }

                    continue;
                }

                if (IsGopherDirectCollectRequest(request) || IsPointerDirectCollectRequest(request))
                {
                    Action collectAfterAnimation = () =>
                    {
                        if (request.type == MechanicBlockTypes.Gopher)
                        {
                            CollectGopherTargetAfterDeath(request);
                        }
                        else
                        {
                            CollectPointerTargetAfterDeath(request);
                        }
                    };

                    if (overlayView != null)
                    {
                        overlayView.PlayAnimationRequest(request, wrapForCompletion(collectAfterAnimation));
                    }
                    else
                    {
                        wrapForCompletion(collectAfterAnimation)?.Invoke();
                    }

                    continue;
                }

                if (IsCurtainDeathRequest(request))
                {
                    Action removeCurtainAfterDeath = () =>
                    {
                        FinalizeCurtainRemoval(request, gridView);
                    };

                    if (overlayView != null)
                    {
                        overlayView.PlayAnimationRequest(request, wrapForCompletion(removeCurtainAfterDeath));
                    }
                    else
                    {
                        wrapForCompletion(removeCurtainAfterDeath)?.Invoke();
                    }

                    continue;
                }

                if (request.type == MechanicBlockTypes.JewelryBox
                    && request.action == MechanicAnimationAction.Hit
                    && pendingJewelryBoxUnlockAfterHit.Contains(request.position))
                {
                    Action unlockAfterHit = () => CompleteJewelryBoxHitAnimation(request.position, gridView);
                    if (overlayView != null)
                    {
                        overlayView.PlayAnimationRequest(request, wrapForCompletion(unlockAfterHit));
                    }
                    else
                    {
                        wrapForCompletion(unlockAfterHit)?.Invoke();
                    }

                    continue;
                }

                if (request.type == MechanicBlockTypes.JewelryBox
                    && request.action == MechanicAnimationAction.StateChanged
                    && pendingJewelryBoxStateChangeAnimations.Contains(request.position))
                {
                    Action finishStateChange = () => pendingJewelryBoxStateChangeAnimations.Remove(request.position);
                    if (overlayView != null)
                    {
                        overlayView.PlayAnimationRequest(request, wrapForCompletion(finishStateChange));
                    }
                    else
                    {
                        wrapForCompletion(finishStateChange)?.Invoke();
                    }

                    continue;
                }

                if (overlayView != null)
                {
                    overlayView.PlayAnimationRequest(request, wrapForCompletion(null));
                }
                else
                {
                    wrapForCompletion(null)?.Invoke();
                }
            }

            return requests.Count;
        }

        private void CompleteJewelryBoxHitAnimation(Vector2Int position, GridView gridView)
        {
            if (!pendingJewelryBoxUnlockAfterHit.Remove(position)
                || Runtime == null
                || !Runtime.IsInside(position.x, position.y)
                || Runtime.IsBaseInteractionBlocked(position.x, position.y))
            {
                return;
            }

            MechanicBlock block = Runtime.cells[position.x, position.y]?.baseBlock;
            if (block == null
                || block.type != MechanicBlockTypes.JewelryBox
                || block.variant != 2)
            {
                return;
            }

            if (!Runtime.ToggleJewelryBoxesAt(new HashSet<Vector2Int> { position }))
            {
                return;
            }

            pendingJewelryBoxStateChangeAnimations.Add(position);
            SceneInitializer initializer = SceneInitializer.Instance;
            Chessboard chessboard = GetTargetChessboard(initializer);
            if (chessboard != null)
            {
                SyncRuntimeBaseBlocksToChessboard(chessboard, initializer?.LevelConfig);
            }

            gridView?.UpdateDirtyCells();
            PreviewPendingMechanicVisualStates();
            RefreshOverlay(initializer);
        }

        private IEnumerator PlayMechanicAnimationRequestsDelayed(
            float delay,
            GridView gridView,
            List<MechanicAnimationRequest> requests,
            Action onAnimationComplete)
        {
            yield return new WaitForSeconds(delay);
            PlayMechanicAnimationRequests(
                gridView,
                requests,
                onAnimationComplete);
        }

        private float GetMechanicClearWaveDelay(MechanicAnimationRequest request)
        {
            if (request.type == MechanicBlockTypes.Gopher
                && request.action == MechanicAnimationAction.Relocate)
            {
                return 0f;
            }

            int waveX = request.hasWavePosition ? request.wavePosition.x : request.x;
            int waveY = request.hasWavePosition ? request.wavePosition.y : request.y;
            int minimumDistance = int.MaxValue;
            if (clearWaveRows.Contains(waveY))
            {
                int originX = hasClearWavePlacedPosition
                    ? clearWavePlacedPosition.x
                    : MechanicBoardFactory.BoardWidth / 2;
                minimumDistance = Mathf.Min(minimumDistance, Mathf.Abs(waveX - originX));
            }

            if (clearWaveColumns.Contains(waveX))
            {
                int originY = hasClearWavePlacedPosition
                    ? clearWavePlacedPosition.y
                    : MechanicBoardFactory.BoardHeight / 2;
                minimumDistance = Mathf.Min(minimumDistance, Mathf.Abs(waveY - originY));
            }

            return minimumDistance == int.MaxValue
                ? 0f
                : minimumDistance * clearWaveSecondsPerCell;
        }

        private static void PruneObsoleteStateChangeRequests(List<MechanicAnimationRequest> requests)
        {
            if (requests == null || requests.Count <= 1)
            {
                return;
            }

            var terminalKeys = new HashSet<string>();
            for (int i = requests.Count - 1; i >= 0; i--)
            {
                var request = requests[i];
                string key = MakeAnimationPruneKey(request);
                if (terminalKeys.Contains(key) && IsNonTerminalStateChangeRequest(request))
                {
                    requests.RemoveAt(i);
                    continue;
                }

                if (IsTerminalStateChangeRequest(request))
                {
                    terminalKeys.Add(key);
                }
            }
        }

        private static bool IsNonTerminalStateChangeRequest(MechanicAnimationRequest request)
        {
            return request.action == MechanicAnimationAction.StateChanged && !request.removeAfterAnimation;
        }

        private static bool IsTerminalStateChangeRequest(MechanicAnimationRequest request)
        {
            return request.removeAfterAnimation
                && (request.action == MechanicAnimationAction.StateChanged || request.action == MechanicAnimationAction.Die);
        }

        private static string MakeAnimationPruneKey(MechanicAnimationRequest request)
        {
            if (request.type == MechanicBlockTypes.Gopher && request.ownerId > 0)
            {
                return $"{request.type}:owner:{request.ownerId}";
            }

            return $"{request.type}:{request.x}:{request.y}";
        }

        private bool IsCurtainDeathRequest(MechanicAnimationRequest request)
        {
            return request.type == MechanicBlockTypes.Curtain
                && request.action == MechanicAnimationAction.Die
                && request.removeAfterAnimation
                && request.ownerId > 0;
        }

        private void FinalizeCurtainRemoval(MechanicAnimationRequest request, GridView gridView)
        {
            // Remove renderer ownership explicitly before the runtime entity is
            // released. Refresh/pruning remains a safety net, but no longer has
            // to infer which completed curtain/fly Spine objects should vanish.
            overlayView?.RemoveCurtainVisuals(request.x, request.y, request.ownerId);
            Runtime?.FinalizeCurtainRemoval(request.ownerId);

            var initializer = SceneInitializer.Instance;
            Chessboard chessboard = null;
            if (initializer?.Session?.Chessboards != null
                && targetChessboardIndex >= 0
                && targetChessboardIndex < initializer.Session.Chessboards.Count)
            {
                chessboard = initializer.Session.Chessboards[targetChessboardIndex];
            }

            if (chessboard != null)
            {
                SyncRuntimeBaseBlocksToChessboard(chessboard, initializer?.LevelConfig);
            }

            gridView?.UpdateDirtyCells();
            RefreshOverlay(initializer);
        }

        private bool IsBirdNestScatterRequest(MechanicAnimationRequest request)
        {
            return request.type == MechanicBlockTypes.BirdNest
                && request.action == MechanicAnimationAction.Die
                && request.removeAfterAnimation
                && request.hp > 0
                && request.toHp == 0;
        }

        private bool IsBlockGroupScatterRequest(MechanicAnimationRequest request)
        {
            return request.type == MechanicBlockTypes.BlockGroup
                && request.action == MechanicAnimationAction.Hit
                && request.removeAfterAnimation;
        }

        private void PlayBirdNestScatter(
            MechanicBoardRuntime.BirdNestScatterRequest scatterRequest,
            IReadOnlyList<Vector2Int> targetCells = null)
        {
            if (scatterRequest == null)
            {
                Debug.LogWarning("[MechanicPreviewBridge] BirdNest scatter skipped because its request was null.");
                return;
            }

            if (targetCells == null)
            {
                Runtime?.ResolveBirdNestScatterTargets(scatterRequest);
                targetCells = scatterRequest.targetCells;
            }

            if (targetCells == null || targetCells.Count == 0)
            {
                Debug.LogWarning("[MechanicPreviewBridge] BirdNest scatter skipped because no target cells were available.");
                return;
            }

            var initializer = SceneInitializer.Instance;
            Chessboard chessboard = null;
            if (initializer?.Session?.Chessboards != null
                && targetChessboardIndex >= 0
                && targetChessboardIndex < initializer.Session.Chessboards.Count)
            {
                chessboard = initializer.Session.Chessboards[targetChessboardIndex];
            }

            GridView gridView = GetTargetGridView(initializer);
            var catBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.BirdNest, 1);
            catBlock.hp = 0;
            catBlock.state = 0;
            catBlock.variant = 1;
            catBlock.visualVariant = 1;
            var catVisual = MechanicVisualResolver.Resolve(visualRegistry, catBlock, MechanicVisualPurpose.Board);

            void PlaceCats(IReadOnlyList<Vector2Int> positions)
            {
                Runtime?.PlaceBirdNestChildren(positions);
                if (chessboard != null)
                {
                    SyncRuntimeBaseBlocksToChessboard(chessboard, initializer?.LevelConfig);
                }

                gridView?.UpdateDirtyCells();
                RefreshOverlay(initializer);
            }

            if (overlayView == null)
            {
                Debug.LogWarning("[MechanicPreviewBridge] BirdNest scatter placed cats without animation because overlayView is null.");
                PlaceCats(scatterRequest.targetCells);
                return;
            }

            overlayView.PlayBoardScatterSpines(
                scatterRequest.sourceX,
                scatterRequest.sourceY,
                scatterRequest.sourceWidth,
                scatterRequest.sourceHeight,
                targetCells,
                catBlock,
                catVisual.previewTipAnimation,
                catVisual.relocateAnimation,
                catVisual.fallLandAnimation,
                catVisual.idleAnimation,
                PlaceCats,
                null);
        }

        private void ReservePendingBlockGroupScatterTargets(Chessboard chessboard)
        {
            if (Runtime == null || chessboard == null) return;
            foreach (var request in Runtime.PendingBlockGroupScatterRequests)
                ReserveBlockGroupScatterTargets(request, chessboard);
        }

        private void RecoverBlockGroupScatterReservations()
        {
            if (blockGroupScatterReservations.Count == 0 || Runtime == null) return;
            var initializer = SceneInitializer.Instance;
            foreach (var pair in new List<KeyValuePair<MechanicBoardRuntime.BlockGroupScatterRequest, BlockGroupScatterReservation>>(blockGroupScatterReservations))
            {
                Runtime.PlaceBlockGroupChildren(pair.Key.targetCells, pair.Key.blockVariants);
                if (SyncRuntimeBaseBlocksToChessboard(pair.Value.board, initializer?.LevelConfig))
                    ReleaseBlockGroupScatterReservation(pair.Key);
            }
            GetTargetGridView(initializer)?.UpdateDirtyCells();
            RefreshOverlay(initializer);
        }

        private void ReserveBlockGroupScatterTargets(MechanicBoardRuntime.BlockGroupScatterRequest request, Chessboard chessboard)
        {
            if (Runtime == null || request == null || chessboard == null
                || blockGroupScatterReservations.ContainsKey(request)) return;
            Runtime.ResolveBlockGroupScatterTargets(request);
            if (request.targetCells.Count == 0) return;
            int token = chessboard.ReservePlacementCells(request.targetCells);
            if (token > 0) blockGroupScatterReservations.Add(request, new BlockGroupScatterReservation(chessboard, token));
        }

        private void ReleaseBlockGroupScatterReservation(MechanicBoardRuntime.BlockGroupScatterRequest request)
        {
            if (request == null || !blockGroupScatterReservations.TryGetValue(request, out var reservation)) return;
            reservation.board?.ReleasePlacementReservation(reservation.token);
            Runtime?.ReleaseBlockGroupScatterTargets(request);
            blockGroupScatterReservations.Remove(request);
        }

        private void ReleaseAllBlockGroupScatterReservations()
        {
            foreach (var reservation in blockGroupScatterReservations.Values)
                reservation.board?.ReleasePlacementReservation(reservation.token);
            blockGroupScatterReservations.Clear();
        }

        private void FinalizeBlockGroupScatterReservationsOnDestroy()
        {
            if (blockGroupScatterReservations.Count == 0) return;
            // No scatter animation can survive this component. If a final native
            // sync failed, abandon those flights and remove their reservations
            // so a surviving chessboard cannot remain blocked indefinitely.
            foreach (var pair in blockGroupScatterReservations)
            {
                pair.Value.board?.ReleasePlacementReservation(pair.Value.token);
                Runtime?.ReleaseBlockGroupScatterTargets(pair.Key);
            }
            blockGroupScatterReservations.Clear();
        }

        private void PlayBlockGroupScatter(MechanicBoardRuntime.BlockGroupScatterRequest scatterRequest)
        {
            if (scatterRequest != null && !blockGroupScatterReservations.ContainsKey(scatterRequest))
                ReserveBlockGroupScatterTargets(scatterRequest, GetTargetChessboard(SceneInitializer.Instance));
            if (scatterRequest == null || scatterRequest.targetCells.Count == 0)
            {
                Debug.LogWarning("[MechanicPreviewBridge] BlockGroup scatter skipped because no target cells were available.");
                return;
            }

            var initializer = SceneInitializer.Instance;
            Chessboard chessboard = null;
            if (initializer?.Session?.Chessboards != null
                && targetChessboardIndex >= 0
                && targetChessboardIndex < initializer.Session.Chessboards.Count)
            {
                chessboard = initializer.Session.Chessboards[targetChessboardIndex];
            }

            GridView gridView = GetTargetGridView(initializer);
            MechanicBoardRuntime scatterRuntime = Runtime;
            int scatterGeneration = blockGroupScatterGeneration;

            void PlaceBlocks(IReadOnlyList<Vector2Int> positions)
            {
                if (Runtime != scatterRuntime || blockGroupScatterGeneration != scatterGeneration
                    || GetTargetChessboard(SceneInitializer.Instance) != chessboard) return;
                Runtime?.PlaceBlockGroupChildren(positions, scatterRequest.blockVariants);
                bool synced = false;
                if (chessboard != null)
                {
                    synced = SyncRuntimeBaseBlocksToChessboard(chessboard, initializer?.LevelConfig);
                }

                gridView?.UpdateDirtyCells();
                RefreshOverlay(initializer);
                if (synced)
                {
                    ReleaseBlockGroupScatterReservation(scatterRequest);
                    initializer?.Session?.ClearMatchesCreatedByBlockGroup(chessboard, positions);
                }
            }

            if (overlayView == null)
            {
                Debug.LogWarning("[MechanicPreviewBridge] BlockGroup scatter placed blocks without animation because overlayView is null.");
                PlaceBlocks(scatterRequest.targetCells);
                return;
            }

            var blockGroup = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.BlockGroup, 1);
            var blockGroupVisual = MechanicVisualResolver.Resolve(visualRegistry, blockGroup, MechanicVisualPurpose.Board);
            overlayView.PlayBlockGroupScatter(
                scatterRequest.sourceX,
                scatterRequest.sourceY,
                scatterRequest.sourceWidth,
                scatterRequest.sourceHeight,
                scatterRequest.targetCells,
                scatterRequest.blockVariants,
                blockGroupVisual.landAnimation,
                scatterRequest.clockwise ? "fly2" : "fly1",
                scatterRequest.clockwise,
                PlaceBlocks,
                null);
        }

        private bool IsGopherDirectCollectRequest(MechanicAnimationRequest request)
        {
            return request.type == MechanicBlockTypes.Gopher
                && request.action == MechanicAnimationAction.Die
                && request.removeAfterAnimation;
        }

        private bool IsPointerDirectCollectRequest(MechanicAnimationRequest request)
        {
            return request.type == MechanicBlockTypes.Pointer
                && request.action == MechanicAnimationAction.Die
                && request.removeAfterAnimation;
        }

        private void CollectGopherTargetAfterDeath(MechanicAnimationRequest request)
        {
            var initializer = SceneInitializer.Instance;
            int variant = request.fromVariant > 0 ? request.fromVariant : request.variant;
            MechanicBlock gopherTarget = MechanicBlockDefs.CreateRuntimeBlock(request.type, variant);
            gopherTarget.hp = request.hp;
            gopherTarget.state = request.state;
            gopherTarget.visualVariant = variant;

            Runtime?.Targets.Collect(gopherTarget.type, gopherTarget.variant);
            CollectMechanicTargetWithoutFly(gopherTarget, initializer?.LevelConfig, initializer?.Session);
        }

        private void CollectPointerTargetAfterDeath(MechanicAnimationRequest request)
        {
            var initializer = SceneInitializer.Instance;
            MechanicBlock pointerTarget = MechanicBlockDefs.CreateRuntimeBlock(request.type, 1);
            pointerTarget.hp = request.hp;
            pointerTarget.state = request.state;
            pointerTarget.visualVariant = 1;
            CollectMechanicTargetWithoutFly(pointerTarget, initializer?.LevelConfig, initializer?.Session);
        }

        private void QueueMechanicCollectionFlyAfterDie(
            Chessboard chessboard,
            Vector2Int position,
            MechanicBlock block,
            LevelConfig levelConfig,
            GameSession session)
        {
            if (chessboard == null || block == null)
            {
                return;
            }

            Vector3? flyWorldScale = null;
            if (overlayView != null && overlayView.TryGetSpineVisualScale(position.x, position.y, block.type, out Vector3 sourceScale))
            {
                flyWorldScale = sourceScale;
            }

            var pending = new PendingMechanicCollectionFly
            {
                chessboard = chessboard,
                position = position,
                block = block.Clone(),
                levelConfig = levelConfig,
                session = session,
                flyWorldScale = flyWorldScale
            };
            if (session?.CollectionTracker != null)
            {
                MechanicTargetBinding binding = FindTargetBinding(block.type, NormalizeCollectionTargetVariant(block.type, block.variant));
                string targetId = ResolveTargetBlockTypeId(levelConfig, block.type, block.variant, binding);
                var progress = session.CollectionTracker.GetProgress(targetId);
                if (progress.required > progress.current)
                {
                    pending.goalSettlementToken = session.BeginPendingGoalCollection();
                    if (pending.goalSettlementToken != 0) unsettledGoalCollections.Add(pending);
                }
            }
            pendingMechanicCollectionFlys.Add(pending);
            if (Application.isPlaying && goalSettlementWatchCoroutine == null && unsettledGoalCollections.Count > 0)
                goalSettlementWatchCoroutine = StartCoroutine(WatchPendingGoalCollections());
        }

        private void CompletePendingGoalCollection(PendingMechanicCollectionFly pending)
        {
            if (pending == null || !unsettledGoalCollections.Remove(pending)) return;
            int token = pending.goalSettlementToken;
            pending.goalSettlementToken = 0;
            // Remove ownership before notifying the session: a real win/loss
            // can synchronously disable or destroy this bridge.
            pending.session?.CompletePendingGoalCollection(token);
        }

        private void CancelPendingGoalCollections()
        {
            if (goalSettlementWatchCoroutine != null)
            {
                StopCoroutine(goalSettlementWatchCoroutine);
                goalSettlementWatchCoroutine = null;
            }
            var pending = new List<PendingMechanicCollectionFly>(unsettledGoalCollections);
            foreach (var collection in pending) CompletePendingGoalCollection(collection);
        }

        private IEnumerator WatchPendingGoalCollections()
        {
            while (unsettledGoalCollections.Count > 0)
            {
                yield return null;
                var pending = new List<PendingMechanicCollectionFly>(unsettledGoalCollections);
                foreach (var collection in pending)
                {
                    if (collection.session == null || collection.session.State == GameState.GameOver || collection.session.State == GameState.Win
                        || (!collection.collectionAnimationStarted
                            && !postClearMechanicUpdateScheduled && !postClearMechanicUpdatePending)
                        || (collection.collectionAnimationStarted
                            && (collection.collectionAnimationOwner == null || !collection.collectionAnimationOwner.isActiveAndEnabled)))
                    {
                        // A canceled worker or destroyed/disabled animation
                        // owner cannot finish its callback. Release its token
                        // without inventing collection or leaving the last move
                        // permanently open.
                        CompletePendingGoalCollection(collection);
                    }
                }
            }
            goalSettlementWatchCoroutine = null;
        }

        private void PlayCollectedPenguinAfterFall(
            Chessboard chessboard,
            Vector2Int position,
            MechanicBlock penguin,
            LevelConfig levelConfig,
            GameSession session)
        {
            if (penguin == null)
            {
                return;
            }

            int variant = penguin.visualVariant > 0 ? penguin.visualVariant : penguin.variant;
            QueueMechanicCollectionFlyAfterDie(chessboard, position, penguin, levelConfig, session);

            var request = new MechanicAnimationRequest
            {
                type = penguin.type,
                variant = variant,
                fromVariant = variant,
                toVariant = variant,
                hp = penguin.hp,
                toHp = penguin.hp,
                state = penguin.state,
                toState = penguin.state,
                x = position.x,
                y = position.y,
                position = position,
                width = 1,
                height = 1,
                removeAfterAnimation = true,
                action = MechanicAnimationAction.Die
            };

            PendingMechanicCollectionFly pendingFly = TakePendingMechanicCollectionFly(request);
            if (pendingFly != null)
            {
                pendingFly.collectionAnimationStarted = true;
                pendingFly.collectionAnimationOwner = overlayView;
            }
            Action playFly = () =>
            {
                if (pendingFly == null)
                {
                    return;
                }

                try
                {
                    CollectAndPlayMechanicCollectionFly(
                        pendingFly.chessboard,
                        pendingFly.position,
                        pendingFly.block,
                        pendingFly.levelConfig,
                        pendingFly.session,
                        pendingFly.flyWorldScale);
                }
                finally
                {
                    CompletePendingGoalCollection(pendingFly);
                }
            };

            if (overlayView != null)
            {
                overlayView.PlayAnimationRequest(request, playFly);
            }
            else
            {
                playFly();
            }
        }

        private PendingMechanicCollectionFly TakePendingMechanicCollectionFly(MechanicAnimationRequest request)
        {
            for (int i = 0; i < pendingMechanicCollectionFlys.Count; i++)
            {
                PendingMechanicCollectionFly pending = pendingMechanicCollectionFlys[i];
                if (pending == null || pending.block == null)
                {
                    continue;
                }

                int pendingVariant = pending.block.visualVariant > 0 ? pending.block.visualVariant : pending.block.variant;
                if (pending.position.x == request.x
                    && pending.position.y == request.y
                    && pending.block.type == request.type
                    && pendingVariant == request.fromVariant)
                {
                    pendingMechanicCollectionFlys.RemoveAt(i);
                    return pending;
                }
            }

            return null;
        }

        private void CancelGravitySpriteFallVisuals()
        {
            Sequence sequence = activeGravitySpriteFallSequence;
            activeGravitySpriteFallSequence = null;
            if (sequence != null && sequence.IsActive())
            {
                sequence.Kill(complete: false);
            }

            var movingObjects = new List<GameObject>(activeGravitySpriteFallObjects);
            for (int i = 0; i < movingObjects.Count; i++)
            {
                GameObject moving = movingObjects[i];
                if (moving == null || !activeGravitySpriteFallObjects.Remove(moving))
                {
                    continue;
                }

                moving.transform.DOKill(complete: false);
                SpriteRenderer renderer = moving.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
                moving.SetActive(false);
                Destroy(moving);
            }
        }

        private void RemoveGravitySpriteFallVisual(GameObject moving)
        {
            if (moving == null || !activeGravitySpriteFallObjects.Remove(moving))
            {
                return;
            }

            SpriteRenderer renderer = moving.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
            moving.SetActive(false);
            Destroy(moving);
        }

        private IEnumerator PlayGravityTweens(
            GridView gridView,
            List<MechanicBoardRuntime.PenguinGravityResult> results,
            Chessboard chessboard,
            LevelConfig levelConfig,
            GameSession session,
            Dictionary<Vector2Int, GravitySourceVisual> rabbitSourceVisuals)
        {
            if (gridView == null || results == null || results.Count == 0)
            {
                yield break;
            }

            Sequence sequence = DOTween.Sequence();
            activeGravitySpriteFallSequence = sequence;
            bool hasVisual = false;
            bool hasSpriteTween = false;
            int pendingSpineFalls = 0;
            foreach (var result in results)
            {
                int distance = Mathf.Abs(result.fromY - result.toY);
                MechanicBlock gravityBlock = MechanicBlockDefs.CreateRuntimeBlock(result.type, result.variant);
                if (distance <= 0)
                {
                    if (result.collected)
                    {
                        PlayCollectedPenguinAfterFall(
                            chessboard,
                            new Vector2Int(result.toX, result.toY),
                            gravityBlock,
                            levelConfig,
                            session);
                        hasVisual = true;
                    }

                    continue;
                }

                float duration = Mathf.Max(gravityMinDuration, distance * gravitySecondsPerCell);
                CellView sourceCell = gridView.GetCellView(new Vector2Int(result.fromX, result.fromY));
                SpriteRenderer sourceRenderer = sourceCell != null ? sourceCell.GetBlockRenderer() : null;
                GravitySourceVisual capturedRabbitVisual = default;
                bool hasCapturedRabbitSprite = result.type == MechanicBlockTypes.Rabbit
                    && rabbitSourceVisuals != null
                    && rabbitSourceVisuals.TryGetValue(new Vector2Int(result.fromX, result.fromY), out capturedRabbitVisual)
                    && capturedRabbitVisual.sprite != null;
                pendingSpineFalls++;
                if (overlayView != null
                    && overlayView.PlayGravityFall(
                        result.fromX,
                        result.fromY,
                        result.toX,
                        result.toY,
                        gravityBlock,
                        duration,
                        !result.collected,
                        result.collected,
                        completedScale =>
                        {
                            try
                            {
                                if (result.collected)
                                {
                                    CollectAndPlayMechanicCollectionFly(
                                        chessboard,
                                        new Vector2Int(result.toX, result.toY),
                                        gravityBlock,
                                        levelConfig,
                                        session,
                                        completedScale);
                                }
                            }
                            finally
                            {
                                if (pendingSpineFalls > 0)
                                {
                                    pendingSpineFalls--;
                                }
                            }
                        },
                        () =>
                        {
                            if (pendingSpineFalls > 0)
                            {
                                pendingSpineFalls--;
                            }
                        }))
                {
                    if (sourceRenderer != null)
                    {
                        sourceRenderer.enabled = false;
                    }

                    hasVisual = true;
                    continue;
                }
                pendingSpineFalls--;

                if (!hasCapturedRabbitSprite
                    && (sourceRenderer == null || sourceRenderer.sprite == null || !sourceRenderer.enabled))
                {
                    if (result.collected)
                    {
                        PlayCollectedPenguinAfterFall(
                            chessboard,
                            new Vector2Int(result.toX, result.toY),
                            gravityBlock,
                            levelConfig,
                            session);
                        hasVisual = true;
                    }

                    continue;
                }

                GameObject moving = new GameObject($"MechanicGravity_{result.type}_{result.variant}");
                activeGravitySpriteFallObjects.Add(moving);
                moving.transform.SetParent(gridView.transform, false);
                moving.transform.localPosition = gridView.GetCellWorldPosition(result.fromX, result.fromY);
                moving.transform.localScale = hasCapturedRabbitSprite
                    ? capturedRabbitVisual.scale
                    : sourceRenderer.transform.localScale;

                SpriteRenderer movingRenderer = moving.AddComponent<SpriteRenderer>();
                movingRenderer.sprite = hasCapturedRabbitSprite ? capturedRabbitVisual.sprite : sourceRenderer.sprite;
                movingRenderer.color = hasCapturedRabbitSprite ? capturedRabbitVisual.color : sourceRenderer.color;
                movingRenderer.sortingLayerID = hasCapturedRabbitSprite ? capturedRabbitVisual.sortingLayerId : sourceRenderer.sortingLayerID;
                movingRenderer.sortingOrder = GameplaySortingOrders.Movement;

                if (sourceRenderer != null)
                {
                    sourceRenderer.enabled = false;
                }

                Tween tween = moving.transform
                    .DOLocalMove(gridView.GetCellWorldPosition(result.toX, result.toY), duration)
                    .SetEase(Ease.Linear)
                    .OnComplete(() =>
                    {
                        RemoveGravitySpriteFallVisual(moving);
                        if (result.collected)
                        {
                            PlayCollectedPenguinAfterFall(
                                chessboard,
                                new Vector2Int(result.toX, result.toY),
                                gravityBlock,
                                levelConfig,
                                session);
                        }
                    })
                    .OnKill(() => RemoveGravitySpriteFallVisual(moving));

                sequence.Join(tween);
                hasVisual = true;
                hasSpriteTween = true;
            }

            if (!hasVisual)
            {
                sequence.Kill();
                if (activeGravitySpriteFallSequence == sequence)
                {
                    activeGravitySpriteFallSequence = null;
                }

                yield break;
            }

            if (hasSpriteTween && sequence.IsActive())
            {
                yield return sequence.WaitForCompletion();
            }
            else
            {
                sequence.Kill();
            }

            if (activeGravitySpriteFallSequence == sequence)
            {
                activeGravitySpriteFallSequence = null;
            }

            while (pendingSpineFalls > 0)
            {
                yield return null;
            }
        }

        private bool IsTargetChessboard(Chessboard chessboard, SceneInitializer initializer)
        {
            return chessboard != null
                && initializer?.Session?.Chessboards != null
                && targetChessboardIndex >= 0
                && targetChessboardIndex < initializer.Session.Chessboards.Count
                && chessboard == initializer.Session.Chessboards[targetChessboardIndex];
        }

        private Chessboard GetTargetChessboard(SceneInitializer initializer)
        {
            if (initializer?.Session?.Chessboards == null
                || targetChessboardIndex < 0
                || targetChessboardIndex >= initializer.Session.Chessboards.Count)
            {
                return null;
            }

            return initializer.Session.Chessboards[targetChessboardIndex];
        }

        private bool TrySynchronizeRuntimeToChessboard(Chessboard chessboard, SceneInitializer initializer)
        {
            if (!IsTargetChessboard(chessboard, initializer) || Runtime?.cells == null)
            {
                return false;
            }

            GridView gridView = GetTargetGridView(initializer);
            if (gridView == null || !SyncRuntimeBaseBlocksToChessboard(chessboard, initializer.LevelConfig))
            {
                return false;
            }

            gridView.UpdateDirtyCells();
            RefreshOverlay(initializer);
            return true;
        }

        private void ReleaseRabbitPlacementReservationsForBoard(Chessboard chessboard)
        {
            if (chessboard != null
                && rabbitPlacementReservationTokens.TryGetValue(chessboard, out HashSet<int> activeTokens))
            {
                ReleaseRabbitPlacementReservations(chessboard, new List<int>(activeTokens));
            }
        }

        private GridView GetTargetGridView(SceneInitializer initializer)
        {
            if (initializer?.Session?.Chessboards == null || targetChessboardIndex < 0 || targetChessboardIndex >= initializer.Session.Chessboards.Count)
            {
                return null;
            }

            return FindGridViewForChessboard(initializer, initializer.Session.Chessboards[targetChessboardIndex]);
        }

        private bool SyncRuntimeBaseBlocksToChessboard(Chessboard chessboard, LevelConfig levelConfig)
        {
            if (Runtime?.cells == null || chessboard == null)
            {
                return false;
            }

            chessboard.Clear();
            bool fullySynced = true;
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    MechanicBlock mechanicBlock = Runtime.GetBaseBlockForBoardPosition(x, y);
                    if (mechanicBlock == null)
                    {
                        continue;
                    }

                    var multiCellEntity = Runtime.GetMultiCellOwnerAt(x, y);
                    bool useInvisibleOccupancy = multiCellEntity != null && !multiCellEntity.isOverlay
                        || (Runtime.cells[x, y] != null && Runtime.cells[x, y].HasCrystalPath && MechanicBlockTypes.IsCrystal(mechanicBlock.type))
                        || MechanicVisualResolver.HasBoardSpineVisual(visualRegistry, mechanicBlock);
                    Block block = useInvisibleOccupancy
                        ? MechanicProjectBlockMapper.CreateInvisibleOccupancyBlock()
                        : CreateProjectBlockFromRuntime(levelConfig, visualRegistry, mechanicBlock);
                    if (block.IsValid)
                    {
                        if (!chessboard.PlaceSingleBlockBySystem(new Vector2Int(x, y), block))
                        {
                            fullySynced = false;
                        }
                    }
                    else
                    {
                        fullySynced = false;
                    }
                }
            }

            Runtime.ClearPendingNativeClearSuppression();
            return fullySynced;
        }

        private static Block CreateProjectBlockFromRuntime(LevelConfig levelConfig, MechanicVisualRegistry visualRegistry, MechanicBlock mechanicBlock)
        {
            if (mechanicBlock == null)
            {
                return default;
            }

            if (!string.IsNullOrEmpty(mechanicBlock.projectBlockTypeId))
            {
                BlockTypeData blockType = levelConfig?.BlockTypeCollection?.GetType(mechanicBlock.projectBlockTypeId);
                if (blockType != null)
                {
                    return new Block(blockType);
                }

                Debug.LogWarning($"[MechanicPreviewBridge] Runtime project BlockTypeId '{mechanicBlock.projectBlockTypeId}' was not found; fallback to mechanic type={mechanicBlock.type}, variant={mechanicBlock.variant}.");
            }

            return MechanicProjectBlockMapper.CreateProjectBoardBlock(levelConfig, visualRegistry, mechanicBlock);
        }

        private void OnDestroy()
        {
            CancelPendingGoalCollections();
            blockGroupScatterGeneration++;
            RecoverBlockGroupScatterReservations();
            FinalizeBlockGroupScatterReservationsOnDestroy();
            StopCommandLineLevelWatcher();
            UnbindEvents();
            deferRabbitReservationReleaseDuringDisableRecovery = true;
            try
            {
                StopPostClearMechanicUpdateWorker();
            }
            finally
            {
                deferRabbitReservationReleaseDuringDisableRecovery = false;
                // If OnDisable could not resolve and synchronize the owning
                // board, leave its native reservations in place. The board
                // clears them on Initialize; releasing here could reopen an
                // empty rabbit destination during teardown.
                rabbitPlacementReservationTokens.Clear();
            }
        }

        private string LoadJsonText()
        {
            string commandLinePath = GetCommandLineArgumentValue(MechanicLevelArgumentName);
            if (!string.IsNullOrWhiteSpace(commandLinePath))
            {
                if (File.Exists(commandLinePath))
                {
                    Debug.Log($"[MechanicPreviewBridge] Loading mechanic level from command line: {commandLinePath}");
                    try
                    {
                        commandLineLevelPath = commandLinePath;
                        commandLineLevelLastWriteUtc = File.GetLastWriteTimeUtc(commandLinePath);
                        return File.ReadAllText(commandLinePath);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[MechanicPreviewBridge] Failed to read command line mechanic level file: {ex.Message}");
                        return string.Empty;
                    }
                }

                Debug.LogError($"[MechanicPreviewBridge] Command line mechanic level file was not found: {commandLinePath}");
                return string.Empty;
            }

            string externalJson = Manager.ConfigManager.Instance != null
                ? Manager.ConfigManager.Instance.ExternalPreviewJson
                : null;
            if (IsLegacyMechanicJson(externalJson))
            {
                return externalJson;
            }

            // 允许 LevelConfig Inspector 直接保存一份完整 legacy 特殊关卡 JSON；当
            // 中台没有粘贴输入时，本地 PlayMode 与中台仍使用完全相同的 bridge 路径。
            string embeddedJson = SceneInitializer.Instance?.LevelConfig?.SpecialMechanicJson;
            if (IsLegacyMechanicJson(embeddedJson))
            {
                return embeddedJson;
            }

            if (mechanicLevelJson != null)
            {
                return mechanicLevelJson.text;
            }

            TextAsset asset = Resources.Load<TextAsset>(resourcesLevelPath);
            return asset != null ? asset.text : string.Empty;
        }

        /// <summary>
        /// 判断中台粘贴的是否为客户端机制 JSON（board 为二维单元数组）。
        /// 现代 board 对象 envelope 仍由 ExternalPreviewConfigAdapter 处理。
        /// </summary>
        public static bool IsLegacyMechanicJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;

            int boardIndex = json.IndexOf("\"board\"", StringComparison.OrdinalIgnoreCase);
            if (boardIndex < 0) return false;

            int colonIndex = json.IndexOf(':', boardIndex + 7);
            if (colonIndex < 0) return false;

            for (int i = colonIndex + 1; i < json.Length; i++)
            {
                char c = json[i];
                if (char.IsWhiteSpace(c)) continue;
                return c == '[';
            }

            return false;
        }

        private void StartCommandLineLevelWatcher()
        {
            StopCommandLineLevelWatcher();
            if (!watchCommandLineLevelFile || string.IsNullOrWhiteSpace(commandLineLevelPath))
            {
                return;
            }

            commandLineLevelWatchCoroutine = StartCoroutine(WatchCommandLineLevelFile());
        }

        private void StopCommandLineLevelWatcher()
        {
            if (commandLineLevelWatchCoroutine == null)
            {
                return;
            }

            StopCoroutine(commandLineLevelWatchCoroutine);
            commandLineLevelWatchCoroutine = null;
        }

        private IEnumerator WatchCommandLineLevelFile()
        {
            WaitForSecondsRealtime wait = new WaitForSecondsRealtime(Mathf.Max(0.1f, commandLineLevelPollInterval));
            while (!string.IsNullOrWhiteSpace(commandLineLevelPath))
            {
                yield return wait;

                if (!File.Exists(commandLineLevelPath))
                {
                    continue;
                }

                DateTime lastWriteUtc = File.GetLastWriteTimeUtc(commandLineLevelPath);
                if (lastWriteUtc <= commandLineLevelLastWriteUtc)
                {
                    continue;
                }

                commandLineLevelLastWriteUtc = lastWriteUtc;
                Debug.Log($"[MechanicPreviewBridge] Detected mechanic level file change: {commandLineLevelPath}");
                ApplyConfiguredLevelToCurrentSession();
            }
        }

        private static string GetCommandLineArgumentValue(string argumentName)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, argumentName, StringComparison.OrdinalIgnoreCase))
                {
                    return i + 1 < args.Length ? args[i + 1] : string.Empty;
                }

                string prefix = argumentName + "=";
                if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return arg.Substring(prefix.Length);
                }
            }

            return string.Empty;
        }
    }
}
