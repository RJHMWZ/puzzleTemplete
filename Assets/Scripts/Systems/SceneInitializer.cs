using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Luna.Unity;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Views;
using BlockPuzzle.Feedback;
using BlockPuzzle.ReferenceImage;
using MechanicPuzzle.Preview;
using Spine.Unity;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 场景初始化器 - 负责创建和连接所有游戏组件
    /// 这是游戏的主入口点，挂载到场景中的空对象上
    /// </summary>
    public partial class SceneInitializer : MonoBehaviour
    {
        [Header("关卡配置")]
        [SerializeField] private LevelConfig levelConfig;

        [Header("预制体")]
        [SerializeField] private GridView gridViewPrefab;
        [SerializeField] private ShapeView shapeViewPrefab;
        [SerializeField] private CellView cellViewPrefab;

        [Header("容器")]
        [SerializeField] private Transform gridContainer;
        [SerializeField] private Transform shapeContainer;
        
        [Header("反馈系统")]
        [SerializeField] private FeedbackDispatcher feedbackDispatcher;

        [Header("胜利特效")]
        [SerializeField] private SkeletonDataAsset winSkeletonData;

        [Header("UI")]
        [SerializeField] private BlockPuzzle.UI.UIManager uiManager;
        
        [Header("视图扩展")]
        [SerializeField] [Tooltip("环绕棋盘的灯带控制器 (可选)")]
        private BoardLightStripController boardLightStrip;
        
        [SerializeField] [Tooltip("无操作自动提示控制器 (可选)")]
        private IdlePlacementHintController idlePlacementHintController;

        [Header("布局切换")]
        [SerializeField] [Tooltip("布局切换前的延迟时间（秒），用于等待消除动画播放")]
        private float layoutChangeDelay = 0.3f;

        [Header("形状队列 - 阴影")]
        [SerializeField] [Tooltip("一键开启或关闭所有形状队列方块的阴影")]
        private bool enableShapeQueueShadow = true;
        [SerializeField] private Color shapeQueueShadowColor = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] [Tooltip("阴影像素偏移（X 向右，Y 向上）")]
        private Vector2 shapeQueueShadowOffset = new Vector2(2f, -2f);
        [SerializeField, Min(0.01f)] private float shapeQueueShadowScale = 1f;
        [SerializeField] private int shapeQueueShadowSortingOrder = 1;

        [Header("形状队列 - 补齐动画")]
        [SerializeField] [Tooltip("一键开启或关闭形状补齐时的弹入动画")]
        private bool enableShapeQueueRefillAnimation = true;
        [SerializeField, Range(0.01f, 1f)] private float shapeQueueRefillStartScale = 0.2f;
        [SerializeField, Min(0.01f)] private float shapeQueueRefillAnimationDuration = 0.28f;

        [Header("主题系统")]
        [SerializeField] [Tooltip("需要改变颜色的主背景 Image (可选)")]
        private Image mainBackgroundImage;

        [SerializeField] [Tooltip("需要改变颜色的主背景 SpriteRenderer (可选，兼容旧版)")]
        private SpriteRenderer mainBackgroundRenderer;

        [Header("参考图覆盖")]
        [SerializeField] [Tooltip("启用参考图上传替换方块功能")]
        private bool enableReferenceImage = false;
        [SerializeField] [Tooltip("参考图按钮（勾选启用后自动显示并绑定点击事件）")]
        private Button referenceImageButton;

        [Header("调试")]
        [SerializeField] private bool autoInitialize = true;
        [SerializeField] private bool showDebugInfo = false;

        [Header("自动结束条件")]
        [SerializeField] [Tooltip("游戏时间限制（秒），0表示不限制")]
        private float timeLimit = 0f;

        [SerializeField] [Tooltip("自动跳转步数，0表示不限制")]
        private float autoSkipStep = 0;

        [SerializeField] [Tooltip("循环自动跳转步数（每x步跳转一次），0表示不限制")]
        private float autoSkipStep2 = 0;

        [SerializeField] [Tooltip("拾取x次方块后跳转，0表示不限制")]
        private float autoSkipStep3 = 0;

        [SerializeField] [Tooltip("第x步弹尾卡（显示时间限制UI），0表示不限制")]
        private float autoSkipStep4 = 0;

        [SerializeField] [Tooltip("x秒后跳转商店，0表示不限制")]
        private float autoSkipStep6 = 0f;

        [SerializeField] [Tooltip("递进跳转步数（间隔序列为 x → x+1 → x+2 → x+3...），0表示不限制")]
        private float autoSkipStep7 = 0;

        [SerializeField] [Tooltip("游戏失败或胜利后自动调用 AdSkip 跳转；关闭后仍显示结算反馈和尾卡")]
        private bool autoSkipOnGameEnd = true;

        [Header("时间限制 UI")]
        [SerializeField] [Tooltip("达到时间限制时立即显示的 Panel")]
        private GameObject timeLimitImmediatePanel;

        [SerializeField] [Tooltip("延迟后显示的 Canvas")]
        private Canvas timeLimitDelayedCanvas;

        [Header("尾卡")]
        [SerializeField] [Tooltip("特殊关卡的尾卡 Canvas；为空时按场景中的 EndCardWindow 1 自动查找")]
        private GameObject endCardWindow;

        [SerializeField] [Tooltip("显示 Canvas 前的等待时间（秒）")]
        private float timeLimitCanvasDelay = 1.5f;

        private Coroutine timeLimitCoroutine;

        // 运行时数据
        private GameSession gameSession;
        private ExternalShapeRoundQueue externalShapeQueue;
        private IEventBus eventBus;
        private List<GridView> gridViews = new List<GridView>();
        private InputHandler inputHandler;
        private BoardInteractionController interactionController;
        private WinSpineController winSpineController;

        // 状态数据
        private float currentTime = 0f;
        private int currentSteps = 0;
        private int currentPickups = 0; // 拾取方块次数
        private bool isGameEnded = false;
        private bool isGameStarted = false;
        private bool hasLegacyMechanicJson;
        private bool challengeEndFlowEnabled = true;
        private bool winBoardCleared;
        private bool winSequenceCompleted;
        private bool configuredEndCardShown;
        private bool challengeEndFlowStarted;
        private bool challengeEndFlowAdSkipInvoked;
        private bool challengeGameOverFeedbackBound;
        private bool challengeGameOverSequencePending;
        private int challengeGameOverFeedbackPendingCount;
        private float challengeGameOverFeedbackWaitSeconds;
        private string challengeGameOverReason;
        private Coroutine challengeGameOverFallbackCoroutine;
        private readonly List<CanvasActivateFeedbackPlayer> challengeGameOverFeedbackPlayers =
            new List<CanvasActivateFeedbackPlayer>();
        private BlockTypeCollection originalSpecialBlockCollection;
        private BlockTypeCollection runtimeSpecialBlockCollection;
        private int autoSkipStepTriggeredAt = -1; // AutoSkipStep 触发时的步数，用于计算循环跳转
        private float currentTime6 = 0f; // AutoSkipStep6 计时器
        private float autoSkipStep7NextTrigger = 0; // AutoSkipStep7 下一次触发的步数
        private float autoSkipStep7CurrentInterval = 0; // AutoSkipStep7 当前间隔
        private bool specialRuleSnapshotInitialized;
        private bool sceneRuleSnapshotCaptured;
        private float sceneTimeLimit;
        private float sceneAutoSkipStep;
        private float sceneAutoSkipStep2;
        private float sceneAutoSkipStep3;
        private float sceneAutoSkipStep4;
        private float sceneAutoSkipStep6;
        private float sceneAutoSkipStep7;

        // 对象池
        private CellViewPool cellViewPool;
        private BlockViewPool blockViewPool;

        // 响应式布局系统
        private OrientationDetector orientationDetector;
        private LayoutSwitcher layoutSwitcher;

        // 主题系统
        private ThemeManager themeManager;

        // 参考图覆盖系统
        private ReferenceImageOverlayController referenceImageOverlay;

        public GameSession Session => gameSession;
        public IEventBus EventBus => eventBus;
        public List<GridView> GridViews => gridViews;
        public LevelConfig LevelConfig => levelConfig;
        public ThemeManager ThemeManager => themeManager;
        public bool HasLegacyMechanicJson => hasLegacyMechanicJson;
        
        /// <summary>
        /// 布局切换延迟时间
        /// </summary>
        public float LayoutChangeDelay
        {
            get => layoutChangeDelay;
            set => layoutChangeDelay = value;
        }

        public static SceneInitializer Instance { get; private set; }

        /// <summary>
        /// 广告跳转 - 跳转到应用商店并结束游戏
        /// 可直接在 Unity UI Button OnClick 中调用
        /// </summary>
        public void AdSkip()
        {
            // Both automatic exits and CTA clicks finish this challenge; only
            // OnCtaClicked reports a user click before reaching this method.
            playableAnalytics?.StopChallenge();
            Playable.InstallFullGame();
            LifeCycle.GameEnded();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (autoInitialize)
            {
                Initialize();

                // Luna may finish scene/Resources deserialization one or more
                // frames after MonoBehaviour.Start.  The old retry only ran
                // when no board/view existed; that missed the more subtle
                // failure where the template board was created successfully
                // but the special bridge was skipped or applied too early.
                // Always schedule the lightweight retry once.  In Luna/WebGL
                // the scene marker/LevelConfig reference can be populated one
                // frame after MonoBehaviour.Start; checking IsChallengeScene()
                // here would then prevent 1014 from ever entering recovery.
                // RetryChallengeInitialization exits immediately for ordinary
                // scenes, so 1004 keeps its one-shot initialization flow.
                StartCoroutine(RetryChallengeInitialization());
            }
        }

        private IEnumerator RetryChallengeInitialization()
        {
            const int maxAttempts = 6;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                yield return null;

                // Re-run the deterministic Resources fallback on every retry;
                // this is what turns a late Luna scene/asset deserialization
                // into a real 1014 classification before checking the bridge.
                ResolveChallengeRuntimeReferences();
                if (!IsChallengeScene())
                {
                    yield break;
                }

                bool infrastructureReady = gameSession != null
                    && gameSession.ChessboardCount > 0
                    && gridViews != null
                    && gridViews.Count > 0;

                if (!infrastructureReady)
                {
                    Debug.LogWarning($"[SceneInitializer] 1014 首次初始化后仍无完整视图，重试初始化 {attempt}/{maxAttempts}。");
                    Initialize();
                    continue;
                }

                MechanicPreviewBridge bridge = GetComponent<MechanicPreviewBridge>();
                if (bridge == null)
                {
                    bridge = gameObject.AddComponent<MechanicPreviewBridge>();
                    Debug.LogWarning("[SceneInitializer] 1014 special bridge was missing after infrastructure creation; created a retry instance.");
                }

                if (bridge.IsReady)
                {
                    // The bridge flag alone does not prove that Luna has
                    // restored the dynamic view hierarchy.  Re-enable and
                    // refresh the 1014 views before leaving the retry path.
                    EnsureChallengeViewsVisible();
                    yield break;
                }

                // ApplyConfiguredLevelToCurrentSession resolves an empty
                // ConfigManager input from LevelConfig.SpecialMechanicJson,
                // which is the authoritative 1014 source in this project.
                // This is intentionally not called for ordinary scenes.
                Debug.LogWarning($"[SceneInitializer] 1014 基础棋盘已创建但特殊关卡尚未接管，重试桥接 {attempt}/{maxAttempts}。");
                try
                {
                    bridge.ApplyConfiguredLevelToCurrentSession();
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[SceneInitializer] 1014 重试桥接失败 {attempt}/{maxAttempts}: {ex}");
                }

                if (bridge.IsReady)
                {
                    EnsureChallengeViewsVisible();
                    Debug.Log("[SceneInitializer] 1014 special bridge handoff completed during retry.");
                    yield break;
                }
            }

            MechanicPreviewBridge finalBridge = GetComponent<MechanicPreviewBridge>();
            if (gameSession == null
                || gameSession.ChessboardCount == 0
                || gridViews == null
                || gridViews.Count == 0
                || finalBridge == null
                || !finalBridge.IsReady)
            {
                Debug.LogError("[SceneInitializer] 1014 重试结束后特殊关卡仍未接管；请查看同批次 ExternalPreview/MechanicPreview 日志。");
            }
        }

        /// <summary>
        /// 初始化整个游戏场景
        /// </summary>
        public void Initialize()
        {
            string initializationPhase = "start";
            string effectivePreviewJson = null;

            try
            {
            // Unity serialised references are normally enough in the editor, but
            // a Luna/WebGL bundle can resolve a scene reference as null when the
            // referenced asset was loaded from another Resources bundle.  The
            // 1014 challenge scene has a deterministic Resources fallback.  Do
            // this before the null guard so the scene does not stop after the
            // static Goals/Moves UI has been drawn.
            initializationPhase = "ResolveChallengeRuntimeReferences";
            ResolveChallengeRuntimeReferences();
            IvyEndcardTracker.WatchEndcard(timeLimitImmediatePanel, timeLimitDelayedCanvas);

            if (levelConfig == null)
            {
                Debug.LogError("SceneInitializer: LevelConfig 未设置!");
                return;
            }

            Debug.Log($"开始初始化场景: {levelConfig.LevelName}");

            var configManager = Manager.ConfigManager.Instance;
            var sourceLevelConfig = levelConfig;
            // Prefer the explicit scene marker.  In a Luna/WebGL bundle the
            // ScriptableObject name can be empty even though its serialized
            // JSON and grid references are present; relying on name alone
            // would then silently skip the legacy bridge and leave only the
            // static UI visible.
            bool isChallengeLevel = sourceLevelConfig.EnableSpecialMechanics;
            string embeddedSpecialJson = sourceLevelConfig.SpecialMechanicJson;
            string externalPreviewJson = configManager != null ? configManager.ExternalPreviewJson : null;
            bool externalIsLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(externalPreviewJson);
            bool embeddedIsLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(embeddedSpecialJson);

            // 1014 must always enter the legacy mechanic bridge.  A stale or
            // modern ConfigManager value must not silently make the template
            // InitialBlocks authoritative again (that is the red/yellow/blue
            // U-shaped board seen in WebGL).  Accept an external value only
            // when it is actually the client board-array protocol; otherwise
            // use the JSON saved in ChallengeLevel Inspector.  This branch is
            // challenge-only, so 1004 keeps its original adapter precedence.
            if (isChallengeLevel)
            {
                if (!string.IsNullOrWhiteSpace(externalPreviewJson)
                    && !externalIsLegacyMechanicJson)
                {
                    Debug.LogWarning(
                        "[ChallengeLevel] ExternalPreviewJson 不是 legacy 特殊关卡协议，" +
                        "已忽略该值并回退到 ChallengeLevel 内嵌 JSON。");
                }

                effectivePreviewJson = externalIsLegacyMechanicJson
                    ? externalPreviewJson
                    : (embeddedIsLegacyMechanicJson ? embeddedSpecialJson : externalPreviewJson);
            }
            else
            {
                effectivePreviewJson = !string.IsNullOrWhiteSpace(externalPreviewJson)
                    ? externalPreviewJson
                    : null;
            }
            int previewJsonLength = effectivePreviewJson != null ? effectivePreviewJson.Length : 0;
            Debug.Log($"[ExternalPreview] Playground input length: {previewJsonLength}");
            hasLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(
                isChallengeLevel ? effectivePreviewJson : null);

            Debug.Log(
                $"[ChallengeLevel] source={isChallengeLevel}, " +
                $"externalLength={externalPreviewJson?.Length ?? 0}, " +
                $"embeddedLength={embeddedSpecialJson?.Length ?? 0}, " +
                $"externalLegacy={externalIsLegacyMechanicJson}, " +
                $"embeddedLegacy={embeddedIsLegacyMechanicJson}, " +
                $"selectedLegacy={hasLegacyMechanicJson}");

            // The master switch can restore authored scene rules after a prior
            // initialization already applied Playground overrides.
            if (hasLegacyMechanicJson || (configManager != null
                && (configManager.UseConfigManagerGameRules || !configManager.UsePlatformConfig)))
            {
                ApplySpecialRuleOverrides(configManager);
            }

            if (hasLegacyMechanicJson)
            {
                ApplySpecialRuntimeConfiguration(sourceLevelConfig, configManager);
            }

            // Create the mechanic audio service before any legacy overlay is
            // drawn. The bridge used to create it only at the very end of
            // Initialize(), after views and effects had already been created;
            // first-load animation callbacks could therefore observe a null
            // MechanicAudioPlayer.Instance and silently lose their cues.
            if (hasLegacyMechanicJson)
            {
                EnsureMechanicAudioPlayer();
            }

            try
            {
                if (hasLegacyMechanicJson)
                {
                    // 机制 JSON 使用客户端 legacy board/target/curtains/blockQueue 协议，
                    // 由 MechanicPreviewBridge 在基础场景创建完成后接管。
                    // Make the selected external JSON available to
                    // GameSession before its native candidate boards are
                    // filled.  This lets the initial queue use the same gem
                    // target budget as the bridge instead of waiting one
                    // frame and generating an unbounded first batch.
                    if (isChallengeLevel && !string.IsNullOrWhiteSpace(effectivePreviewJson))
                    {
                        sourceLevelConfig.SpecialMechanicJson = effectivePreviewJson;
                    }
                    levelConfig = sourceLevelConfig;
                    externalShapeQueue = null;
                    Debug.Log("[ExternalPreview] Legacy mechanic JSON detected; deferred to MechanicPreviewBridge.");
                }
                else
                {
                    levelConfig = ExternalPreviewConfigAdapter.Build(
                        sourceLevelConfig,
                        externalPreviewJson,
                        isChallengeLevel ? configManager : null,
                        out externalShapeQueue);
                }
            }
            catch (System.Exception ex)
            {
                levelConfig = sourceLevelConfig;
                externalShapeQueue = null;
                Debug.LogError($"[ExternalPreview] Runtime adaptation failed; using template configuration. {ex.Message}");
            }

            // 重置运行时状态数据
            currentTime = 0f;
            currentSteps = 0;

            // 1. 创建基础设施
            initializationPhase = "CreateInfrastructure";
            CreateInfrastructure();

            // 2. 初始化游戏会话
            initializationPhase = "InitializeGameSession";
            InitializeGameSession();

            // 3. 创建视图
            initializationPhase = "CreateViews";
            CreateViews();
            initializationPhase = "InitializeWinEffect";
            InitializeWinEffect();

            // 4. 设置输入和交互
            initializationPhase = "SetupInputAndInteraction";
            SetupInputAndInteraction();

            // 5. 初始化特效系统
            initializationPhase = "InitializeEffects";
            InitializeEffects();

            // 6. 初始化音频系统
            initializationPhase = "InitializeAudio";
            InitializeAudio();
            
            // 7. 订阅布局切换事件
            initializationPhase = "SubscribeToEvents";
            SubscribeToEvents();
            
            // 8. 初始化响应式布局系统
            initializationPhase = "InitializeResponsiveLayout";
            InitializeResponsiveLayout();
            
            // 9. 初始化主题系统
            initializationPhase = "InitializeThemeSystem";
            InitializeThemeSystem();

            // ThemeManager applies the template theme during initialization.
            // Apply special-level Playground image overrides afterwards so a
            // shared ConfigManager cannot be overwritten by the ordinary
            // theme pass. This branch is intentionally limited to legacy
            // special JSON and therefore leaves 1004's original flow intact.
            initializationPhase = "ApplySpecialImageOverrides";
            ApplySpecialImageOverrides(configManager);

            // 10. 初始化参考图覆盖系统
            initializationPhase = "InitializeReferenceImageOverlay";
            InitializeReferenceImageOverlay();

            // 11. 当中台粘贴 legacy 特殊关卡 JSON 时，动态接入客户端完整机制运行时。
            initializationPhase = "EnsureMechanicPreviewBridge";
            EnsureMechanicPreviewBridge(effectivePreviewJson);

            isGameStarted = true;
            Debug.Log("场景初始化完成!");
            }
            catch (System.Exception ex)
            {
                // A WebGL/Luna exception in a late optional subsystem used to
                // terminate the whole initializer silently.  The static Goals
                // and Moves UI remained visible, making the failure look like
                // an asset-exclusion problem while the board and queue were
                // never created.  Keep the exact phase and recover the 1014
                // board/bridge when the failure happened before they existed.
                Debug.LogError(
                    $"[SceneInitializer] 初始化阶段失败 phase={initializationPhase}; " +
                    $"scene={gameObject?.scene.name}; level={levelConfig?.name}; exception={ex}");

                if (IsChallengeScene())
                {
                    RecoverChallengeInitialization(effectivePreviewJson, initializationPhase);
                }
            }
        }

        /// <summary>
        /// Restores the authored 1014 references when a WebGL/Luna scene
        /// deserializes one of them as null.  This is intentionally scoped to
        /// the challenge scene; the original 1004 scene keeps its Inspector
        /// references and initialization flow unchanged.
        /// </summary>
        private void ResolveChallengeRuntimeReferences()
        {
            // Luna can deserialize the scene marker and the ScriptableObject
            // name as their default values.  Resolve the authoritative
            // ChallengeLevel asset first, then let IsChallengeScene inspect its
            // embedded legacy document.  Without this fallback the scene can
            // keep a wrong/empty LevelConfig, leaving only static Goals/Moves
            // UI visible in WebGL while the special board never initializes.
            LevelConfig packagedChallengeLevel = Resources.Load<LevelConfig>(
                "Config/Level/ChallengeLevel");
            bool currentConfigIsLegacy = levelConfig != null
                && levelConfig.EnableSpecialMechanics
                && MechanicPreviewBridge.IsLegacyMechanicJson(levelConfig.SpecialMechanicJson);
            // Luna can restore a LevelConfig shell with an empty name and an
            // empty SpecialMechanicJson even though its authored collection
            // goals are still present.  The cat goal (9_1) is the persisted
            // 1014 identity in this project; use it together with the scene
            // marker before deciding that this is an ordinary 1004 run.
            bool challengeSceneHint = (gameObject != null
                    && string.Equals(gameObject.scene.name, "1014", System.StringComparison.OrdinalIgnoreCase))
                || (levelConfig != null && levelConfig.EnableSpecialMechanics);
            if (challengeSceneHint
                && (levelConfig == null
                    || (!currentConfigIsLegacy && packagedChallengeLevel != null)))
            {
                if (packagedChallengeLevel != null
                    && MechanicPreviewBridge.IsLegacyMechanicJson(packagedChallengeLevel.SpecialMechanicJson))
                {
                    levelConfig = packagedChallengeLevel;
                    Debug.Log("[SceneInitializer] 1014 resolved packaged ChallengeLevel asset as the authoritative level configuration.");
                }
            }

            if (!IsChallengeScene())
            {
                return;
            }

            if (gridViewPrefab == null)
            {
                gridViewPrefab = Resources.Load<GridView>("Prefab/GridView");
            }

            if (shapeViewPrefab == null)
            {
                // The authored file name intentionally contains a trailing
                // space; Resources.Load uses the exact path without .prefab.
                shapeViewPrefab = Resources.Load<ShapeView>("Prefab/ShapeView ");
            }

            if (cellViewPrefab == null)
            {
                cellViewPrefab = Resources.Load<CellView>("Prefab/CellView");
            }

            // Unity scene references can survive in the scene object while
            // nested ScriptableObject references inside ChallengeLevel are
            // null in a Luna/WebGL bundle.  LayoutProgressionManager skips
            // such entries, which leaves the UI alive but creates zero
            // Chessboards/GridViews.  Hydrate only the special scene and only
            // missing values; authored Inspector data remains authoritative.
            HydrateChallengeLevelReferences();

            Debug.Log(
                $"[SceneInitializer] 1014 runtime refs: " +
                $"level={levelConfig != null}, gridPrefab={gridViewPrefab != null}, " +
                $"shapePrefab={shapeViewPrefab != null}, cellPrefab={cellViewPrefab != null}, " +
                $"gridConfigs={levelConfig?.GridConfigs?.Length ?? 0}, " +
                $"initialGrids={levelConfig?.GetAllInitialGrids()?.Count ?? 0}");
        }

        private bool IsChallengeScene()
        {
            return levelConfig != null && levelConfig.EnableSpecialMechanics;
        }

        private void RecoverChallengeInitialization(string effectivePreviewJson, string failedPhase)
        {
            if (!IsChallengeScene())
            {
                return;
            }

            Debug.LogWarning($"[SceneInitializer] 尝试恢复 1014 初始化，失败阶段={failedPhase}。");

            try
            {
                if (levelConfig == null)
                {
                    levelConfig = Resources.Load<LevelConfig>("Config/Level/ChallengeLevel");
                }

                HydrateChallengeLevelReferences();

                if (gameSession == null || gameSession.ChessboardCount == 0)
                {
                    CreateInfrastructure();
                    InitializeGameSession();
                }

                if (gameSession == null || gameSession.ChessboardCount == 0)
                {
                    Debug.LogError(
                        $"[SceneInitializer] 1014 恢复失败：GameSession 仍没有棋盘，" +
                        $" GridConfigs={levelConfig?.GridConfigs?.Length ?? 0}。");
                    return;
                }

                if (gridViews == null || gridViews.Count == 0)
                {
                    CreateViews();
                }

                if (gridViews == null || gridViews.Count == 0)
                {
                    Debug.LogError("[SceneInitializer] 1014 恢复失败：棋盘已创建但没有 GridView。");
                    return;
                }

                if (hasLegacyMechanicJson && !string.IsNullOrWhiteSpace(effectivePreviewJson))
                {
                    EnsureMechanicPreviewBridge(effectivePreviewJson);
                }

                isGameStarted = true;
                Debug.Log(
                    $"[SceneInitializer] 1014 初始化恢复完成：棋盘={gameSession.ChessboardCount}，" +
                    $"视图={gridViews.Count}。");
            }
            catch (System.Exception recoveryException)
            {
                Debug.LogError($"[SceneInitializer] 1014 初始化恢复再次失败：{recoveryException}");
            }
        }

        private void HydrateChallengeLevelReferences()
        {
            if (!IsChallengeScene() || levelConfig == null)
            {
                return;
            }

            if (levelConfig.BlockTypeCollection == null)
            {
                levelConfig.BlockTypeCollection = Resources.Load<BlockTypeCollection>(
                    "Config/Block/TargetBlockTypeCollection");
            }

            if (levelConfig.ShapeLibrary == null)
            {
                levelConfig.ShapeLibrary = Resources.Load<ShapeLibrary>(
                    "Config/Shape/ShapeLibrary");
            }

            GridConfig mainGrid = Resources.Load<GridConfig>("Config/Grid/MainGrid");
            GridConfig blockGrid = Resources.Load<GridConfig>("Config/Grid/BlockGrid");
            Sprite boardBackground = Resources.Load<Sprite>("Art/Background/bg");

            // If a Resources bundle omits either GridConfig, keep the board
            // contract alive with the same dimensions/permissions as the
            // authored 1014 assets.  Without this, every GridConfigEntry can
            // remain null and the scene renders only static UI.
            if (!IsUsableChallengeGridConfig(mainGrid, isMain: true))
            {
                mainGrid = CreateRuntimeChallengeGridConfig(isMain: true);
            }

            if (!IsUsableChallengeGridConfig(blockGrid, isMain: false))
            {
                blockGrid = CreateRuntimeChallengeGridConfig(isMain: false);
            }

            var entries = new List<GridConfigEntry>();
            if (levelConfig.GridConfigs != null)
            {
                for (int entryIndex = 0; entryIndex < levelConfig.GridConfigs.Length; entryIndex++)
                {
                    GridConfigEntry entry = levelConfig.GridConfigs[entryIndex];
                    if (entry == null)
                    {
                        continue;
                    }

                    // GridConfigEntry.SlotId has a serialized default of
                    // "Main".  When Luna restores an array entry without its
                    // string fields, every entry therefore looks like the
                    // same Main slot and LevelConfig.GetAllInitialGrids()
                    // collapses the four 1014 boards to one.  The authored
                    // special scene contract is ordered A/B/C/D, so recover
                    // only this exact placeholder pattern; real named slots
                    // and later layouts remain untouched.
                    if (IsChallengePlaceholderSlot(entry, entryIndex))
                    {
                        entry.SlotId = entryIndex == 0
                            ? "A"
                            : (entryIndex == 1 ? "B" : (entryIndex == 2 ? "C" : "D"));
                        entry.GridName = $"{entry.SlotId}_{entry.LayoutIndex}";
                    }

                    // A lost SlotId/GridName is recoverable from the authored
                    // ordering: A_0 is always the first entry, followed by the
                    // three candidate slots.  This prevents a deserialized
                    // empty identifier from turning the playable 8x8 board
                    // into a 5x5 candidate board.
                    FillChallengeGridEntryReferences(
                        entry,
                        mainGrid,
                        blockGrid,
                        boardBackground,
                        assumeMain: entryIndex == 0,
                        fallbackSlotId: entryIndex == 0
                            ? "A"
                            : (entryIndex == 1 ? "B" : (entryIndex == 2 ? "C" : "D")));
                    entries.Add(entry);
                }
            }

            // The client bridge owns one playable board and three candidate
            // boards.  If a WebGL deserialization dropped the entire array or
            // one of those initial slots, restore just that missing slot so
            // GameSession creates the same four boards as the authored scene.
            AddMissingChallengeInitialEntry(entries, "A", 0, mainGrid, blockGrid,
                new Vector2(0f, 1.5f), "A_0", boardBackground);
            AddMissingChallengeInitialEntry(entries, "B", 0, mainGrid, blockGrid,
                new Vector2(-3f, -4.5f), "B_0", null);
            AddMissingChallengeInitialEntry(entries, "C", 0, mainGrid, blockGrid,
                new Vector2(0f, -4.5f), "C_0", null);
            AddMissingChallengeInitialEntry(entries, "D", 0, mainGrid, blockGrid,
                new Vector2(3f, -4.5f), "D_0", null);

            // GetAllInitialGrids follows the first occurrence of each slot.
            // A Luna bundle can preserve an obsolete/default Main entry before
            // the four authored slots, which changes the target board index
            // and makes the bridge render into a board that is not visible.
            // Canonicalize only the 1014 initial slots and retain any later
            // layouts after them.
            var orderedEntries = new List<GridConfigEntry>(entries.Count);
            string[] canonicalSlots = { "A", "B", "C", "D" };
            for (int slotIndex = 0; slotIndex < canonicalSlots.Length; slotIndex++)
            {
                string canonicalSlot = canonicalSlots[slotIndex];
                for (int entryIndex = 0; entryIndex < entries.Count; entryIndex++)
                {
                    GridConfigEntry entry = entries[entryIndex];
                    if (entry != null
                        && entry.LayoutIndex == 0
                        && string.Equals(entry.SlotId, canonicalSlot, System.StringComparison.OrdinalIgnoreCase))
                    {
                        orderedEntries.Add(entry);
                        break;
                    }
                }
            }

            for (int entryIndex = 0; entryIndex < entries.Count; entryIndex++)
            {
                GridConfigEntry entry = entries[entryIndex];
                if (entry == null || orderedEntries.Contains(entry))
                {
                    continue;
                }

                // 1014 has exactly four initial source slots. Do not let a
                // stale serialized Main_0 shell become a fifth board.
                if (entry.LayoutIndex == 0
                    && !string.Equals(entry.SlotId, "A", System.StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(entry.SlotId, "B", System.StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(entry.SlotId, "C", System.StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(entry.SlotId, "D", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                orderedEntries.Add(entry);
            }

            entries.Clear();
            entries.AddRange(orderedEntries);

            levelConfig.GridConfigs = entries.ToArray();

            Debug.Log(
                $"[SceneInitializer] 1014 hydrated refs: " +
                $"blockTypes={levelConfig.BlockTypeCollection != null}, " +
                $"shapeLibrary={levelConfig.ShapeLibrary != null}, " +
                $"mainGrid={mainGrid != null}, blockGrid={blockGrid != null}, " +
                $"background={boardBackground != null}, entries={entries.Count}, " +
                $"dimensions={DescribeChallengeGridEntries(entries)}");
        }

        private static string DescribeChallengeGridEntries(List<GridConfigEntry> entries)
        {
            if (entries == null || entries.Count == 0)
            {
                return "none";
            }

            var descriptions = new List<string>(entries.Count);
            foreach (GridConfigEntry entry in entries)
            {
                if (entry == null)
                {
                    continue;
                }

                GridConfig config = entry.Config;
                descriptions.Add(
                    $"{entry.SlotId}/{entry.GridName}:{config?.Width ?? 0}x{config?.Height ?? 0}" +
                    $"(place={config?.AllowPlaceShape ?? false},remove={config?.AllowRemoveShape ?? false})");
            }

            return descriptions.Count == 0 ? "none" : string.Join(",", descriptions);
        }

        private static bool IsChallengePlaceholderSlot(GridConfigEntry entry, int entryIndex)
        {
            if (entry == null || entryIndex < 0 || entryIndex > 3)
            {
                return false;
            }

            bool defaultSlot = string.IsNullOrEmpty(entry.SlotId)
                || string.Equals(entry.SlotId, "Main", System.StringComparison.OrdinalIgnoreCase);
            if (!defaultSlot)
            {
                return false;
            }

            // A genuine authored entry has a stable slot/grid name.  Empty or
            // Main-only identities are the non-null shells produced by the
            // Luna serializer and may safely be mapped by array order.
            return string.IsNullOrEmpty(entry.GridName)
                || string.Equals(entry.GridName, "Main", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(entry.GridName, "Main_0", System.StringComparison.OrdinalIgnoreCase);
        }

        private void FillChallengeGridEntryReferences(
            GridConfigEntry entry,
            GridConfig mainGrid,
            GridConfig blockGrid,
            Sprite boardBackground,
            bool assumeMain = false,
            string fallbackSlotId = null)
        {
            bool isMain = assumeMain
                || string.Equals(entry.SlotId, "A", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(entry.SlotId, "Main", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(entry.GridName, "A_0", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(entry.GridName, "Main", System.StringComparison.OrdinalIgnoreCase);

            // A Luna bundle can materialize a ScriptableObject reference as a
            // non-null shell whose serialized dimensions/permissions are all
            // defaults.  Treat that shell as missing; otherwise GameSession
            // creates a 0x0 board and the WebGL frame contains only the static
            // Goals/Moves UI even though the asset reference itself appears
            // present.
            if (!IsUsableChallengeGridConfig(entry.Config, isMain))
            {
                entry.Config = isMain ? mainGrid : blockGrid;
            }

            if (string.IsNullOrEmpty(entry.SlotId))
            {
                entry.SlotId = isMain
                    ? "A"
                    : (!string.IsNullOrEmpty(fallbackSlotId) ? fallbackSlotId : "B");
            }

            if (string.IsNullOrEmpty(entry.GridName))
            {
                entry.GridName = $"{entry.SlotId}_{entry.LayoutIndex}";
            }

            // Keep the authored 1014 layout when Luna drops a Vector2 field
            // back to its default.  A zero position is valid for the center
            // candidate slot, so only restore the slot-specific canonical
            // value for the known A/B/C/D entries.
            if (entry.ScreenPosition == Vector2.zero)
            {
                if (string.Equals(entry.SlotId, "A", System.StringComparison.OrdinalIgnoreCase))
                {
                    entry.ScreenPosition = new Vector2(0f, 1.5f);
                }
                else if (string.Equals(entry.SlotId, "B", System.StringComparison.OrdinalIgnoreCase))
                {
                    entry.ScreenPosition = new Vector2(-3f, -4.5f);
                }
                else if (string.Equals(entry.SlotId, "D", System.StringComparison.OrdinalIgnoreCase))
                {
                    entry.ScreenPosition = new Vector2(3f, -4.5f);
                }
                else if (string.Equals(entry.SlotId, "C", System.StringComparison.OrdinalIgnoreCase))
                {
                    entry.ScreenPosition = new Vector2(0f, -4.5f);
                }
            }

            if (isMain && entry.BackgroundSprite == null)
            {
                entry.BackgroundSprite = boardBackground;
            }

            if (entry.BoardImageScale == Vector2.zero)
            {
                entry.BoardImageScale = Vector2.one;
            }
        }

        private static bool IsUsableChallengeGridConfig(GridConfig config, bool isMain)
        {
            if (config == null || config.Width <= 0 || config.Height <= 0)
            {
                return false;
            }

            // Luna/WebGL can deserialize a referenced GridConfig as a partial
            // shell: dimensions and interaction flags survive, while the
            // metric fields fall back to their C# defaults.  In that state
            // AutoScale becomes false and Chessboard.CalculateCellSize uses
            // MaxCellSize (500 px) for every cell.  A 5x5 candidate board then
            // becomes roughly 25 world units wide and the three queue boards
            // at -3/0/+3 overlap one another.  Treat the visual metric contract
            // as part of validity so HydrateChallengeLevelReferences replaces
            // the shell with the authored Resources asset/runtime fallback.
            if (!config.AutoScale
                || config.FitToArea.x <= 0f
                || config.FitToArea.y <= 0f
                || config.MinCellSize <= 0f
                || config.MaxCellSize < config.MinCellSize
                || config.CellSpacing < 0f
                || config.GridPadding < 0f
                || float.IsNaN(config.FitToArea.x)
                || float.IsNaN(config.FitToArea.y)
                || float.IsInfinity(config.FitToArea.x)
                || float.IsInfinity(config.FitToArea.y))
            {
                return false;
            }

            if (isMain)
            {
                return config.AllowPlaceShape
                    && config.Width >= 8
                    && config.Height >= 8
                    // The authored 1014 main board is a 900 px play area.
                    // A deserialized default 400 px shell is not the same
                    // board contract, even though its dimensions look valid.
                    && config.FitToArea.x >= 500f
                    && config.FitToArea.y >= 500f;
            }

            // Candidate/source slots are the native output queue in 1014.
            // A Luna-deserialized GridConfig can retain valid dimensions and
            // permissions while silently dropping AutoRefillWhenEmpty; that
            // shell then looks usable but produces an empty queue forever.
            // Treat auto-refill as part of the candidate contract so hydration
            // replaces the incomplete shell with the authored/fallback config.
            return !config.AllowPlaceShape && config.AllowRemoveShape
                && config.AutoRefillWhenEmpty
                && config.Width > 0 && config.Height > 0
                // B/C/D are placed at -3/0/+3 world units.  Their authored
                // 300 px fit area gives a 3-unit board width; a default 400 px
                // shell would make adjacent source boards overlap.
                && config.FitToArea.x <= 320f
                && config.FitToArea.y <= 320f;
        }

        private static GridConfig CreateRuntimeChallengeGridConfig(bool isMain)
        {
            GridConfig config = ScriptableObject.CreateInstance<GridConfig>();
            config.name = isMain ? "Runtime_1014_MainGrid" : "Runtime_1014_BlockGrid";
            config.Width = isMain ? 8 : 5;
            config.Height = isMain ? 8 : 5;
            config.CellSpacing = 6f;
            config.GridPadding = 10f;
            config.BlockFillRatio = isMain ? 1.05f : 1.12f;
            config.AutoScale = true;
            config.MaxCellSize = 500f;
            config.MinCellSize = 20f;
            config.FitToArea = isMain ? new Vector2(900f, 900f) : new Vector2(300f, 300f);
            config.AllowPlaceShape = isMain;
            config.AllowRemoveShape = !isMain;
            config.ClickAnywhereToPickup = !isMain;
            config.AutoRefillWhenEmpty = !isMain;
            return config;
        }

        private void AddMissingChallengeInitialEntry(
            List<GridConfigEntry> entries,
            string slotId,
            int layoutIndex,
            GridConfig mainGrid,
            GridConfig blockGrid,
            Vector2 screenPosition,
            string gridName,
            Sprite backgroundSprite)
        {
            foreach (GridConfigEntry entry in entries)
            {
                if (entry != null
                    && string.Equals(entry.SlotId, slotId, System.StringComparison.OrdinalIgnoreCase)
                    && entry.LayoutIndex == layoutIndex)
                {
                    return;
                }
            }

            bool isMain = string.Equals(slotId, "A", System.StringComparison.OrdinalIgnoreCase);
            entries.Add(new GridConfigEntry
            {
                SlotId = slotId,
                LayoutIndex = layoutIndex,
                Config = isMain ? mainGrid : blockGrid,
                ScreenPosition = screenPosition,
                GridName = gridName,
                BackgroundSprite = backgroundSprite,
                BoardImageScale = Vector2.one,
                InitialBlocks = new InitialBlockData[0],
                CellStates = new CellStateData[0],
                OrientationLayouts = new OrientationLayoutData[0]
            });
        }

        private void EnsureMechanicPreviewBridge(string effectivePreviewJson)
        {
            // A Luna/WebGL retry can arrive here with the classification flag
            // from the first pass unset even though ChallengeLevel already
            // contains a valid legacy document.  Re-resolve that authoritative
            // Inspector value at the handoff boundary instead of falling back
            // to the authored U-shaped InitialBlocks.
            if (!hasLegacyMechanicJson && IsChallengeScene())
            {
                string embeddedChallengeJson = levelConfig?.SpecialMechanicJson;
                if (MechanicPreviewBridge.IsLegacyMechanicJson(embeddedChallengeJson))
                {
                    effectivePreviewJson = embeddedChallengeJson;
                    hasLegacyMechanicJson = true;
                    Debug.LogWarning("[ChallengeLevel] Recovered legacy JSON classification from LevelConfig at bridge handoff.");
                }
            }

            if (!hasLegacyMechanicJson)
            {
                if (IsChallengeScene())
                {
                    Debug.LogWarning("[ChallengeLevel] special bridge skipped because no valid legacy JSON was selected.");
                }
                return;
            }

            MechanicPreviewBridge bridge = GetComponent<MechanicPreviewBridge>();
            if (bridge == null)
            {
                bridge = gameObject.AddComponent<MechanicPreviewBridge>();
                Debug.Log("[ExternalPreview] MechanicPreviewBridge was created for legacy mechanic JSON.");
            }

            // The original client scene owns an Audioplayer before the mechanic
            // bridge applies the level. Keep the runtime fallback in the same
            // order so animation-start/event/timed cues cannot be missed.
            EnsureMechanicAudioPlayer();

            // Apply before the first rendered frame. The bridge used to wait for
            // its coroutine Start(), which allowed the template level and its
            // tutorial ghost to flash for one frame before the special JSON won.
            // Session, views and event bus are all ready at this point.
            // Verify the dynamic hierarchy before the handoff.  The bridge
            // applies the authoritative JSON immediately afterwards, so this
            // does not add a visible template frame but prevents a missing
            // GridView from turning the scene into a blank blue screen.
            EnsureChallengeViewsVisible();
            bridge.ApplyConfiguredLevelToCurrentSession(effectivePreviewJson);
            EnsureChallengeViewsVisible();
        }

        /// <summary>
        /// Completes the 1014 render handoff.  The special bridge owns the
        /// board data, but rendering still goes through the template GridView
        /// hierarchy.  Luna can leave the parent inactive, drop a child view,
        /// or retain a stale list after an async scene reload.  Recover those
        /// cases without changing the ordinary 1004 flow.
        /// </summary>
        private void EnsureChallengeViewsVisible()
        {
            if (!IsChallengeScene() || gameSession == null || gameSession.Chessboards == null)
            {
                return;
            }

            EnsureContainersExist();
            if (gridViews == null)
            {
                gridViews = new List<GridView>();
            }

            bool rebuild = gridViews.Count < gameSession.ChessboardCount;
            if (!rebuild)
            {
                for (int i = 0; i < gameSession.ChessboardCount; i++)
                {
                    if (FindGridViewForSessionIndex(i) == null)
                    {
                        rebuild = true;
                        break;
                    }
                }
            }

            if (rebuild)
            {
                CreateViews();
            }

            int visibleViews = 0;
            int targetFilledCells = 0;
            for (int i = 0; i < gridViews.Count; i++)
            {
                GridView view = gridViews[i];
                if (view == null)
                {
                    continue;
                }

                if (view.transform.parent != null && !view.transform.parent.gameObject.activeSelf)
                {
                    view.transform.parent.gameObject.SetActive(true);
                }

                view.gameObject.SetActive(true);
                view.RefreshAll();
                visibleViews++;

                if (i == 0 && view.Chessboard != null)
                {
                    targetFilledCells = view.Chessboard.GetFilledCellCount();
                }
            }

            Debug.Log(
                $"[SceneInitializer] 1014 render handoff: " +
                $"sessionBoards={gameSession.ChessboardCount}, views={gridViews.Count}, " +
                $"visible={visibleViews}, targetFilled={targetFilledCells}, " +
                $"containerActive={gridContainer != null && gridContainer.gameObject.activeInHierarchy}");
        }

        private void ClearNativeChallengeInitialBoard()
        {
            // Retained as a compatibility shim for older generated Luna
            // call-sites.  Clearing the native A_0 board before the mechanic
            // bridge succeeds is what produced the WebGL blue/empty screen;
            // the bridge now owns the authoritative JSON board and the view
            // handoff keeps the native board visible until that succeeds.
            return;
        }

        private MechanicAudioPlayer EnsureMechanicAudioPlayer()
        {
            MechanicAudioPlayer audioPlayer = FindObjectOfType<MechanicAudioPlayer>();
            if (audioPlayer == null)
            {
                GameObject audioObject = new GameObject("MechanicAudioPlayer");
                audioPlayer = audioObject.AddComponent<MechanicAudioPlayer>();
            }

            // Always assign the registry, including when a scene already
            // contains a serialized audio player with an empty reference.
            MechanicAudioRegistry registry = Resources.Load<MechanicAudioRegistry>(
                "Config/Mechanic/MechanicAudioRegistry");
            if (registry != null)
            {
                audioPlayer.Registry = registry;
            }

            return audioPlayer;
        }

        /// <summary>
        /// 初始化主题系统
        /// </summary>
        private void InitializeThemeSystem()
        {
            if (levelConfig == null || levelConfig.ThemeConfig == null) return;
            
            themeManager = gameObject.AddComponent<ThemeManager>();
            
            // 尝试查找场景中的主背景并挂载
            if (mainBackgroundImage != null)
            {
                themeManager.MainBackgroundImage = mainBackgroundImage;
            }
            else if (mainBackgroundRenderer != null)
            {
                themeManager.MainBackgroundRenderer = mainBackgroundRenderer;
            }
            else
            {
                var bgObj = GameObject.Find("Background");
                if (bgObj != null)
                {
                    themeManager.MainBackgroundImage = bgObj.GetComponent<Image>();
                    if (themeManager.MainBackgroundImage == null)
                    {
                        themeManager.MainBackgroundRenderer = bgObj.GetComponent<SpriteRenderer>();
                    }
                }
            }
            
            themeManager.Initialize(levelConfig.ThemeConfig, levelConfig.BlockTypeCollection, gameSession, eventBus, gridViews);

            Debug.Log("主题系统初始化完成");
        }

        /// <summary>
        /// 初始化参考图覆盖系统
        /// </summary>
        private void InitializeReferenceImageOverlay()
        {
            if (!enableReferenceImage)
            {
                // 未启用时隐藏按钮
                if (referenceImageButton != null)
                {
                    referenceImageButton.gameObject.SetActive(false);
                }
                return;
            }

            // 找到第一个允许放置的棋盘和对应 GridView
            Chessboard targetChessboard = null;
            GridView targetGridView = null;

            for (int i = 0; i < gameSession.ChessboardCount && i < gridViews.Count; i++)
            {
                var board = gameSession.GetChessboard(i);
                if (board?.Config != null && board.Config.AllowPlaceShape)
                {
                    targetChessboard = board;
                    targetGridView = gridViews[i];
                    break;
                }
            }

            if (targetChessboard == null || targetGridView == null)
            {
                Debug.LogWarning("[SceneInitializer] 参考图覆盖：未找到可放置的棋盘，功能未启用");
                if (referenceImageButton != null)
                {
                    referenceImageButton.gameObject.SetActive(false);
                }
                return;
            }

            // 创建控制器
            referenceImageOverlay = new ReferenceImageOverlayController(targetGridView, targetChessboard, eventBus);

            // 自动加载中台配置的初始参考图（LunaPlaygroundAsset），功能启用即拥有第一张参考图
            if (Manager.ConfigManager.Instance != null && Manager.ConfigManager.Instance.ReferenceImagePic != null)
            {
                referenceImageOverlay.LoadReferenceImage(Manager.ConfigManager.Instance.ReferenceImagePic, destroySource: false);
                Debug.Log("[SceneInitializer] 已自动加载中台配置的初始参考图");
            }

            // 设置按钮
            if (referenceImageButton != null)
            {
                referenceImageButton.gameObject.SetActive(true);

                // 加载图标
                var iconSprite = Resources.Load<Sprite>("Art/Icon/picture");
                var iconImage = referenceImageButton.GetComponent<Image>();
                if (iconImage != null && iconSprite != null)
                {
                    iconImage.sprite = iconSprite;
                    iconImage.color = Color.white;
                    iconImage.preserveAspect = true;
                }

                referenceImageOverlay.BindButton(referenceImageButton);
                Debug.Log("[SceneInitializer] 参考图覆盖系统初始化完成，按钮已绑定");
            }
            else
            {
                Debug.LogWarning("[SceneInitializer] 参考图覆盖：未设置按钮引用，功能已启用但无 UI 入口");
            }
        }
        
        /// <summary>
        /// 订阅事件
        /// </summary>
        private void SubscribeToEvents()
        {
            if (eventBus != null)
            {
                eventBus.Subscribe<BeforeLayoutChangeEvent>(OnBeforeLayoutChange);
                eventBus.Subscribe<LayoutChangedEvent>(OnLayoutChanged);
                eventBus.Subscribe<GameOverEvent>(OnGameOver);
                eventBus.Subscribe<GameWinEvent>(OnGameWin);
                eventBus.Subscribe<ShapeSlotRefilledEvent>(OnShapeSlotRefilled);
                eventBus.Subscribe<LayoutOrientationChangedEvent>(OnLayoutOrientationChanged);
                eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
                eventBus.Subscribe<MatchClearedEvent>(OnMatchCleared);
                eventBus.Subscribe<ShapePickedUpEvent>(OnShapePickedUp);
                eventBus.Subscribe<ScoreChangedEvent>(OnAnalyticsScoreChanged);
                eventBus.Subscribe<CollectionProgressChangedEvent>(OnAnalyticsCollectionChanged);
            }
        }
        
        /// <summary>
        /// 取消订阅事件
        /// </summary>
        private void UnsubscribeFromEvents()
        {
            UnbindChallengeGameOverFeedback();

            if (eventBus != null)
            {
                eventBus.Unsubscribe<BeforeLayoutChangeEvent>(OnBeforeLayoutChange);
                eventBus.Unsubscribe<LayoutChangedEvent>(OnLayoutChanged);
                eventBus.Unsubscribe<GameOverEvent>(OnGameOver);
                eventBus.Unsubscribe<GameWinEvent>(OnGameWin);
                eventBus.Unsubscribe<ShapeSlotRefilledEvent>(OnShapeSlotRefilled);
                eventBus.Unsubscribe<LayoutOrientationChangedEvent>(OnLayoutOrientationChanged);
                eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
                eventBus.Unsubscribe<MatchClearedEvent>(OnMatchCleared);
                eventBus.Unsubscribe<ShapePickedUpEvent>(OnShapePickedUp);
                eventBus.Unsubscribe<ScoreChangedEvent>(OnAnalyticsScoreChanged);
                eventBus.Unsubscribe<CollectionProgressChangedEvent>(OnAnalyticsCollectionChanged);
            }
        }
        
        /// <summary>
        /// 处理消除事件 - 触发灯带闪烁
        /// </summary>
        private void OnMatchCleared(MatchClearedEvent evt)
        {
            if (boardLightStrip != null && evt != null && evt.MatchCount > 0)
            {
                boardLightStrip.PlayClearFlash();
            }
        }
        
        /// <summary>
        /// 处理形状放置事件
        /// </summary>
        private void OnShapePlaced(ShapePlacedEvent evt)
        {
            if (isGameEnded || !isGameStarted) return;
            RefreshSpecialRuleOverrides();
            RefreshAnalyticsConfiguration();
            FlushAnalyticsProgress();

            // Playground values can be deserialized after Initialize() in
            // Luna/WebGL.  Refresh immediately before consuming a rule so a
            // Game Rules edit is effective even on the first placement.

            // 记录当前步数
            currentSteps++;

            // 同步步数到 UIManager
            uiManager?.UpdatePlacedSteps(currentSteps);

            // 动态获取Web端配置的跳转步数，如果 ConfigManager 存在则优先使用它的值
            float skipStep = autoSkipStep;
            float skipStep2 = autoSkipStep2;
            float skipStep4 = autoSkipStep4;
            float skipStep7 = autoSkipStep7;
            // AutoSkipStep4：第x步弹尾卡（显示时间限制UI）
            if (skipStep4 > 0 && currentSteps >= skipStep4)
            {
                // A coincident real move limit must settle this placement's
                // matches/goals before GameSession decides victory or failure.
                LevelConfig runtimeLevel = gameSession != null ? gameSession.LevelConfig : null;
                if (runtimeLevel != null && runtimeLevel.EnableStepLimit && runtimeLevel.StepLimit > 0
                    && gameSession.SuccessfulPlacements >= runtimeLevel.StepLimit) return;
                TriggerTimeLimitSequence();
                gameSession?.GameOver(isPlayableAutoEnd: true);
                // The special JSON path shows its configured tail card. Keep
                // the template's original CTA behavior for ordinary scenes.
                if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
                {
                    AdSkip();
                }
                return;
            }

            // 先检测一次性自动跳转步数限制（AutoSkipStep）
            if (skipStep > 0 && currentSteps >= skipStep && autoSkipStepTriggeredAt < 0)
            {
                autoSkipStepTriggeredAt = currentSteps;
                Debug.Log($"[SceneInitializer] 达到自动跳转步数限制: {skipStep}步，调用 AdSkip");
                // 重置递进跳转状态，使其从这一步重新开始计算
                autoSkipStep7NextTrigger = 0;
                autoSkipStep7CurrentInterval = 0;
                AdSkip();
                return;
            }

            // AutoSkipStep2/7 的前置条件：
            // 当 AutoSkipStep > 0 且尚未触发时，跳过 AutoSkipStep2/7 的检测（AutoSkipStep 优先级最高）
            bool canCheckAutoSkip2Or7 = skipStep <= 0 || autoSkipStepTriggeredAt >= 0;

            // AutoSkipStep2：循环跳转（每x步触发一次）
            // 当 AutoSkipStep 已触发时，从触发点开始计数；否则从第0步开始计数
            if (skipStep2 > 0 && canCheckAutoSkip2Or7)
            {
                int baseStep = autoSkipStepTriggeredAt >= 0 ? autoSkipStepTriggeredAt : 0;
                int stepsSinceBase = currentSteps - baseStep;
                if (stepsSinceBase > 0 && stepsSinceBase % (int)skipStep2 == 0)
                {
                    Debug.Log($"[SceneInitializer] 达到循环跳转步数限制: 每{skipStep2}步，当前第{currentSteps}步，调用 AdSkip");
                    AdSkip();
                }
            }

            // AutoSkipStep7：递进跳转（间隔序列为 x → x+1 → x+2 → x+3...）
            // 当 AutoSkipStep 已触发时，从触发点开始计数；否则从第0步开始计数
            if (skipStep7 > 0 && canCheckAutoSkip2Or7)
            {
                int baseStep = autoSkipStepTriggeredAt >= 0 ? autoSkipStepTriggeredAt : 0;
                int stepsSinceBase = currentSteps - baseStep;

                // 初始化递进跳转的下一次触发步数
                if (autoSkipStep7NextTrigger == 0)
                {
                    autoSkipStep7NextTrigger = skipStep7;
                    autoSkipStep7CurrentInterval = skipStep7;
                }

                if (stepsSinceBase >= autoSkipStep7NextTrigger)
                {
                    Debug.Log($"[SceneInitializer] 达到递进跳转步数限制: 第{autoSkipStep7NextTrigger}步触发，当前第{currentSteps}步，调用 AdSkip");
                    AdSkip();
                    // 计算下一次触发步数：当前间隔递增1
                    autoSkipStep7CurrentInterval++;
                    autoSkipStep7NextTrigger += autoSkipStep7CurrentInterval;
                }
            }

            // 步数限制逻辑已移至 GameSession.cs 中统一处理，以确保消除和收集目标结算在步数耗尽前正确执行
        }

        /// <summary>
        /// 处理形状拾取事件
        /// </summary>
        private void OnShapePickedUp(ShapePickedUpEvent evt)
        {
            if (isGameEnded || !isGameStarted) return;

            RefreshSpecialRuleOverrides();

            if (evt != null && evt.Shape != null)
            {
                RefreshAnalyticsConfiguration();
                IvyPlayableAnalytics.IvyChallengeStarted(playableAnalytics);
                FlushAnalyticsProgress();
            }

            currentPickups++;

            float skipStep3 = autoSkipStep3;

            // 检测拾取次数限制
            if (skipStep3 > 0 && currentPickups >= skipStep3)
            {
                Debug.Log($"[SceneInitializer] 达到拾取次数限制: {skipStep3}次，调用 AdSkip");
                AdSkip();
            }
        }

        /// <summary>
        /// 触发自动结束
        /// </summary>
        private void TriggerAutoEnd(string reason)
        {
            if (isGameEnded) return;
            playableAnalytics?.StopChallenge();
            isGameEnded = true;
            Debug.Log($"[SceneInitializer] 触发自动结束，原因: {reason}");
            if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
            {
                AdSkip();
            }
        }

        /// <summary>
        /// 触发时间限制 UI 序列（先显示 immediatePanel，延迟后显示 delayedCanvas）
        /// </summary>
        private void TriggerTimeLimitSequence()
        {
            if (hasLegacyMechanicJson && ShowConfiguredEndCard("special-level rule"))
            {
                return;
            }

            if (isGameEnded) return;
            isGameEnded = true;
            Debug.Log($"[SceneInitializer] 达到时间限制，显示时间限制 UI");

            if (timeLimitCoroutine != null)
                StopCoroutine(timeLimitCoroutine);

            timeLimitCoroutine = StartCoroutine(TimeLimitShowSequence());
        }

        /// <summary>
        /// 时间限制 UI 显示序列：先立即显示 Panel，延迟后显示 Canvas
        /// </summary>
        private IEnumerator TimeLimitShowSequence()
        {
            // Luna can finish resolving serialized references after Initialize.
            IvyEndcardTracker.WatchEndcard(timeLimitImmediatePanel, timeLimitDelayedCanvas);
            if (timeLimitImmediatePanel != null)
                timeLimitImmediatePanel.SetActive(true);

            yield return new WaitForSeconds(timeLimitCanvasDelay);

            if (timeLimitDelayedCanvas != null)
                timeLimitDelayedCanvas.gameObject.SetActive(true);

            timeLimitCoroutine = null;
        }
        
        /// <summary>
        /// 处理形状槽填充事件 - 更新对应的GridView
        /// </summary>
        private void OnShapeSlotRefilled(ShapeSlotRefilledEvent evt)
        {
            if (evt == null) return;
            
            int chessboardIndex = evt.ChessboardIndex;
            GridView gridView = FindGridViewForSessionIndex(chessboardIndex);
            if (gridView != null)
            {
                gridView.UpdateDirtyCells();
                gridView.PlayQueueRefillPopEffect();
                Debug.Log($"[SceneInitializer] 形状槽 {chessboardIndex} 已填充，更新视图");
            }
        }
        
        /// <summary>
        /// 处理布局切换前事件 - 先更新视图显示消除效果
        /// </summary>
        private void OnBeforeLayoutChange(BeforeLayoutChangeEvent evt)
        {
            if (evt == null) return;
            
            int chessboardIndex = evt.ChessboardIndex;
            GridView gridView = FindGridViewForSessionIndex(chessboardIndex);
            if (gridView == null) return;
            
            // 立即更新视图，显示消除后的状态（空棋盘）
            gridView.UpdateDirtyCells();
            
            Debug.Log($"[SceneInitializer] 布局切换前更新GridView {chessboardIndex}");
        }
        
        /// <summary>
        /// 处理游戏失败事件
        /// </summary>
        private void OnGameOver(GameOverEvent evt)
        {
            if (evt == null) return;
            FlushAnalyticsProgress();
            if (evt.IsPlayableAutoEnd)
                playableAnalytics?.StopChallenge();
            else
                IvyPlayableAnalytics.IvyChallengeFailed(playableAnalytics);
            
            isGameEnded = true;
            Debug.Log($"[GameOver] 游戏失败！原因: {evt.Reason}, 最终得分: {evt.FinalScore}, 放置方块数: {evt.TotalBlocksPlaced}");

            // 1014 first plays the authored GameOver feedback (the
            // "Steps exhausted" subtitle).  Only after that sequence finishes
            // do we call the CTA's AdSkip once and reveal EndCardWindow 1.
            if (IsChallengeScene())
            {
                if (challengeEndFlowEnabled)
                {
                    BeginChallengeGameOverEndFlow(evt.Reason);
                }
                else
                {
                    ShowConfiguredEndCard($"game over: {evt.Reason}");
                }
                return;
            }
            
            // Special levels keep the configured tail card visible. Preserve
            // the original template behavior for ordinary scenes.
            if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
            {
                AdSkip();
            }
        }
        
        /// <summary>
        /// 处理游戏胜利事件
        /// </summary>
        private void OnGameWin(GameWinEvent evt)
        {
            if (evt == null) return;
            // Snapshot the actual final score/goals before closing the round,
            // even when a score-win listener ran before the analytics listener.
            FlushAnalyticsProgress();
            IvyPlayableAnalytics.IvyChallengeSolved(playableAnalytics);
            
            isGameEnded = true;
            Debug.Log($"[GameWin] 游戏胜利！最终得分: {evt.FinalScore}, 放置方块数: {evt.TotalBlocksPlaced}");

            // Scenes without the original win Spine keep their previous
            // immediate end-card behavior.  Scene 1014 is completed by the
            // controller only after the real "show" animation finishes.
            if (winSpineController == null)
            {
                CompleteWinSequence();
            }
        }
        
        /// <summary>
        /// 处理布局切换事件
        /// </summary>
        private void OnLayoutChanged(LayoutChangedEvent evt)
        {
            if (evt == null || evt.Chessboard == null) return;
            
            // 使用协程延迟执行布局切换
            StartCoroutine(DelayedLayoutChange(evt));
        }
        
        /// <summary>
        /// 延迟执行布局切换的协程
        /// </summary>
        private IEnumerator DelayedLayoutChange(LayoutChangedEvent evt)
        {
            // 等待配置的延迟时间
            if (layoutChangeDelay > 0)
            {
                yield return new WaitForSeconds(layoutChangeDelay);
            }
            
            int chessboardIndex = evt.ChessboardIndex;
            GridView gridView = FindGridViewForChessboard(evt.Chessboard);
            if (gridView == null) yield break;
            
            Debug.Log($"[SceneInitializer] 更新GridView {chessboardIndex}，新布局: {evt.NewGridEntry?.GridName}");
            
            // 重新初始化GridView
            gridView.Initialize(evt.Chessboard, cellViewPool);
            
            // 更新背景图
            if (evt.NewGridEntry != null)
            {
                gridView.SetBackgroundSprite(evt.NewGridEntry.BackgroundSprite, evt.NewGridEntry.BoardImageScale);
            }
            
            // 更新反馈系统中的映射
            if (feedbackDispatcher != null)
            {
                feedbackDispatcher.RegisterGridView(evt.Chessboard, gridView);
            }
        }

        /// <summary>
        /// 初始化响应式布局系统
        /// </summary>
        private void InitializeResponsiveLayout()
        {
            // 创建方向检测器
            orientationDetector = gameObject.AddComponent<OrientationDetector>();
            orientationDetector.Initialize();

            // 创建布局切换器
            layoutSwitcher = gameObject.AddComponent<LayoutSwitcher>();
            layoutSwitcher.Initialize(orientationDetector, eventBus, levelConfig);

            Debug.Log($"响应式布局系统初始化完成，当前方向: {orientationDetector.CurrentOrientation}");
        }

        /// <summary>
        /// 处理布局方向切换事件
        /// 当屏幕方向变化时，更新所有GridView的位置和缩放
        /// </summary>
        private void OnLayoutOrientationChanged(LayoutOrientationChangedEvent evt)
        {
            if (evt == null || levelConfig == null) return;

            var initialGrids = levelConfig.GetAllInitialGrids();
            if (initialGrids == null) return;

            Debug.Log($"[SceneInitializer] 布局方向切换: {evt.OldOrientation} -> {evt.NewOrientation}");

            for (int i = 0; i < gridViews.Count && i < initialGrids.Count; i++)
            {
                var gridView = gridViews[i];
                if (gridView == null) continue;

                int sessionIndex = gameSession?.Chessboards?.IndexOf(gridView.Chessboard) ?? i;
                if (sessionIndex < 0 || sessionIndex >= initialGrids.Count)
                {
                    continue;
                }

                var configEntry = initialGrids[sessionIndex];
                if (configEntry == null) continue;

                try
                {
                    // 获取目标方向的布局数据
                    var layoutData = configEntry.GetLayoutForOrientation(evt.NewOrientation);

                    // 检查是否有配置，没有则记录警告
                    if (!configEntry.HasLayoutForOrientation(evt.NewOrientation))
                    {
                        Debug.LogWarning($"GridConfigEntry '{configEntry.GridName}' 没有 {evt.NewOrientation} 方向的布局配置，使用默认值");
                    }

                    // 更新GridView位置
                    gridView.transform.localPosition = new Vector3(
                        layoutData.ScreenPosition.x,
                        layoutData.ScreenPosition.y,
                        0
                    );

                    // 更新缩放区域
                    UpdateGridViewFitToArea(gridView, layoutData);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"布局切换失败 GridView[{i}]: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 更新GridView的自适应区域
        /// </summary>
        private void UpdateGridViewFitToArea(GridView gridView, Configs.OrientationLayoutData layoutData)
        {
            // 通过重新计算CellSize来应用新的FitToArea
            var chessboard = gridView.Chessboard;
            if (chessboard != null)
            {
                chessboard.RecalculateCellSize(layoutData.FitToArea, layoutData.ScaleFactor);
                gridView.RefreshAll();
            }
        }

        /// <summary>
        /// 创建基础设施（事件总线、对象池等）
        /// </summary>
        private void CreateInfrastructure()
        {
            // 创建事件总线
            eventBus = new EventBus();

            // 创建对象池
            if (cellViewPrefab != null)
            {
                cellViewPool = new CellViewPool(cellViewPrefab, transform, 100);
            }

            blockViewPool = new BlockViewPool(transform, 50);

            Debug.Log("基础设施创建完成");
        }

        /// <summary>
        /// 初始化游戏会话
        /// </summary>
        private void InitializeGameSession()
        {
            gameSession = new GameSession();
            gameSession.Initialize(levelConfig, eventBus, externalShapeQueue);

            Debug.Log($"游戏会话初始化完成，棋盘数量: {gameSession.ChessboardCount}");
            if (IsChallengeScene() && gameSession.ChessboardCount == 0)
            {
                Debug.LogError(
                    "[SceneInitializer] 1014 创建了 0 个棋盘。" +
                    $" GridConfigs={levelConfig?.GridConfigs?.Length ?? 0};" +
                    " 请检查上一条 hydrated refs 日志和 Config/Grid 资源是否成功加载。");
            }
        }

        /// <summary>
        /// 创建所有视图
        /// </summary>
        private void CreateViews()
        {
            EnsureContainersExist();
            CreateGridViews();

            // 绑定 Inspector 挂载的灯带（如果存在）
            GridView mainGridView = FindGridViewForSessionIndex(0);
            if (boardLightStrip != null && mainGridView != null)
            {
                boardLightStrip.Bind(mainGridView);
                boardLightStrip.PlayIntroSequence();
                Debug.Log("[SceneInitializer] 灯带绑定完成");
            }

            Debug.Log($"视图创建完成，GridView数量: {gridViews.Count}");
        }

        private void InitializeWinEffect()
        {
            winBoardCleared = false;
            winSequenceCompleted = false;
            configuredEndCardShown = false;
            challengeEndFlowStarted = false;
            challengeEndFlowAdSkipInvoked = false;
            challengeGameOverSequencePending = false;

            if (winSkeletonData == null)
            {
                return;
            }

            if (winSpineController == null)
            {
                winSpineController = GetComponentInChildren<WinSpineController>(true);
            }

            if (winSpineController == null)
            {
                GameObject controllerObject = new GameObject("WinSpineController");
                controllerObject.transform.SetParent(transform, false);
                winSpineController = controllerObject.AddComponent<WinSpineController>();
            }

            winSpineController.Initialize(
                eventBus,
                winSkeletonData,
                ClearMainBoardForWin,
                CompleteWinSequence);
        }

        private void ClearMainBoardForWin()
        {
            if (winBoardCleared)
            {
                return;
            }

            winBoardCleared = true;
            GridView mainGridView = FindGridViewForSessionIndex(0);
            if (mainGridView == null)
            {
                return;
            }

            mainGridView.Chessboard?.Clear();
            mainGridView.ClearAllHighlights();
            mainGridView.ClearAllPreviews();
            mainGridView.UpdateDirtyCells();
        }

        private void CompleteWinSequence()
        {
            if (winSequenceCompleted)
            {
                return;
            }

            winSequenceCompleted = true;
            ClearMainBoardForWin();

            // light_dead lives below the mechanic overlay.  Do not clear this
            // root at the Spine "clear" event: its opening glow is short, but
            // the original falling shards continue afterwards.  Dispose it
            // only when the original win animation has fully completed.
            MechanicOverlayView[] overlays = GetComponentsInChildren<MechanicOverlayView>(true);
            for (int i = 0; i < overlays.Length; i++)
            {
                overlays[i].ClearForWin();
                overlays[i].gameObject.SetActive(false);
            }

            // WinSpineController calls this method after the authored win
            // animation/completion callback. Keep the required order for the
            // special level: AdSkip once, then the terminal tail card.
            if (IsChallengeScene())
            {
                if (challengeEndFlowEnabled)
                {
                    BeginChallengeWinEndFlow();
                }
                else
                {
                    ShowConfiguredEndCard("win sequence");
                }
                return;
            }

            if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
            {
                AdSkip();
            }
        }

        /// <summary>
        /// 确保容器存在
        /// </summary>
        private void EnsureContainersExist()
        {
            if (gridContainer == null)
            {
                GameObject container = new GameObject("GridContainer");
                container.transform.SetParent(transform);
                gridContainer = container.transform;
            }

            if (shapeContainer == null)
            {
                GameObject container = new GameObject("ShapeContainer");
                container.transform.SetParent(transform);
                shapeContainer = container.transform;
            }

            // Scene references can be present while the referenced container's
            // active flag is lost during Luna scene deserialization.  An
            // inactive parent makes every dynamically-created board/queue
            // object invisible even though the child objects and assets exist.
            if (gridContainer != null && !gridContainer.gameObject.activeSelf)
            {
                gridContainer.gameObject.SetActive(true);
            }

            if (shapeContainer != null && !shapeContainer.gameObject.activeSelf)
            {
                shapeContainer.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// 创建棋盘视图
        /// </summary>
        private void CreateGridViews()
        {
            // Initialize() can be retried by the 1014 WebGL handoff after a
            // partial Resources/scene deserialization.  The previous pass may
            // already have instantiated GridViews under GridContainer; merely
            // clearing this list leaves those old views rendering the authored
            // A_0 InitialBlocks on top of the JSON board.  Dispose the exact
            // runtime views from the previous pass before rebuilding the list.
            for (int oldIndex = 0; oldIndex < gridViews.Count; oldIndex++)
            {
                GridView oldView = gridViews[oldIndex];
                if (oldView == null)
                {
                    continue;
                }

                oldView.gameObject.SetActive(false);
                oldView.Cleanup();
                Destroy(oldView.gameObject);
            }

            // If an earlier partial pass lost its managed list, still remove
            // any orphaned GridView objects left under the runtime container.
            // These objects are not authored in 1014 (the scene container is
            // empty), and leaving one alive is enough to keep the native U
            // shape visible after the JSON board has been applied.
            if (gridContainer != null)
            {
                GridView[] orphanedViews = gridContainer.GetComponentsInChildren<GridView>(true);
                for (int orphanIndex = 0; orphanIndex < orphanedViews.Length; orphanIndex++)
                {
                    GridView orphanedView = orphanedViews[orphanIndex];
                    if (orphanedView == null || gridViews.Contains(orphanedView))
                    {
                        continue;
                    }

                    orphanedView.gameObject.SetActive(false);
                    orphanedView.Cleanup();
                    Destroy(orphanedView.gameObject);
                }
            }
            gridViews.Clear();

            // 获取所有初始布局（每个槽位的LayoutIndex=0）
            List<GridConfigEntry> initialGrids;
            try
            {
                initialGrids = levelConfig?.GetAllInitialGrids();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SceneInitializer] 获取初始棋盘布局失败: {ex}");
                if (IsChallengeScene())
                {
                    HydrateChallengeLevelReferences();
                    initialGrids = levelConfig?.GetAllInitialGrids();
                }
                else
                {
                    return;
                }
            }

            if (initialGrids == null)
            {
                Debug.LogError("[SceneInitializer] 初始棋盘布局为空，未创建 GridView。");
                return;
            }

            Debug.Log(
                $"[SceneInitializer] 开始创建 GridView：sessionBoards={gameSession?.ChessboardCount ?? 0}, " +
                $"initialGrids={initialGrids.Count}, prefab={gridViewPrefab != null}, " +
                $"containerActive={gridContainer != null && gridContainer.gameObject.activeInHierarchy}");

            for (int i = 0; i < gameSession.ChessboardCount && i < initialGrids.Count; i++)
            {
                try
                {
                    Chessboard chessboard = gameSession.GetChessboard(i);
                    GridConfigEntry configEntry = initialGrids[i];
                    if (chessboard == null || configEntry == null)
                    {
                        Debug.LogError($"[SceneInitializer] GridView[{i}] 数据为空，跳过创建。");
                        continue;
                    }

                    GridView gridView = CreateGridView(chessboard, configEntry);
                    if (gridView == null)
                    {
                        Debug.LogError($"[SceneInitializer] GridView[{i}] 创建结果为空。");
                        continue;
                    }

                    gridView.gameObject.SetActive(true);
                    gridViews.Add(gridView);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[SceneInitializer] 创建 GridView[{i}] 失败: {ex}");
                }
            }

            Debug.Log($"[SceneInitializer] GridView 创建完成：{gridViews.Count}/{gameSession.ChessboardCount}");
        }

        private GridView FindGridViewForChessboard(Chessboard chessboard)
        {
            if (chessboard == null || gridViews == null)
            {
                return null;
            }

            for (int i = 0; i < gridViews.Count; i++)
            {
                GridView view = gridViews[i];
                if (view != null && view.Chessboard == chessboard)
                {
                    return view;
                }
            }

            return null;
        }

        private GridView FindGridViewForSessionIndex(int chessboardIndex)
        {
            if (gameSession?.Chessboards == null || chessboardIndex < 0 || chessboardIndex >= gameSession.Chessboards.Count)
            {
                return null;
            }

            return FindGridViewForChessboard(gameSession.Chessboards[chessboardIndex]);
        }

        /// <summary>
        /// 创建单个棋盘视图
        /// </summary>
        private GridView CreateGridView(Chessboard chessboard, GridConfigEntry configEntry)
        {
            GridView gridView;

            if (gridViewPrefab != null)
            {
                gridView = Instantiate(gridViewPrefab, gridContainer);
            }
            else
            {
                GameObject gridObj = new GameObject($"GridView_{configEntry.GridName}");
                gridObj.transform.SetParent(gridContainer);
                gridView = gridObj.AddComponent<GridView>();
            }

            // 根据当前屏幕方向获取布局数据
            var currentOrientation = OrientationDetector.DetectOrientation(Screen.width, Screen.height);
            var layoutData = configEntry.GetLayoutForOrientation(currentOrientation);

            // 设置位置（使用当前方向的布局）
            gridView.transform.localPosition = new Vector3(
                layoutData.ScreenPosition.x,
                layoutData.ScreenPosition.y,
                0
            );

            // 应用自适应区域
            if (layoutData.FitToArea != Vector2.zero)
            {
                chessboard.RecalculateCellSize(layoutData.FitToArea, layoutData.ScaleFactor);
            }

            Sprite backgroundSprite = configEntry.BackgroundSprite;
            if (backgroundSprite == null
                && hasLegacyMechanicJson
                && string.Equals(configEntry.GridName, "A_0", System.StringComparison.OrdinalIgnoreCase))
            {
                // A missing serialized sprite should still use the authored
                // 1014 board art when the Resources reference is available.
                backgroundSprite = Resources.Load<Sprite>("Art/Background/bg");
            }

            // Source slots without board art render over the scene background.
            // This also applies to 1004: its shared GridView prefab has a white
            // fallback, which otherwise produces three solid queue rectangles.
            bool hideEmptyShapeSlotBackground = backgroundSprite == null
                && chessboard?.Config != null
                && chessboard.Config.AllowRemoveShape
                && !chessboard.Config.AllowPlaceShape;
            gridView.SetEmptyShapeSlotBackgroundHidden(hideEmptyShapeSlotBackground);

            // 初始化
            ConfigureShapeQueueVisuals(gridView);
            gridView.Initialize(chessboard, cellViewPool);

            // Always apply the configured sprite, including a null value.  A
            // null/missing WebGL sprite must select GridView's visible fallback
            // background; skipping the call leaves the prefab's empty
            // SpriteRenderer in place while its CellView backgrounds are
            // transparent, making the entire board appear to be missing.
            gridView.SetBackgroundSprite(backgroundSprite, configEntry.BoardImageScale);

            return gridView;
        }

        private void ConfigureShapeQueueVisuals(GridView gridView)
        {
            if (gridView == null) return;

            gridView.ConfigureShapeQueueVisuals(
                enableShapeQueueShadow,
                shapeQueueShadowColor,
                shapeQueueShadowOffset,
                shapeQueueShadowScale,
                shapeQueueShadowSortingOrder,
                enableShapeQueueRefillAnimation,
                shapeQueueRefillStartScale,
                shapeQueueRefillAnimationDuration);
        }

        /// <summary>
        /// 设置输入和交互
        /// </summary>
        private void SetupInputAndInteraction()
        {
            // 获取或创建 InputHandler
            inputHandler = GetComponent<InputHandler>();
            if (inputHandler == null)
            {
                inputHandler = gameObject.AddComponent<InputHandler>();
            }

            // 获取或创建 BoardInteractionController
            interactionController = GetComponent<BoardInteractionController>();
            if (interactionController == null)
            {
                interactionController = gameObject.AddComponent<BoardInteractionController>();
            }

            // 初始化交互控制器
            interactionController.Initialize(gameSession, eventBus, gridViews);
            
            // 初始化自动提示控制器（如果挂载了的话）
            if (idlePlacementHintController != null)
            {
                idlePlacementHintController.Initialize(gameSession, inputHandler, interactionController, gridViews);
                Debug.Log("无操作自动提示控制器已挂载并初始化");
            }

            Debug.Log("输入和交互系统设置完成");
        }

        /// <summary>
        /// 初始化特效系统
        /// </summary>
        private void InitializeEffects()
        {
            InitializeFeedbackSystem();
        }
        
        /// <summary>
        /// 初始化统一反馈系统
        /// </summary>
        private void InitializeFeedbackSystem()
        {
            if (feedbackDispatcher == null)
            {
                feedbackDispatcher = GetComponent<FeedbackDispatcher>();
            }

            if (feedbackDispatcher == null)
            {
                feedbackDispatcher = gameObject.AddComponent<FeedbackDispatcher>();
            }

            feedbackDispatcher.Initialize(eventBus);

            BindChallengeGameOverFeedback();

            // 注册所有 GridView 到 FeedbackDispatcher
            for (int i = 0; i < gameSession.ChessboardCount; i++)
            {
                Chessboard chessboard = gameSession.GetChessboard(i);
                GridView gridView = FindGridViewForChessboard(chessboard);
                if (chessboard != null && gridView != null)
                {
                    feedbackDispatcher.RegisterGridView(chessboard, gridView);
                }
            }

            Debug.Log("反馈系统初始化完成（FeedbackDispatcher）");
        }

        /// <summary>
        /// 初始化音频系统（已整合到 FeedbackDispatcher）
        /// </summary>
        private void InitializeAudio()
        {
            // 音频通过 SoundFeedbackPlayer 处理
            Debug.Log("音频系统已整合到 FeedbackDispatcher（通过 SoundFeedbackPlayer）");
        }

        /// <summary>
        /// 创建形状视图（用于拖动预览）
        /// </summary>
        public ShapeView CreateShapeView(Shape shape, float cellSize, GridConfig gridConfig = null)
        {
            ShapeView shapeView;

            if (shapeViewPrefab != null)
            {
                shapeView = Instantiate(shapeViewPrefab, shapeContainer);
            }
            else
            {
                GameObject shapeObj = new GameObject("ShapeView");
                shapeObj.transform.SetParent(shapeContainer);
                shapeView = shapeObj.AddComponent<ShapeView>();
            }

            shapeView.Initialize(shape, cellSize, gridConfig, blockViewPool);
            return shapeView;
        }

        /// <summary>
        /// 加载新关卡
        /// </summary>
        public void LoadLevel(LevelConfig newLevelConfig)
        {
            if (newLevelConfig == null)
            {
                Debug.LogError("SceneInitializer: 新关卡配置为空!");
                return;
            }

            BeginAnalyticsRound();

            // 清理现有视图
            Cleanup();

            // 设置新配置
            levelConfig = newLevelConfig;

            // Some Luna/WebGL entry points reload a LevelConfig through this
            // public method instead of calling Initialize().  The old path
            // recreated the authored ChallengeLevel A_0 board and never
            // handed it back to MechanicPreviewBridge, so the screen fell
            // back to the red/yellow/blue editor U-shape even though the
            // embedded special JSON was valid.  Keep this reload path in the
            // same challenge-only handoff as the normal scene bootstrap.
            bool isChallengeLevel = newLevelConfig.EnableSpecialMechanics;
            string effectivePreviewJson = null;
            Manager.ConfigManager configManager = Manager.ConfigManager.Instance;
            if (isChallengeLevel)
            {
                string externalPreviewJson = configManager != null
                    ? configManager.ExternalPreviewJson
                    : null;
                string embeddedPreviewJson = newLevelConfig.SpecialMechanicJson;

                effectivePreviewJson = MechanicPreviewBridge.IsLegacyMechanicJson(externalPreviewJson)
                    ? externalPreviewJson
                    : (MechanicPreviewBridge.IsLegacyMechanicJson(embeddedPreviewJson)
                        ? embeddedPreviewJson
                        : null);
                hasLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(effectivePreviewJson);
                externalShapeQueue = null;

                if (hasLegacyMechanicJson)
                {
                    ApplySpecialRuntimeConfiguration(newLevelConfig, configManager);
                }
            }

            if ((isChallengeLevel && hasLegacyMechanicJson) || (configManager != null
                && (configManager.UseConfigManagerGameRules || !configManager.UsePlatformConfig)))
            {
                ApplySpecialRuleOverrides(configManager);
            }

            // 重新初始化
            InitializeGameSession();
            InitializeWinEffect();
            CreateViews();
            SetupInputAndInteraction();
            InitializeEffects();
            InitializeAudio();
            InitializeReferenceImageOverlay();

            if (hasLegacyMechanicJson)
            {
                EnsureMechanicPreviewBridge(effectivePreviewJson);
            }
        }

        /// <summary>
        /// 清理资源
        /// </summary>
        public void Cleanup()
        {
            RestoreSpecialBlockCollection();

            // 清理游戏会话
            gameSession?.Cleanup();

            // 清理参考图覆盖
            referenceImageOverlay?.Dispose();
            referenceImageOverlay = null;
            
            // 清理棋盘视图
            foreach (var gridView in gridViews)
            {
                if (gridView != null)
                {
                    gridView.Cleanup();
                    Destroy(gridView.gameObject);
                }
            }
            gridViews.Clear();
        }

        private void Update()
        {
            // Keep all special Game Rules synchronized with the Playground
            // object, including values injected after Start.  This is kept
            // outside the isGameStarted guard so edits made before the first
            // interaction are captured as well.
            RefreshSpecialRuleOverrides();

            RefreshAnalyticsConfiguration();
            FlushAnalyticsProgress();

            if (isGameStarted && !isGameEnded)
            {
                float effectiveTimeLimit = timeLimit;
                float effectiveAutoSkipStep6 = autoSkipStep6;

                // TimeLimit 逻辑
                if (effectiveTimeLimit > 0)
                {
                    currentTime += Time.deltaTime;
                    FlushAnalyticsProgress();
                    if (currentTime >= effectiveTimeLimit)
                    {
                        TriggerTimeLimitSequence();
                        gameSession?.GameOver(isPlayableAutoEnd: true);
                        if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
                        {
                            AdSkip();
                        }
                    }
                }

                // AutoSkipStep6 逻辑（x秒后跳转商店，仅触发一次）
                if (effectiveAutoSkipStep6 > 0)
                {
                    currentTime6 += Time.deltaTime;
                    FlushAnalyticsProgress();
                    if (currentTime6 >= effectiveAutoSkipStep6)
                    {
                        Debug.Log($"[SceneInitializer] 达到 AutoSkipStep6 时间限制: {effectiveAutoSkipStep6}秒，调用 AdSkip");
                        isGameEnded = true;
                        AdSkip();
                    }
                }
            }

            if (showDebugInfo && gameSession != null)
            {
                // 可以在这里添加调试信息显示
            }

            // 检测屏幕方向变化
            if (orientationDetector != null)
            {
                orientationDetector.CheckForOrientationChange();
            }

            // 更新所有棋盘脏格子。特殊关卡的候选棋盘也沿用普通关卡的
            // GameSession/ShapeQueueManager 数据通路，不再由 legacy JSON
            // blockQueue 独占刷新。
            for (int i = 0; i < gridViews.Count; i++)
            {
                GridView view = gridViews[i];
                if (view == null)
                {
                    continue;
                }

                view.UpdateDirtyCells();
            }
        }

        private void ApplySpecialRuntimeConfiguration(LevelConfig source, Manager.ConfigManager manager)
        {
            if (source == null || source.BlockTypeCollection == null || manager == null)
            {
                return;
            }

            if (originalSpecialBlockCollection == null)
            {
                originalSpecialBlockCollection = source.BlockTypeCollection;
            }

            runtimeSpecialBlockCollection = ExternalBlockTypeResolver.CloneAndCompleteCollection(
                originalSpecialBlockCollection,
                manager);
            if (runtimeSpecialBlockCollection != null)
            {
                source.BlockTypeCollection = runtimeSpecialBlockCollection;
                Debug.Log("[ChallengeLevel] Applied ConfigManager normal-block replacement collection.");
            }
        }

        private void ApplySpecialRuleOverrides(Manager.ConfigManager manager)
        {
            if (manager == null)
            {
                return;
            }

            CaptureSceneRuleSnapshot();
            // End-flow presentation is independent from the platform's seven
            // step/time rules and is intentionally outside the master switch.
            challengeEndFlowEnabled = manager.EnableChallengeEndFlow;
            if (!manager.UsePlatformConfig)
            {
                timeLimit = sceneTimeLimit;
                autoSkipStep = sceneAutoSkipStep;
                autoSkipStep2 = sceneAutoSkipStep2;
                autoSkipStep3 = sceneAutoSkipStep3;
                autoSkipStep4 = sceneAutoSkipStep4;
                autoSkipStep6 = sceneAutoSkipStep6;
                autoSkipStep7 = sceneAutoSkipStep7;
                return;
            }

            timeLimit = Mathf.Max(0f, manager.TimeLimit);
            autoSkipStep = NormalizeStepRule(manager.AutoSkipStep);
            autoSkipStep2 = NormalizeStepRule(manager.AutoSkipStep2);
            autoSkipStep3 = NormalizeStepRule(manager.AutoSkipStep3);
            autoSkipStep4 = NormalizeStepRule(manager.AutoSkipStep4);
            autoSkipStep6 = Mathf.Max(0f, manager.AutoSkipStep6);
            autoSkipStep7 = NormalizeStepRule(manager.AutoSkipStep7);
        }

        private void CaptureSceneRuleSnapshot()
        {
            if (sceneRuleSnapshotCaptured) return;
            sceneTimeLimit = timeLimit;
            sceneAutoSkipStep = autoSkipStep;
            sceneAutoSkipStep2 = autoSkipStep2;
            sceneAutoSkipStep3 = autoSkipStep3;
            sceneAutoSkipStep4 = autoSkipStep4;
            sceneAutoSkipStep6 = autoSkipStep6;
            sceneAutoSkipStep7 = autoSkipStep7;
            sceneRuleSnapshotCaptured = true;
        }

        private static float NormalizeStepRule(float value)
        {
            return value <= 0f ? 0f : Mathf.Max(1f, value);
        }

        /// <summary>
        /// Re-reads the special-level Game Rules from ConfigManager.  Luna
        /// applies Playground values asynchronously in WebGL, so applying
        /// them only during Initialize() leaves the private SceneInitializer
        /// copies at their serialized defaults (making the middle-platform
        /// fields appear to do nothing).
        /// </summary>
        private void RefreshSpecialRuleOverrides()
        {
            Manager.ConfigManager manager = Manager.ConfigManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (manager.UsePlatformConfig && !IsChallengeScene() && !manager.UseConfigManagerGameRules) return;

            CaptureSceneRuleSnapshot();
            bool usePlatformRules = manager.UsePlatformConfig;
            bool changed = !specialRuleSnapshotInitialized
                || !Mathf.Approximately(timeLimit, usePlatformRules ? Mathf.Max(0f, manager.TimeLimit) : sceneTimeLimit)
                || !Mathf.Approximately(autoSkipStep, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep) : sceneAutoSkipStep)
                || !Mathf.Approximately(autoSkipStep2, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep2) : sceneAutoSkipStep2)
                || !Mathf.Approximately(autoSkipStep3, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep3) : sceneAutoSkipStep3)
                || !Mathf.Approximately(autoSkipStep4, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep4) : sceneAutoSkipStep4)
                || !Mathf.Approximately(autoSkipStep6, usePlatformRules ? Mathf.Max(0f, manager.AutoSkipStep6) : sceneAutoSkipStep6)
                || !Mathf.Approximately(autoSkipStep7, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep7) : sceneAutoSkipStep7)
                || challengeEndFlowEnabled != manager.EnableChallengeEndFlow;

            if (!changed)
            {
                return;
            }

            bool hadSnapshot = specialRuleSnapshotInitialized;
            ApplySpecialRuleOverrides(manager);
            specialRuleSnapshotInitialized = true;

            // A live edit should start counting from the current game state,
            // not reuse a trigger calculated from the previous rule values.
            if (hadSnapshot && isGameStarted)
            {
                if (playableAnalytics != null && playableAnalytics.Started && !playableAnalytics.Ended
                    && playableAnalytics.ProgressMode == IvyAnalyticsProgressMode.Countdown)
                {
                    analyticsRulesChanged = true;
                    playableAnalytics.InvalidateProgress();
                    Debug.LogWarning("[IvyAnalytics] Live rule edit reset the gameplay timer. Progress is disabled until the playable is reopened.");
                }
                autoSkipStepTriggeredAt = -1;
                autoSkipStep7NextTrigger = 0;
                autoSkipStep7CurrentInterval = 0;
                currentTime = 0f;
                currentTime6 = 0f;
            }

            Debug.Log(
                $"[SceneInitializer] Game Rules synchronized: " +
                $"time={timeLimit}, step={autoSkipStep}, loop={autoSkipStep2}, " +
                $"pickup={autoSkipStep3}, tailStep={autoSkipStep4}, " +
                $"shopSeconds={autoSkipStep6}, progressive={autoSkipStep7}, " +
                $"challengeEndFlow={challengeEndFlowEnabled}");
        }

        private void RestoreSpecialBlockCollection()
        {
            if (originalSpecialBlockCollection == null || levelConfig == null)
            {
                runtimeSpecialBlockCollection = null;
                return;
            }

            if (levelConfig.BlockTypeCollection == runtimeSpecialBlockCollection)
            {
                levelConfig.BlockTypeCollection = originalSpecialBlockCollection;
            }

            runtimeSpecialBlockCollection = null;
            originalSpecialBlockCollection = null;
        }

        private void ApplySpecialImageOverrides(Manager.ConfigManager manager)
        {
            if (!hasLegacyMechanicJson || manager == null)
            {
                return;
            }

            if (manager.BGPic != null)
            {
                Sprite backgroundSprite = CreateConfigSprite(manager.BGPic);
                Image[] backgrounds = FindSpecialBackgroundImages();
                for (int i = 0; i < backgrounds.Length; i++)
                {
                    if (backgrounds[i] != null)
                    {
                        backgrounds[i].sprite = backgroundSprite;
                        backgrounds[i].color = Color.white;
                    }
                }
            }

            if (manager.WinPic != null)
            {
                Sprite boardSprite = CreateConfigSprite(manager.WinPic);
                for (int i = 0; i < gridViews.Count; i++)
                {
                    GridView view = gridViews[i];
                    if (view?.Chessboard?.Config != null && !view.Chessboard.Config.AllowRemoveShape)
                    {
                        // Preserve the scale already supplied by the active
                        // GridConfigEntry.  Passing Vector2.one here used to
                        // overwrite ChallengeLevel's BoardImageScale after
                        // the board had been initialized, so the visual grid
                        // lines no longer matched the logical cell pitch.
                        view.SetBackgroundSprite(boardSprite);
                        break;
                    }
                }
            }
        }

        private static Image[] FindSpecialBackgroundImages()
        {
            var result = new List<Image>();
            Image[] images = Resources.FindObjectsOfTypeAll<Image>();
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null || !image.gameObject.scene.IsValid())
                {
                    continue;
                }

                string name = image.gameObject.name;
                if (name == "Vertical" || name == "Horizon" || name == "Background")
                {
                    result.Add(image);
                }
            }

            return result.ToArray();
        }

        private static Sprite CreateConfigSprite(Texture2D texture)
        {
            if (texture == null)
            {
                return null;
            }

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private void BindChallengeGameOverFeedback()
        {
            UnbindChallengeGameOverFeedback();

            if (!IsChallengeScene())
            {
                return;
            }

            CanvasActivateFeedbackPlayer[] players =
                Resources.FindObjectsOfTypeAll<CanvasActivateFeedbackPlayer>();
            for (int i = 0; i < players.Length; i++)
            {
                CanvasActivateFeedbackPlayer player = players[i];
                if (player == null
                    || !player.gameObject.scene.IsValid()
                    || !player.isActiveAndEnabled
                    || player.TriggerEvent != GameEventType.GameOver)
                {
                    continue;
                }

                player.SequenceCompleted += OnChallengeGameOverFeedbackCompleted;
                challengeGameOverFeedbackPlayers.Add(player);
                challengeGameOverFeedbackWaitSeconds = Mathf.Max(
                    challengeGameOverFeedbackWaitSeconds,
                    player.Delay + player.SequenceDelay);
            }

            challengeGameOverFeedbackBound = challengeGameOverFeedbackPlayers.Count > 0;
            if (challengeGameOverFeedbackBound)
            {
                Debug.Log(
                    $"[ChallengeLevel] GameOver subtitle sequence bound: "
                    + $"{challengeGameOverFeedbackPlayers.Count} player(s), "
                    + $"wait={challengeGameOverFeedbackWaitSeconds:0.###}s.");
            }
        }

        private void UnbindChallengeGameOverFeedback()
        {
            for (int i = 0; i < challengeGameOverFeedbackPlayers.Count; i++)
            {
                CanvasActivateFeedbackPlayer player = challengeGameOverFeedbackPlayers[i];
                if (player != null)
                {
                    player.SequenceCompleted -= OnChallengeGameOverFeedbackCompleted;
                }
            }

            challengeGameOverFeedbackPlayers.Clear();
            challengeGameOverFeedbackBound = false;
            challengeGameOverFeedbackWaitSeconds = 0f;
            challengeGameOverFeedbackPendingCount = 0;
        }

        private void BeginChallengeGameOverEndFlow(GameOverReason reason)
        {
            if (challengeEndFlowStarted)
            {
                return;
            }

            challengeEndFlowStarted = true;
            challengeGameOverReason = $"game over: {reason}";

            if (!challengeGameOverFeedbackBound)
            {
                CompleteChallengeGameOverEndFlow();
                return;
            }

            challengeGameOverSequencePending = true;
            challengeGameOverFeedbackPendingCount = challengeGameOverFeedbackPlayers.Count;

            if (challengeGameOverFallbackCoroutine != null)
            {
                StopCoroutine(challengeGameOverFallbackCoroutine);
            }

            // The callback is the normal completion path.  The timeout only
            // protects WebGL/Luna builds if a feedback component is disabled
            // between registration and the GameOver dispatch.
            challengeGameOverFallbackCoroutine = StartCoroutine(
                CompleteChallengeGameOverAfterFeedbackTimeout());
        }

        private IEnumerator CompleteChallengeGameOverAfterFeedbackTimeout()
        {
            yield return new WaitForSeconds(
                Mathf.Max(0.05f, challengeGameOverFeedbackWaitSeconds + 0.1f));

            if (challengeGameOverSequencePending)
            {
                Debug.LogWarning(
                    "[ChallengeLevel] GameOver subtitle completion callback was "
                    + "not received before the fallback timeout; continuing the "
                    + "configured end flow.");
                CompleteChallengeGameOverEndFlow();
            }

            challengeGameOverFallbackCoroutine = null;
        }

        private void OnChallengeGameOverFeedbackCompleted()
        {
            if (!challengeGameOverSequencePending)
            {
                return;
            }

            challengeGameOverFeedbackPendingCount = Mathf.Max(
                0,
                challengeGameOverFeedbackPendingCount - 1);
            if (challengeGameOverFeedbackPendingCount == 0)
            {
                CompleteChallengeGameOverEndFlow();
            }
        }

        private void CompleteChallengeGameOverEndFlow()
        {
            if (!challengeGameOverSequencePending && configuredEndCardShown)
            {
                return;
            }

            challengeGameOverSequencePending = false;
            if (challengeGameOverFallbackCoroutine != null)
            {
                StopCoroutine(challengeGameOverFallbackCoroutine);
                challengeGameOverFallbackCoroutine = null;
            }

            InvokeChallengeAdSkipOnce(challengeGameOverReason);
            ShowConfiguredEndCard(challengeGameOverReason);
        }

        private void BeginChallengeWinEndFlow()
        {
            if (challengeEndFlowStarted)
            {
                return;
            }

            challengeEndFlowStarted = true;
            InvokeChallengeAdSkipOnce("win animation");
            ShowConfiguredEndCard("win animation");
        }

        private void InvokeChallengeAdSkipOnce(string reason)
        {
            if (!autoSkipOnGameEnd || challengeEndFlowAdSkipInvoked)
            {
                return;
            }

            challengeEndFlowAdSkipInvoked = true;
            Debug.Log($"[ChallengeLevel] Calling AdSkip once before EndCardWindow 1 ({reason}).");
            AdSkip();
        }

        private bool ShowConfiguredEndCard(string reason)
        {
            // Scene identity is stable in the WebGL bundle, while the legacy
            // JSON flag is initialized asynchronously.  The tail card belongs
            // only to 1014, so this stays isolated from the ordinary scene.
            if (!IsChallengeScene())
            {
                return false;
            }

            if (configuredEndCardShown && endCardWindow != null && endCardWindow.activeSelf)
            {
                return true;
            }

            if (endCardWindow == null)
            {
                Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
                for (int i = 0; i < canvases.Length; i++)
                {
                    Canvas canvas = canvases[i];
                    if (canvas != null
                        && canvas.gameObject.scene.IsValid()
                        && canvas.gameObject.name == "EndCardWindow 1")
                    {
                        endCardWindow = canvas.gameObject;
                        break;
                    }
                }
            }

            if (endCardWindow == null)
            {
                Debug.LogWarning("[ChallengeLevel] Tail-card rule fired but EndCardWindow 1 was not found.");
                return false;
            }

            endCardWindow.transform.localScale = Vector3.one;
            Canvas endCardCanvas = endCardWindow.GetComponent<Canvas>();
            if (endCardCanvas != null)
            {
                endCardCanvas.overrideSorting = true;
                endCardCanvas.sortingOrder = GameplaySortingOrders.EndCard;
#if UNITY_LUNA
                // Luna can deserialize a ScreenSpaceCamera Canvas without its
                // camera reference.  Such a Canvas becomes active but emits no
                // draw calls.  The terminal card is screen UI, so use Overlay
                // only in the WebGL build and keep the authored editor Canvas
                // camera unchanged.
                endCardCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                endCardCanvas.worldCamera = null;
#endif
                endCardCanvas.enabled = true;
            }

            // The imported client card still contains persistent calls to the
            // client's missing EndCardManager type. Bind every orientation's
            // CTA to this scene's real Playable entry point at runtime so the
            // special tail card is actionable without changing the ordinary
            // scene or reintroducing the removed End Card Playground fields.
            Button[] endCardButtons = endCardWindow.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < endCardButtons.Length; i++)
            {
                if (endCardButtons[i] != null)
                {
                    endCardButtons[i].onClick.RemoveListener(OnCtaClicked);
                    endCardButtons[i].onClick.AddListener(OnCtaClicked);
                }
            }

            IvyAnalyticsVisibilityObserver.Observe(endCardWindow);
            endCardWindow.SetActive(true);
            Canvas.ForceUpdateCanvases();
            configuredEndCardShown = true;
            isGameEnded = true;
            Debug.Log($"[ChallengeLevel] Showing configured tail card ({reason}).");
            return true;
        }

        private void LateUpdate()
        {
            if (referenceImageOverlay == null || !referenceImageOverlay.HasReferenceImage)
            {
                return;
            }

            // 每帧强制恢复已放置方块的参考图覆盖 + 预览虚影的参考图覆盖
            referenceImageOverlay.Tick(Time.deltaTime);

            // 拖拽虚影覆盖：如果正在拖拽形状且有有效放置预览，替换虚影 sprite
            // 当预览消失时（ShapeView 移出棋盘），恢复 ShapeView 原始外观
            if (interactionController != null && interactionController.IsDraggingShape)
            {
                var shapeView = interactionController.CurrentShapeView;
                if (shapeView != null && shapeView.Shape != null)
                {
                    bool hasValidPreview = interactionController.HasValidPlacementPreview;
                    referenceImageOverlay.ReapplyGhostOverlay(
                        shapeView,
                        interactionController.CurrentDragGridPosition,
                        hasValidPreview);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnsubscribeFromEvents();
            Cleanup();
        }

#if UNITY_EDITOR
        private void OnGUI()
        {
            if (!showDebugInfo || gameSession == null) return;

            GUILayout.BeginArea(new Rect(10, 10, 200, 150));
            GUILayout.Box("调试信息");
            GUILayout.Label($"关卡: {levelConfig?.LevelName}");
            GUILayout.Label($"状态: {gameSession.State}");
            GUILayout.Label($"棋盘数: {gameSession.ChessboardCount}");
            GUILayout.EndArea();
        }
#endif
    }
}
