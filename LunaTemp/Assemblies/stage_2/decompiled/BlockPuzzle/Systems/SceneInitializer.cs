using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Feedback;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.ReferenceImage;
using BlockPuzzle.UI;
using BlockPuzzle.Views;
using Luna.Unity;
using Manager;
using MechanicPuzzle.Preview;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Systems
{
	public class SceneInitializer : MonoBehaviour
	{
		private IvyPlayableAnalytics playableAnalytics;

		private double analyticsStartingScore;

		private bool analyticsRulesChanged;

		private bool analyticsInvalidWarning;

		private ScoreWinCondition analyticsScoreCondition;

		private int lastAnalyticsCtaFrame = int.MinValue;

		private IvyAnalyticsTimeSource analyticsTimeSource;

		private IvyAnalyticsStepSource analyticsStepSource;

		private int analyticsReadyFrame = -1;

		[Header("关卡配置")]
		[SerializeField]
		private LevelConfig levelConfig;

		[Header("预制体")]
		[SerializeField]
		private GridView gridViewPrefab;

		[SerializeField]
		private ShapeView shapeViewPrefab;

		[SerializeField]
		private CellView cellViewPrefab;

		[Header("容器")]
		[SerializeField]
		private Transform gridContainer;

		[SerializeField]
		private Transform shapeContainer;

		[Header("反馈系统")]
		[SerializeField]
		private FeedbackDispatcher feedbackDispatcher;

		[Header("胜利特效")]
		[SerializeField]
		private SkeletonDataAsset winSkeletonData;

		[Header("UI")]
		[SerializeField]
		private UIManager uiManager;

		[Header("视图扩展")]
		[SerializeField]
		[Tooltip("环绕棋盘的灯带控制器 (可选)")]
		private BoardLightStripController boardLightStrip;

		[SerializeField]
		[Tooltip("无操作自动提示控制器 (可选)")]
		private IdlePlacementHintController idlePlacementHintController;

		[Header("布局切换")]
		[SerializeField]
		[Tooltip("布局切换前的延迟时间（秒），用于等待消除动画播放")]
		private float layoutChangeDelay = 0.3f;

		[Header("形状队列 - 阴影")]
		[SerializeField]
		[Tooltip("一键开启或关闭所有形状队列方块的阴影")]
		private bool enableShapeQueueShadow = true;

		[SerializeField]
		private Color shapeQueueShadowColor = new Color(0f, 0f, 0f, 0.35f);

		[SerializeField]
		[Tooltip("阴影像素偏移（X 向右，Y 向上）")]
		private Vector2 shapeQueueShadowOffset = new Vector2(2f, -2f);

		[SerializeField]
		[Min(0.01f)]
		private float shapeQueueShadowScale = 1f;

		[SerializeField]
		private int shapeQueueShadowSortingOrder = 1;

		[Header("形状队列 - 补齐动画")]
		[SerializeField]
		[Tooltip("一键开启或关闭形状补齐时的弹入动画")]
		private bool enableShapeQueueRefillAnimation = true;

		[SerializeField]
		[Range(0.01f, 1f)]
		private float shapeQueueRefillStartScale = 0.2f;

		[SerializeField]
		[Min(0.01f)]
		private float shapeQueueRefillAnimationDuration = 0.28f;

		[Header("主题系统")]
		[SerializeField]
		[Tooltip("需要改变颜色的主背景 Image (可选)")]
		private Image mainBackgroundImage;

		[SerializeField]
		[Tooltip("需要改变颜色的主背景 SpriteRenderer (可选，兼容旧版)")]
		private SpriteRenderer mainBackgroundRenderer;

		[Header("参考图覆盖")]
		[SerializeField]
		[Tooltip("启用参考图上传替换方块功能")]
		private bool enableReferenceImage = false;

		[SerializeField]
		[Tooltip("参考图按钮（勾选启用后自动显示并绑定点击事件）")]
		private Button referenceImageButton;

		[Header("调试")]
		[SerializeField]
		private bool autoInitialize = true;

		[SerializeField]
		private bool showDebugInfo = false;

		[Header("自动结束条件")]
		[SerializeField]
		[Tooltip("游戏时间限制（秒），0表示不限制")]
		private float timeLimit = 0f;

		[SerializeField]
		[Tooltip("自动跳转步数，0表示不限制")]
		private float autoSkipStep = 0f;

		[SerializeField]
		[Tooltip("循环自动跳转步数（每x步跳转一次），0表示不限制")]
		private float autoSkipStep2 = 0f;

		[SerializeField]
		[Tooltip("拾取x次方块后跳转，0表示不限制")]
		private float autoSkipStep3 = 0f;

		[SerializeField]
		[Tooltip("第x步弹尾卡（显示时间限制UI），0表示不限制")]
		private float autoSkipStep4 = 0f;

		[SerializeField]
		[Tooltip("x秒后跳转商店，0表示不限制")]
		private float autoSkipStep6 = 0f;

		[SerializeField]
		[Tooltip("递进跳转步数（间隔序列为 x → x+1 → x+2 → x+3...），0表示不限制")]
		private float autoSkipStep7 = 0f;

		[SerializeField]
		[Tooltip("游戏失败或胜利后自动调用 AdSkip 跳转；关闭后仍显示结算反馈和尾卡")]
		private bool autoSkipOnGameEnd = true;

		[Header("时间限制 UI")]
		[SerializeField]
		[Tooltip("达到时间限制时立即显示的 Panel")]
		private GameObject timeLimitImmediatePanel;

		[SerializeField]
		[Tooltip("延迟后显示的 Canvas")]
		private Canvas timeLimitDelayedCanvas;

		[Header("尾卡")]
		[SerializeField]
		[Tooltip("特殊关卡的尾卡 Canvas；为空时按场景中的 EndCardWindow 1 自动查找")]
		private GameObject endCardWindow;

		[SerializeField]
		[Tooltip("显示 Canvas 前的等待时间（秒）")]
		private float timeLimitCanvasDelay = 1.5f;

		private Coroutine timeLimitCoroutine;

		private GameSession gameSession;

		private ExternalShapeRoundQueue externalShapeQueue;

		private IEventBus eventBus;

		private List<GridView> gridViews = new List<GridView>();

		private InputHandler inputHandler;

		private BoardInteractionController interactionController;

		private WinSpineController winSpineController;

		private float currentTime = 0f;

		private int currentSteps = 0;

		private int currentPickups = 0;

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

		private readonly List<CanvasActivateFeedbackPlayer> challengeGameOverFeedbackPlayers = new List<CanvasActivateFeedbackPlayer>();

		private BlockTypeCollection originalSpecialBlockCollection;

		private BlockTypeCollection runtimeSpecialBlockCollection;

		private int autoSkipStepTriggeredAt = -1;

		private float currentTime6 = 0f;

		private float autoSkipStep7NextTrigger = 0f;

		private float autoSkipStep7CurrentInterval = 0f;

		private bool specialRuleSnapshotInitialized;

		private bool sceneRuleSnapshotCaptured;

		private float sceneTimeLimit;

		private float sceneAutoSkipStep;

		private float sceneAutoSkipStep2;

		private float sceneAutoSkipStep3;

		private float sceneAutoSkipStep4;

		private float sceneAutoSkipStep6;

		private float sceneAutoSkipStep7;

		private CellViewPool cellViewPool;

		private BlockViewPool blockViewPool;

		private OrientationDetector orientationDetector;

		private LayoutSwitcher layoutSwitcher;

		private ThemeManager themeManager;

		private ReferenceImageOverlayController referenceImageOverlay;

		public IvyPlayableAnalytics Analytics
		{
			get
			{
				EnsureAnalyticsInstance();
				return playableAnalytics;
			}
		}

		public GameSession Session => gameSession;

		public IEventBus EventBus => eventBus;

		public List<GridView> GridViews => gridViews;

		public LevelConfig LevelConfig => levelConfig;

		public ThemeManager ThemeManager => themeManager;

		public bool HasLegacyMechanicJson => hasLegacyMechanicJson;

		public float LayoutChangeDelay
		{
			get
			{
				return layoutChangeDelay;
			}
			set
			{
				layoutChangeDelay = value;
			}
		}

		public static SceneInitializer Instance { get; private set; }

		public void OnCtaClicked()
		{
			if (lastAnalyticsCtaFrame != Time.frameCount)
			{
				lastAnalyticsCtaFrame = Time.frameCount;
				IvyPlayableAnalytics.IvyCtaClicked(Analytics);
				AdSkip();
			}
		}

		public void NotifyAnalyticsEndcardVisibility(bool visible)
		{
			EnsureAnalyticsInstance();
			playableAnalytics.EndcardVisibilityChanged(visible);
		}

		private void EnsureAnalyticsInstance()
		{
			if (playableAnalytics == null)
			{
				playableAnalytics = new IvyPlayableAnalytics();
			}
		}

		private bool AnalyticsSceneIsReady()
		{
			if (!isGameStarted || gameSession == null || gridViews == null || gridViews.Count == 0 || interactionController == null)
			{
				return false;
			}
			GridView mainView = FindGridViewForSessionIndex(0);
			if (mainView == null || !mainView.isActiveAndEnabled)
			{
				return false;
			}
			if (!IsChallengeScene())
			{
				return true;
			}
			MechanicPreviewBridge bridge = GetComponent<MechanicPreviewBridge>();
			return bridge != null && bridge.IsReady;
		}

		private void RefreshAnalyticsConfiguration()
		{
			if (!AnalyticsSceneIsReady())
			{
				return;
			}
			EnsureAnalyticsInstance();
			if (analyticsReadyFrame < 0)
			{
				analyticsReadyFrame = Time.frameCount;
			}
			if (Time.frameCount > analyticsReadyFrame)
			{
				playableAnalytics.SceneReady();
			}
			if (playableAnalytics.Ended)
			{
				return;
			}
			ConfigManager manager = ConfigManager.Instance;
			if (manager == null)
			{
				return;
			}
			playableAnalytics.DebugLog = manager.AnalyticsDebugLog;
			IvyAnalyticsProgressMode mode = (IvyAnalyticsProgressMode)manager.AnalyticsProgressType;
			IvyAnalyticsTimeSource timeSource = ResolveTimeSource((IvyAnalyticsTimeSource)manager.AnalyticsTimeSource, timeLimit, autoSkipStep6);
			double total = GetAnalyticsTotal(mode, manager, timeSource);
			if (!playableAnalytics.Started)
			{
				analyticsTimeSource = timeSource;
				analyticsStepSource = (IvyAnalyticsStepSource)manager.AnalyticsStepSource;
				analyticsStartingScore = gameSession.TotalScore;
				playableAnalytics.Configure(mode, total, analyticsStartingScore, manager.AnalyticsUnlimited25, manager.AnalyticsUnlimited50, manager.AnalyticsUnlimited75);
				if (!playableAnalytics.IsConfigured && !analyticsInvalidWarning)
				{
					analyticsInvalidWarning = true;
					Debug.LogWarning("[IvyAnalytics] Progress configuration has no valid runtime baseline; progress is disabled until configured. Challenge/CTA reporting remains available.");
				}
				if (playableAnalytics.IsConfigured)
				{
					analyticsInvalidWarning = false;
				}
				ConfigureAnalyticsScoreWin(mode, manager.AnalyticsTargetScore);
			}
			else if (!analyticsRulesChanged && (!playableAnalytics.MatchesConfiguration(mode, total, analyticsStartingScore, manager.AnalyticsUnlimited25, manager.AnalyticsUnlimited50, manager.AnalyticsUnlimited75) || (mode == IvyAnalyticsProgressMode.Countdown && analyticsTimeSource != timeSource) || (mode == IvyAnalyticsProgressMode.FixedSteps && analyticsStepSource != (IvyAnalyticsStepSource)manager.AnalyticsStepSource)))
			{
				analyticsRulesChanged = true;
				playableAnalytics.InvalidateProgress();
				Debug.LogWarning("[IvyAnalytics] Rules changed during a challenge. Subsequent progress is disabled for this round; reopen the playable to validate the new configuration. No retry was reported.");
			}
		}

		private static double NearestPositiveLimit(double a, double b)
		{
			if (!(a > 0.0) || !(a < double.PositiveInfinity))
			{
				return (b > 0.0 && b < double.PositiveInfinity) ? b : 0.0;
			}
			if (!(b > 0.0) || !(b < double.PositiveInfinity))
			{
				return a;
			}
			return Math.Min(a, b);
		}

		private static IvyAnalyticsTimeSource ResolveTimeSource(IvyAnalyticsTimeSource requested, double tailLimit, double storeLimit)
		{
			if (requested != IvyAnalyticsTimeSource.Auto)
			{
				return requested;
			}
			double first = NearestPositiveLimit(tailLimit, storeLimit);
			if (first == 0.0)
			{
				return IvyAnalyticsTimeSource.Auto;
			}
			return (first != tailLimit) ? IvyAnalyticsTimeSource.StoreTime : IvyAnalyticsTimeSource.TailCardTime;
		}

		private double GetAnalyticsTotal(IvyAnalyticsProgressMode mode, ConfigManager manager, IvyAnalyticsTimeSource timeSource)
		{
			LevelConfig runtimeLevel = ((gameSession != null) ? gameSession.LevelConfig : null);
			switch (mode)
			{
			case IvyAnalyticsProgressMode.FixedSteps:
			{
				double levelSteps = ((runtimeLevel != null && runtimeLevel.EnableStepLimit) ? runtimeLevel.StepLimit : 0);
				double earlySteps = ((runtimeLevel != null && runtimeLevel.EnableEarlyEndStepLimit) ? runtimeLevel.EarlyEndStepLimit : 0);
				switch (manager.AnalyticsStepSource)
				{
				case AnalyticsStepSourceSelection.自动:
				{
					double levelLimit = NearestPositiveLimit(levelSteps, earlySteps);
					double adLimit = NearestPositiveLimit(Math.Ceiling(autoSkipStep), Math.Ceiling(autoSkipStep4));
					return NearestPositiveLimit(levelLimit, adLimit);
				}
				case AnalyticsStepSourceSelection.关卡总步限:
					return levelSteps;
				case AnalyticsStepSourceSelection.试玩提前结束步数:
					return earlySteps;
				case AnalyticsStepSourceSelection.首次商店跳转步数:
					return Math.Ceiling(autoSkipStep);
				case AnalyticsStepSourceSelection.弹尾卡步数:
					return Math.Ceiling(autoSkipStep4);
				default:
					return 0.0;
				}
			}
			case IvyAnalyticsProgressMode.CollectionGoals:
			{
				double required = 0.0;
				if (gameSession.CollectionTracker != null)
				{
					foreach (var item in gameSession.CollectionTracker.GetAllProgress())
					{
						required += (double)Math.Max(0, item.required);
					}
				}
				return required;
			}
			case IvyAnalyticsProgressMode.Countdown:
				switch (timeSource)
				{
				case IvyAnalyticsTimeSource.TailCardTime:
					return timeLimit;
				case IvyAnalyticsTimeSource.StoreTime:
					return autoSkipStep6;
				default:
					return 0.0;
				}
			case IvyAnalyticsProgressMode.Score:
				return manager.AnalyticsTargetScore;
			default:
				return 0.0;
			}
		}

		private void ConfigureAnalyticsScoreWin(IvyAnalyticsProgressMode mode, int target)
		{
			if (mode == IvyAnalyticsProgressMode.Score && (double)target > analyticsStartingScore)
			{
				if (analyticsScoreCondition == null)
				{
					analyticsScoreCondition = GetComponent<ScoreWinCondition>();
					if (analyticsScoreCondition == null)
					{
						analyticsScoreCondition = base.gameObject.AddComponent<ScoreWinCondition>();
					}
				}
				analyticsScoreCondition.enabled = true;
				analyticsScoreCondition.SetTargetScore(target);
				analyticsScoreCondition.Bind(gameSession, eventBus);
			}
			else if (analyticsScoreCondition != null)
			{
				analyticsScoreCondition.enabled = false;
			}
		}

		private void FlushAnalyticsProgress()
		{
			if (playableAnalytics == null || !playableAnalytics.Started || playableAnalytics.Ended || gameSession == null)
			{
				return;
			}
			switch (playableAnalytics.ProgressMode)
			{
			case IvyAnalyticsProgressMode.FixedSteps:
			case IvyAnalyticsProgressMode.UnlimitedSteps:
				playableAnalytics.UpdatePlacementCount(gameSession.SuccessfulPlacements);
				break;
			case IvyAnalyticsProgressMode.CollectionGoals:
			{
				double collected = 0.0;
				if (gameSession.CollectionTracker != null)
				{
					foreach (var goal in gameSession.CollectionTracker.GetAllProgress())
					{
						collected += (double)Math.Min(Math.Max(0, goal.current), Math.Max(0, goal.required));
					}
				}
				playableAnalytics.UpdateProgress(collected);
				break;
			}
			case IvyAnalyticsProgressMode.Countdown:
				playableAnalytics.UpdateProgress((analyticsTimeSource == IvyAnalyticsTimeSource.StoreTime) ? currentTime6 : currentTime);
				break;
			case IvyAnalyticsProgressMode.Score:
				playableAnalytics.UpdateProgress(gameSession.TotalScore);
				break;
			}
		}

		private void OnAnalyticsScoreChanged(ScoreChangedEvent evt)
		{
			FlushAnalyticsProgress();
		}

		private void OnAnalyticsCollectionChanged(CollectionProgressChangedEvent evt)
		{
			FlushAnalyticsProgress();
		}

		private void BeginAnalyticsRound()
		{
			if (timeLimitCoroutine != null)
			{
				StopCoroutine(timeLimitCoroutine);
				timeLimitCoroutine = null;
			}
			for (int i = 0; i < challengeGameOverFeedbackPlayers.Count; i++)
			{
				if (challengeGameOverFeedbackPlayers[i] != null)
				{
					challengeGameOverFeedbackPlayers[i].Reset();
				}
			}
			UnbindChallengeGameOverFeedback();
			if (endCardWindow != null)
			{
				endCardWindow.SetActive(false);
			}
			if (timeLimitImmediatePanel != null)
			{
				timeLimitImmediatePanel.SetActive(false);
			}
			if (timeLimitDelayedCanvas != null)
			{
				timeLimitDelayedCanvas.gameObject.SetActive(false);
			}
			EnsureAnalyticsInstance();
			playableAnalytics.BeginRound();
			analyticsReadyFrame = -1;
			analyticsRulesChanged = false;
			analyticsInvalidWarning = false;
			if (analyticsScoreCondition != null)
			{
				analyticsScoreCondition.Reset();
			}
			currentSteps = 0;
			currentPickups = 0;
			currentTime = (currentTime6 = 0f);
			autoSkipStepTriggeredAt = -1;
			autoSkipStep7NextTrigger = 0f;
			autoSkipStep7CurrentInterval = 0f;
			specialRuleSnapshotInitialized = false;
			isGameEnded = false;
			isGameStarted = true;
		}

		public void AdSkip()
		{
			playableAnalytics?.StopChallenge();
			Playable.InstallFullGame();
			LifeCycle.GameEnded();
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
			else
			{
				Instance = this;
			}
		}

		private void Start()
		{
			if (autoInitialize)
			{
				Initialize();
				StartCoroutine(RetryChallengeInitialization());
			}
		}

		private IEnumerator RetryChallengeInitialization()
		{
			for (int attempt = 1; attempt <= 6; attempt++)
			{
				yield return null;
				ResolveChallengeRuntimeReferences();
				if (!IsChallengeScene())
				{
					yield break;
				}
				if (gameSession == null || gameSession.ChessboardCount <= 0 || gridViews == null || gridViews.Count <= 0)
				{
					Debug.LogWarning($"[SceneInitializer] 1014 首次初始化后仍无完整视图，重试初始化 {attempt}/{6}。");
					Initialize();
					continue;
				}
				MechanicPreviewBridge bridge = GetComponent<MechanicPreviewBridge>();
				if (bridge == null)
				{
					bridge = base.gameObject.AddComponent<MechanicPreviewBridge>();
					Debug.LogWarning("[SceneInitializer] 1014 special bridge was missing after infrastructure creation; created a retry instance.");
				}
				if (bridge.IsReady)
				{
					EnsureChallengeViewsVisible();
					yield break;
				}
				Debug.LogWarning($"[SceneInitializer] 1014 基础棋盘已创建但特殊关卡尚未接管，重试桥接 {attempt}/{6}。");
				try
				{
					bridge.ApplyConfiguredLevelToCurrentSession();
				}
				catch (Exception ex)
				{
					Debug.LogError($"[SceneInitializer] 1014 重试桥接失败 {attempt}/{6}: {ex}");
				}
				if (bridge.IsReady)
				{
					EnsureChallengeViewsVisible();
					Debug.Log("[SceneInitializer] 1014 special bridge handoff completed during retry.");
					yield break;
				}
			}
			MechanicPreviewBridge finalBridge = GetComponent<MechanicPreviewBridge>();
			if (gameSession == null || gameSession.ChessboardCount == 0 || gridViews == null || gridViews.Count == 0 || finalBridge == null || !finalBridge.IsReady)
			{
				Debug.LogError("[SceneInitializer] 1014 重试结束后特殊关卡仍未接管；请查看同批次 ExternalPreview/MechanicPreview 日志。");
			}
		}

		public void Initialize()
		{
			string initializationPhase = "start";
			string effectivePreviewJson = null;
			try
			{
				initializationPhase = "ResolveChallengeRuntimeReferences";
				ResolveChallengeRuntimeReferences();
				IvyEndcardTracker.WatchEndcard(timeLimitImmediatePanel, timeLimitDelayedCanvas);
				if (levelConfig == null)
				{
					Debug.LogError("SceneInitializer: LevelConfig 未设置!");
					return;
				}
				Debug.Log("开始初始化场景: " + levelConfig.LevelName);
				ConfigManager configManager = ConfigManager.Instance;
				LevelConfig sourceLevelConfig = levelConfig;
				bool isChallengeLevel = sourceLevelConfig.EnableSpecialMechanics;
				string embeddedSpecialJson = sourceLevelConfig.SpecialMechanicJson;
				string externalPreviewJson = ((configManager != null) ? configManager.ExternalPreviewJson : null);
				bool externalIsLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(externalPreviewJson);
				bool embeddedIsLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(embeddedSpecialJson);
				if (isChallengeLevel)
				{
					if (!string.IsNullOrWhiteSpace(externalPreviewJson) && !externalIsLegacyMechanicJson)
					{
						Debug.LogWarning("[ChallengeLevel] ExternalPreviewJson 不是 legacy 特殊关卡协议，已忽略该值并回退到 ChallengeLevel 内嵌 JSON。");
					}
					effectivePreviewJson = (externalIsLegacyMechanicJson ? externalPreviewJson : (embeddedIsLegacyMechanicJson ? embeddedSpecialJson : externalPreviewJson));
				}
				else
				{
					effectivePreviewJson = ((!string.IsNullOrWhiteSpace(externalPreviewJson)) ? externalPreviewJson : null);
				}
				int previewJsonLength = effectivePreviewJson?.Length ?? 0;
				Debug.Log($"[ExternalPreview] Playground input length: {previewJsonLength}");
				hasLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(isChallengeLevel ? effectivePreviewJson : null);
				Debug.Log($"[ChallengeLevel] source={isChallengeLevel}, " + $"externalLength={externalPreviewJson?.Length ?? 0}, " + $"embeddedLength={embeddedSpecialJson?.Length ?? 0}, " + $"externalLegacy={externalIsLegacyMechanicJson}, " + $"embeddedLegacy={embeddedIsLegacyMechanicJson}, " + $"selectedLegacy={hasLegacyMechanicJson}");
				if (hasLegacyMechanicJson || (configManager != null && (configManager.UseConfigManagerGameRules || !configManager.UsePlatformConfig)))
				{
					ApplySpecialRuleOverrides(configManager);
				}
				if (hasLegacyMechanicJson)
				{
					ApplySpecialRuntimeConfiguration(sourceLevelConfig, configManager);
				}
				if (hasLegacyMechanicJson)
				{
					EnsureMechanicAudioPlayer();
				}
				try
				{
					if (hasLegacyMechanicJson)
					{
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
						levelConfig = ExternalPreviewConfigAdapter.Build(sourceLevelConfig, externalPreviewJson, isChallengeLevel ? configManager : null, out externalShapeQueue);
					}
				}
				catch (Exception ex2)
				{
					levelConfig = sourceLevelConfig;
					externalShapeQueue = null;
					Debug.LogError("[ExternalPreview] Runtime adaptation failed; using template configuration. " + ex2.Message);
				}
				currentTime = 0f;
				currentSteps = 0;
				initializationPhase = "CreateInfrastructure";
				CreateInfrastructure();
				initializationPhase = "InitializeGameSession";
				InitializeGameSession();
				initializationPhase = "CreateViews";
				CreateViews();
				initializationPhase = "InitializeWinEffect";
				InitializeWinEffect();
				initializationPhase = "SetupInputAndInteraction";
				SetupInputAndInteraction();
				initializationPhase = "InitializeEffects";
				InitializeEffects();
				initializationPhase = "InitializeAudio";
				InitializeAudio();
				initializationPhase = "SubscribeToEvents";
				SubscribeToEvents();
				initializationPhase = "InitializeResponsiveLayout";
				InitializeResponsiveLayout();
				initializationPhase = "InitializeThemeSystem";
				InitializeThemeSystem();
				initializationPhase = "ApplySpecialImageOverrides";
				ApplySpecialImageOverrides(configManager);
				initializationPhase = "InitializeReferenceImageOverlay";
				InitializeReferenceImageOverlay();
				initializationPhase = "EnsureMechanicPreviewBridge";
				EnsureMechanicPreviewBridge(effectivePreviewJson);
				isGameStarted = true;
				Debug.Log("场景初始化完成!");
			}
			catch (Exception ex)
			{
				Debug.LogError("[SceneInitializer] 初始化阶段失败 phase=" + initializationPhase + "; " + $"scene={base.gameObject?.scene.name}; level={levelConfig?.name}; exception={ex}");
				if (IsChallengeScene())
				{
					RecoverChallengeInitialization(effectivePreviewJson, initializationPhase);
				}
			}
		}

		private void ResolveChallengeRuntimeReferences()
		{
			LevelConfig packagedChallengeLevel = Resources.Load<LevelConfig>("Config/Level/ChallengeLevel");
			bool currentConfigIsLegacy = levelConfig != null && levelConfig.EnableSpecialMechanics && MechanicPreviewBridge.IsLegacyMechanicJson(levelConfig.SpecialMechanicJson);
			if (((base.gameObject != null && string.Equals(base.gameObject.scene.name, "1014", StringComparison.OrdinalIgnoreCase)) || (levelConfig != null && levelConfig.EnableSpecialMechanics)) && (levelConfig == null || (!currentConfigIsLegacy && packagedChallengeLevel != null)) && packagedChallengeLevel != null && MechanicPreviewBridge.IsLegacyMechanicJson(packagedChallengeLevel.SpecialMechanicJson))
			{
				levelConfig = packagedChallengeLevel;
				Debug.Log("[SceneInitializer] 1014 resolved packaged ChallengeLevel asset as the authoritative level configuration.");
			}
			if (IsChallengeScene())
			{
				if (gridViewPrefab == null)
				{
					gridViewPrefab = Resources.Load<GridView>("Prefab/GridView");
				}
				if (shapeViewPrefab == null)
				{
					shapeViewPrefab = Resources.Load<ShapeView>("Prefab/ShapeView ");
				}
				if (cellViewPrefab == null)
				{
					cellViewPrefab = Resources.Load<CellView>("Prefab/CellView");
				}
				HydrateChallengeLevelReferences();
				string[] obj = new string[5]
				{
					"[SceneInitializer] 1014 runtime refs: ",
					$"level={levelConfig != null}, gridPrefab={gridViewPrefab != null}, ",
					$"shapePrefab={shapeViewPrefab != null}, cellPrefab={cellViewPrefab != null}, ",
					null,
					null
				};
				obj[3] = $"gridConfigs={(levelConfig?.GridConfigs?.Length).GetValueOrDefault()}, ";
				obj[4] = $"initialGrids={(levelConfig?.GetAllInitialGrids()?.Count).GetValueOrDefault()}";
				Debug.Log(string.Concat(obj));
			}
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
			Debug.LogWarning("[SceneInitializer] 尝试恢复 1014 初始化，失败阶段=" + failedPhase + "。");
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
					int? num = levelConfig?.GridConfigs?.Length;
					Debug.LogError("[SceneInitializer] 1014 恢复失败：GameSession 仍没有棋盘，" + $" GridConfigs={num.GetValueOrDefault()}。");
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
				Debug.Log($"[SceneInitializer] 1014 初始化恢复完成：棋盘={gameSession.ChessboardCount}，" + $"视图={gridViews.Count}。");
			}
			catch (Exception recoveryException)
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
				levelConfig.BlockTypeCollection = Resources.Load<BlockTypeCollection>("Config/Block/TargetBlockTypeCollection");
			}
			if (levelConfig.ShapeLibrary == null)
			{
				levelConfig.ShapeLibrary = Resources.Load<ShapeLibrary>("Config/Shape/ShapeLibrary");
			}
			GridConfig mainGrid = Resources.Load<GridConfig>("Config/Grid/MainGrid");
			GridConfig blockGrid = Resources.Load<GridConfig>("Config/Grid/BlockGrid");
			Sprite boardBackground = Resources.Load<Sprite>("Art/Background/bg");
			if (!IsUsableChallengeGridConfig(mainGrid, true))
			{
				mainGrid = CreateRuntimeChallengeGridConfig(true);
			}
			if (!IsUsableChallengeGridConfig(blockGrid, false))
			{
				blockGrid = CreateRuntimeChallengeGridConfig(false);
			}
			List<GridConfigEntry> entries = new List<GridConfigEntry>();
			if (levelConfig.GridConfigs != null)
			{
				for (int entryIndex3 = 0; entryIndex3 < levelConfig.GridConfigs.Length; entryIndex3++)
				{
					GridConfigEntry entry3 = levelConfig.GridConfigs[entryIndex3];
					if (entry3 == null)
					{
						continue;
					}
					if (IsChallengePlaceholderSlot(entry3, entryIndex3))
					{
						object slotId;
						switch (entryIndex3)
						{
						default:
							slotId = "D";
							break;
						case 2:
							slotId = "C";
							break;
						case 1:
							slotId = "B";
							break;
						case 0:
							slotId = "A";
							break;
						}
						entry3.SlotId = (string)slotId;
						entry3.GridName = $"{entry3.SlotId}_{entry3.LayoutIndex}";
					}
					GridConfig mainGrid2 = mainGrid;
					GridConfig blockGrid2 = blockGrid;
					bool assumeMain = entryIndex3 == 0;
					object fallbackSlotId;
					switch (entryIndex3)
					{
					default:
						fallbackSlotId = "D";
						break;
					case 2:
						fallbackSlotId = "C";
						break;
					case 1:
						fallbackSlotId = "B";
						break;
					case 0:
						fallbackSlotId = "A";
						break;
					}
					FillChallengeGridEntryReferences(entry3, mainGrid2, blockGrid2, boardBackground, assumeMain, (string)fallbackSlotId);
					entries.Add(entry3);
				}
			}
			AddMissingChallengeInitialEntry(entries, "A", 0, mainGrid, blockGrid, new Vector2(0f, 1.5f), "A_0", boardBackground);
			AddMissingChallengeInitialEntry(entries, "B", 0, mainGrid, blockGrid, new Vector2(-3f, -4.5f), "B_0", null);
			AddMissingChallengeInitialEntry(entries, "C", 0, mainGrid, blockGrid, new Vector2(0f, -4.5f), "C_0", null);
			AddMissingChallengeInitialEntry(entries, "D", 0, mainGrid, blockGrid, new Vector2(3f, -4.5f), "D_0", null);
			List<GridConfigEntry> orderedEntries = new List<GridConfigEntry>(entries.Count);
			string[] canonicalSlots = new string[4] { "A", "B", "C", "D" };
			foreach (string canonicalSlot in canonicalSlots)
			{
				for (int entryIndex = 0; entryIndex < entries.Count; entryIndex++)
				{
					GridConfigEntry entry = entries[entryIndex];
					if (entry != null && entry.LayoutIndex == 0 && string.Equals(entry.SlotId, canonicalSlot, StringComparison.OrdinalIgnoreCase))
					{
						orderedEntries.Add(entry);
						break;
					}
				}
			}
			for (int entryIndex2 = 0; entryIndex2 < entries.Count; entryIndex2++)
			{
				GridConfigEntry entry2 = entries[entryIndex2];
				if (entry2 != null && !orderedEntries.Contains(entry2) && (entry2.LayoutIndex != 0 || string.Equals(entry2.SlotId, "A", StringComparison.OrdinalIgnoreCase) || string.Equals(entry2.SlotId, "B", StringComparison.OrdinalIgnoreCase) || string.Equals(entry2.SlotId, "C", StringComparison.OrdinalIgnoreCase) || string.Equals(entry2.SlotId, "D", StringComparison.OrdinalIgnoreCase)))
				{
					orderedEntries.Add(entry2);
				}
			}
			entries.Clear();
			entries.AddRange(orderedEntries);
			levelConfig.GridConfigs = entries.ToArray();
			Debug.Log("[SceneInitializer] 1014 hydrated refs: " + $"blockTypes={levelConfig.BlockTypeCollection != null}, " + $"shapeLibrary={levelConfig.ShapeLibrary != null}, " + $"mainGrid={mainGrid != null}, blockGrid={blockGrid != null}, " + $"background={boardBackground != null}, entries={entries.Count}, " + "dimensions=" + DescribeChallengeGridEntries(entries));
		}

		private static string DescribeChallengeGridEntries(List<GridConfigEntry> entries)
		{
			if (entries == null || entries.Count == 0)
			{
				return "none";
			}
			List<string> descriptions = new List<string>(entries.Count);
			foreach (GridConfigEntry entry in entries)
			{
				if (entry != null)
				{
					GridConfig config = entry.Config;
					descriptions.Add($"{entry.SlotId}/{entry.GridName}:{config?.Width ?? 0}x{config?.Height ?? 0}" + $"(place={config?.AllowPlaceShape ?? false},remove={config?.AllowRemoveShape ?? false})");
				}
			}
			return (descriptions.Count == 0) ? "none" : string.Join(",", descriptions);
		}

		private static bool IsChallengePlaceholderSlot(GridConfigEntry entry, int entryIndex)
		{
			if (entry == null || entryIndex < 0 || entryIndex > 3)
			{
				return false;
			}
			if (!string.IsNullOrEmpty(entry.SlotId) && !string.Equals(entry.SlotId, "Main", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			return string.IsNullOrEmpty(entry.GridName) || string.Equals(entry.GridName, "Main", StringComparison.OrdinalIgnoreCase) || string.Equals(entry.GridName, "Main_0", StringComparison.OrdinalIgnoreCase);
		}

		private void FillChallengeGridEntryReferences(GridConfigEntry entry, GridConfig mainGrid, GridConfig blockGrid, Sprite boardBackground, bool assumeMain = false, string fallbackSlotId = null)
		{
			bool isMain = assumeMain || string.Equals(entry.SlotId, "A", StringComparison.OrdinalIgnoreCase) || string.Equals(entry.SlotId, "Main", StringComparison.OrdinalIgnoreCase) || string.Equals(entry.GridName, "A_0", StringComparison.OrdinalIgnoreCase) || string.Equals(entry.GridName, "Main", StringComparison.OrdinalIgnoreCase);
			if (!IsUsableChallengeGridConfig(entry.Config, isMain))
			{
				entry.Config = (isMain ? mainGrid : blockGrid);
			}
			if (string.IsNullOrEmpty(entry.SlotId))
			{
				entry.SlotId = (isMain ? "A" : ((!string.IsNullOrEmpty(fallbackSlotId)) ? fallbackSlotId : "B"));
			}
			if (string.IsNullOrEmpty(entry.GridName))
			{
				entry.GridName = $"{entry.SlotId}_{entry.LayoutIndex}";
			}
			if (entry.ScreenPosition == Vector2.zero)
			{
				if (string.Equals(entry.SlotId, "A", StringComparison.OrdinalIgnoreCase))
				{
					entry.ScreenPosition = new Vector2(0f, 1.5f);
				}
				else if (string.Equals(entry.SlotId, "B", StringComparison.OrdinalIgnoreCase))
				{
					entry.ScreenPosition = new Vector2(-3f, -4.5f);
				}
				else if (string.Equals(entry.SlotId, "D", StringComparison.OrdinalIgnoreCase))
				{
					entry.ScreenPosition = new Vector2(3f, -4.5f);
				}
				else if (string.Equals(entry.SlotId, "C", StringComparison.OrdinalIgnoreCase))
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
			if (!config.AutoScale || config.FitToArea.x <= 0f || config.FitToArea.y <= 0f || config.MinCellSize <= 0f || config.MaxCellSize < config.MinCellSize || config.CellSpacing < 0f || config.GridPadding < 0f || float.IsNaN(config.FitToArea.x) || float.IsNaN(config.FitToArea.y) || float.IsInfinity(config.FitToArea.x) || float.IsInfinity(config.FitToArea.y))
			{
				return false;
			}
			if (isMain)
			{
				return config.AllowPlaceShape && config.Width >= 8 && config.Height >= 8 && config.FitToArea.x >= 500f && config.FitToArea.y >= 500f;
			}
			return !config.AllowPlaceShape && config.AllowRemoveShape && config.AutoRefillWhenEmpty && config.Width > 0 && config.Height > 0 && config.FitToArea.x <= 320f && config.FitToArea.y <= 320f;
		}

		private static GridConfig CreateRuntimeChallengeGridConfig(bool isMain)
		{
			GridConfig config = ScriptableObject.CreateInstance<GridConfig>();
			config.name = (isMain ? "Runtime_1014_MainGrid" : "Runtime_1014_BlockGrid");
			config.Width = (isMain ? 8 : 5);
			config.Height = (isMain ? 8 : 5);
			config.CellSpacing = 6f;
			config.GridPadding = 10f;
			config.BlockFillRatio = (isMain ? 1.05f : 1.12f);
			config.AutoScale = true;
			config.MaxCellSize = 500f;
			config.MinCellSize = 20f;
			config.FitToArea = (isMain ? new Vector2(900f, 900f) : new Vector2(300f, 300f));
			config.AllowPlaceShape = isMain;
			config.AllowRemoveShape = !isMain;
			config.ClickAnywhereToPickup = !isMain;
			config.AutoRefillWhenEmpty = !isMain;
			return config;
		}

		private void AddMissingChallengeInitialEntry(List<GridConfigEntry> entries, string slotId, int layoutIndex, GridConfig mainGrid, GridConfig blockGrid, Vector2 screenPosition, string gridName, Sprite backgroundSprite)
		{
			foreach (GridConfigEntry entry in entries)
			{
				if (entry != null && string.Equals(entry.SlotId, slotId, StringComparison.OrdinalIgnoreCase) && entry.LayoutIndex == layoutIndex)
				{
					return;
				}
			}
			bool isMain = string.Equals(slotId, "A", StringComparison.OrdinalIgnoreCase);
			entries.Add(new GridConfigEntry
			{
				SlotId = slotId,
				LayoutIndex = layoutIndex,
				Config = (isMain ? mainGrid : blockGrid),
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
				bridge = base.gameObject.AddComponent<MechanicPreviewBridge>();
				Debug.Log("[ExternalPreview] MechanicPreviewBridge was created for legacy mechanic JSON.");
			}
			EnsureMechanicAudioPlayer();
			EnsureChallengeViewsVisible();
			bridge.ApplyConfiguredLevelToCurrentSession(effectivePreviewJson);
			EnsureChallengeViewsVisible();
		}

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
			for (int j = 0; j < gridViews.Count; j++)
			{
				GridView view = gridViews[j];
				if (!(view == null))
				{
					if (view.transform.parent != null && !view.transform.parent.gameObject.activeSelf)
					{
						view.transform.parent.gameObject.SetActive(true);
					}
					view.gameObject.SetActive(true);
					view.RefreshAll();
					visibleViews++;
					if (j == 0 && view.Chessboard != null)
					{
						targetFilledCells = view.Chessboard.GetFilledCellCount();
					}
				}
			}
			Debug.Log("[SceneInitializer] 1014 render handoff: " + $"sessionBoards={gameSession.ChessboardCount}, views={gridViews.Count}, " + $"visible={visibleViews}, targetFilled={targetFilledCells}, " + $"containerActive={gridContainer != null && gridContainer.gameObject.activeInHierarchy}");
		}

		private void ClearNativeChallengeInitialBoard()
		{
		}

		private MechanicAudioPlayer EnsureMechanicAudioPlayer()
		{
			MechanicAudioPlayer audioPlayer = UnityEngine.Object.FindObjectOfType<MechanicAudioPlayer>();
			if (audioPlayer == null)
			{
				GameObject audioObject = new GameObject("MechanicAudioPlayer");
				audioPlayer = audioObject.AddComponent<MechanicAudioPlayer>();
			}
			MechanicAudioRegistry registry = Resources.Load<MechanicAudioRegistry>("Config/Mechanic/MechanicAudioRegistry");
			if (registry != null)
			{
				audioPlayer.Registry = registry;
			}
			return audioPlayer;
		}

		private void InitializeThemeSystem()
		{
			if (levelConfig == null || levelConfig.ThemeConfig == null)
			{
				return;
			}
			themeManager = base.gameObject.AddComponent<ThemeManager>();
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
				GameObject bgObj = GameObject.Find("Background");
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

		private void InitializeReferenceImageOverlay()
		{
			if (!enableReferenceImage)
			{
				if (referenceImageButton != null)
				{
					referenceImageButton.gameObject.SetActive(false);
				}
				return;
			}
			Chessboard targetChessboard = null;
			GridView targetGridView = null;
			for (int i = 0; i < gameSession.ChessboardCount && i < gridViews.Count; i++)
			{
				Chessboard board = gameSession.GetChessboard(i);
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
			referenceImageOverlay = new ReferenceImageOverlayController(targetGridView, targetChessboard, eventBus);
			if (ConfigManager.Instance != null && ConfigManager.Instance.ReferenceImagePic != null)
			{
				referenceImageOverlay.LoadReferenceImage(ConfigManager.Instance.ReferenceImagePic, false);
				Debug.Log("[SceneInitializer] 已自动加载中台配置的初始参考图");
			}
			if (referenceImageButton != null)
			{
				referenceImageButton.gameObject.SetActive(true);
				Sprite iconSprite = Resources.Load<Sprite>("Art/Icon/picture");
				Image iconImage = referenceImageButton.GetComponent<Image>();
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

		private void OnMatchCleared(MatchClearedEvent evt)
		{
			if (boardLightStrip != null && evt != null && evt.MatchCount > 0)
			{
				boardLightStrip.PlayClearFlash();
			}
		}

		private void OnShapePlaced(ShapePlacedEvent evt)
		{
			if (isGameEnded || !isGameStarted)
			{
				return;
			}
			RefreshSpecialRuleOverrides();
			RefreshAnalyticsConfiguration();
			FlushAnalyticsProgress();
			currentSteps++;
			uiManager?.UpdatePlacedSteps(currentSteps);
			float skipStep = autoSkipStep;
			float skipStep2 = autoSkipStep2;
			float skipStep3 = autoSkipStep4;
			float skipStep4 = autoSkipStep7;
			if (skipStep3 > 0f && (float)currentSteps >= skipStep3)
			{
				LevelConfig runtimeLevel = ((gameSession != null) ? gameSession.LevelConfig : null);
				if (!(runtimeLevel != null) || !runtimeLevel.EnableStepLimit || runtimeLevel.StepLimit <= 0 || gameSession.SuccessfulPlacements < runtimeLevel.StepLimit)
				{
					TriggerTimeLimitSequence();
					gameSession?.GameOver(GameOverReason.NoValidMoves, true);
					if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
					{
						AdSkip();
					}
				}
				return;
			}
			if (skipStep > 0f && (float)currentSteps >= skipStep && autoSkipStepTriggeredAt < 0)
			{
				autoSkipStepTriggeredAt = currentSteps;
				Debug.Log($"[SceneInitializer] 达到自动跳转步数限制: {skipStep}步，调用 AdSkip");
				autoSkipStep7NextTrigger = 0f;
				autoSkipStep7CurrentInterval = 0f;
				AdSkip();
				return;
			}
			bool canCheckAutoSkip2Or7 = skipStep <= 0f || autoSkipStepTriggeredAt >= 0;
			if (skipStep2 > 0f && canCheckAutoSkip2Or7)
			{
				int baseStep2 = ((autoSkipStepTriggeredAt >= 0) ? autoSkipStepTriggeredAt : 0);
				int stepsSinceBase2 = currentSteps - baseStep2;
				if (stepsSinceBase2 > 0 && stepsSinceBase2 % (int)skipStep2 == 0)
				{
					Debug.Log($"[SceneInitializer] 达到循环跳转步数限制: 每{skipStep2}步，当前第{currentSteps}步，调用 AdSkip");
					AdSkip();
				}
			}
			if (skipStep4 > 0f && canCheckAutoSkip2Or7)
			{
				int baseStep = ((autoSkipStepTriggeredAt >= 0) ? autoSkipStepTriggeredAt : 0);
				int stepsSinceBase = currentSteps - baseStep;
				if (autoSkipStep7NextTrigger == 0f)
				{
					autoSkipStep7NextTrigger = skipStep4;
					autoSkipStep7CurrentInterval = skipStep4;
				}
				if ((float)stepsSinceBase >= autoSkipStep7NextTrigger)
				{
					Debug.Log($"[SceneInitializer] 达到递进跳转步数限制: 第{autoSkipStep7NextTrigger}步触发，当前第{currentSteps}步，调用 AdSkip");
					AdSkip();
					autoSkipStep7CurrentInterval += 1f;
					autoSkipStep7NextTrigger += autoSkipStep7CurrentInterval;
				}
			}
		}

		private void OnShapePickedUp(ShapePickedUpEvent evt)
		{
			if (!isGameEnded && isGameStarted)
			{
				RefreshSpecialRuleOverrides();
				if (evt != null && evt.Shape != null)
				{
					RefreshAnalyticsConfiguration();
					IvyPlayableAnalytics.IvyChallengeStarted(playableAnalytics);
					FlushAnalyticsProgress();
				}
				currentPickups++;
				float skipStep3 = autoSkipStep3;
				if (skipStep3 > 0f && (float)currentPickups >= skipStep3)
				{
					Debug.Log($"[SceneInitializer] 达到拾取次数限制: {skipStep3}次，调用 AdSkip");
					AdSkip();
				}
			}
		}

		private void TriggerAutoEnd(string reason)
		{
			if (!isGameEnded)
			{
				playableAnalytics?.StopChallenge();
				isGameEnded = true;
				Debug.Log("[SceneInitializer] 触发自动结束，原因: " + reason);
				if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
				{
					AdSkip();
				}
			}
		}

		private void TriggerTimeLimitSequence()
		{
			if ((!hasLegacyMechanicJson || !ShowConfiguredEndCard("special-level rule")) && !isGameEnded)
			{
				isGameEnded = true;
				Debug.Log("[SceneInitializer] 达到时间限制，显示时间限制 UI");
				if (timeLimitCoroutine != null)
				{
					StopCoroutine(timeLimitCoroutine);
				}
				timeLimitCoroutine = StartCoroutine(TimeLimitShowSequence());
			}
		}

		private IEnumerator TimeLimitShowSequence()
		{
			IvyEndcardTracker.WatchEndcard(timeLimitImmediatePanel, timeLimitDelayedCanvas);
			if (timeLimitImmediatePanel != null)
			{
				timeLimitImmediatePanel.SetActive(true);
			}
			yield return new WaitForSeconds(timeLimitCanvasDelay);
			if (timeLimitDelayedCanvas != null)
			{
				timeLimitDelayedCanvas.gameObject.SetActive(true);
			}
			timeLimitCoroutine = null;
		}

		private void OnShapeSlotRefilled(ShapeSlotRefilledEvent evt)
		{
			if (evt != null)
			{
				int chessboardIndex = evt.ChessboardIndex;
				GridView gridView = FindGridViewForSessionIndex(chessboardIndex);
				if (gridView != null)
				{
					gridView.UpdateDirtyCells();
					gridView.PlayQueueRefillPopEffect();
					Debug.Log($"[SceneInitializer] 形状槽 {chessboardIndex} 已填充，更新视图");
				}
			}
		}

		private void OnBeforeLayoutChange(BeforeLayoutChangeEvent evt)
		{
			if (evt != null)
			{
				int chessboardIndex = evt.ChessboardIndex;
				GridView gridView = FindGridViewForSessionIndex(chessboardIndex);
				if (!(gridView == null))
				{
					gridView.UpdateDirtyCells();
					Debug.Log($"[SceneInitializer] 布局切换前更新GridView {chessboardIndex}");
				}
			}
		}

		private void OnGameOver(GameOverEvent evt)
		{
			if (evt == null)
			{
				return;
			}
			FlushAnalyticsProgress();
			if (evt.IsPlayableAutoEnd)
			{
				playableAnalytics?.StopChallenge();
			}
			else
			{
				IvyPlayableAnalytics.IvyChallengeFailed(playableAnalytics);
			}
			isGameEnded = true;
			Debug.Log($"[GameOver] 游戏失败！原因: {evt.Reason}, 最终得分: {evt.FinalScore}, 放置方块数: {evt.TotalBlocksPlaced}");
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
			}
			else if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
			{
				AdSkip();
			}
		}

		private void OnGameWin(GameWinEvent evt)
		{
			if (evt != null)
			{
				FlushAnalyticsProgress();
				IvyPlayableAnalytics.IvyChallengeSolved(playableAnalytics);
				isGameEnded = true;
				Debug.Log($"[GameWin] 游戏胜利！最终得分: {evt.FinalScore}, 放置方块数: {evt.TotalBlocksPlaced}");
				if (winSpineController == null)
				{
					CompleteWinSequence();
				}
			}
		}

		private void OnLayoutChanged(LayoutChangedEvent evt)
		{
			if (evt != null && evt.Chessboard != null)
			{
				StartCoroutine(DelayedLayoutChange(evt));
			}
		}

		private IEnumerator DelayedLayoutChange(LayoutChangedEvent evt)
		{
			if (layoutChangeDelay > 0f)
			{
				yield return new WaitForSeconds(layoutChangeDelay);
			}
			int chessboardIndex = evt.ChessboardIndex;
			GridView gridView = FindGridViewForChessboard(evt.Chessboard);
			if (!(gridView == null))
			{
				Debug.Log($"[SceneInitializer] 更新GridView {chessboardIndex}，新布局: {evt.NewGridEntry?.GridName}");
				gridView.Initialize(evt.Chessboard, cellViewPool);
				if (evt.NewGridEntry != null)
				{
					gridView.SetBackgroundSprite(evt.NewGridEntry.BackgroundSprite, evt.NewGridEntry.BoardImageScale);
				}
				if (feedbackDispatcher != null)
				{
					feedbackDispatcher.RegisterGridView(evt.Chessboard, gridView);
				}
			}
		}

		private void InitializeResponsiveLayout()
		{
			orientationDetector = base.gameObject.AddComponent<OrientationDetector>();
			orientationDetector.Initialize();
			layoutSwitcher = base.gameObject.AddComponent<LayoutSwitcher>();
			layoutSwitcher.Initialize(orientationDetector, eventBus, levelConfig);
			Debug.Log($"响应式布局系统初始化完成，当前方向: {orientationDetector.CurrentOrientation}");
		}

		private void OnLayoutOrientationChanged(LayoutOrientationChangedEvent evt)
		{
			if (evt == null || levelConfig == null)
			{
				return;
			}
			List<GridConfigEntry> initialGrids = levelConfig.GetAllInitialGrids();
			if (initialGrids == null)
			{
				return;
			}
			Debug.Log($"[SceneInitializer] 布局方向切换: {evt.OldOrientation} -> {evt.NewOrientation}");
			for (int i = 0; i < gridViews.Count && i < initialGrids.Count; i++)
			{
				GridView gridView = gridViews[i];
				if (gridView == null)
				{
					continue;
				}
				int sessionIndex = gameSession?.Chessboards?.IndexOf(gridView.Chessboard) ?? i;
				if (sessionIndex < 0 || sessionIndex >= initialGrids.Count)
				{
					continue;
				}
				GridConfigEntry configEntry = initialGrids[sessionIndex];
				if (configEntry == null)
				{
					continue;
				}
				try
				{
					OrientationLayoutData layoutData = configEntry.GetLayoutForOrientation(evt.NewOrientation);
					if (!configEntry.HasLayoutForOrientation(evt.NewOrientation))
					{
						Debug.LogWarning($"GridConfigEntry '{configEntry.GridName}' 没有 {evt.NewOrientation} 方向的布局配置，使用默认值");
					}
					gridView.transform.localPosition = new Vector3(layoutData.ScreenPosition.x, layoutData.ScreenPosition.y, 0f);
					UpdateGridViewFitToArea(gridView, layoutData);
				}
				catch (Exception ex)
				{
					Debug.LogError($"布局切换失败 GridView[{i}]: {ex.Message}");
				}
			}
		}

		private void UpdateGridViewFitToArea(GridView gridView, OrientationLayoutData layoutData)
		{
			Chessboard chessboard = gridView.Chessboard;
			if (chessboard != null)
			{
				chessboard.RecalculateCellSize(layoutData.FitToArea, layoutData.ScaleFactor);
				gridView.RefreshAll();
			}
		}

		private void CreateInfrastructure()
		{
			eventBus = new EventBus();
			if (cellViewPrefab != null)
			{
				cellViewPool = new CellViewPool(cellViewPrefab, base.transform, 100);
			}
			blockViewPool = new BlockViewPool(base.transform, 50);
			Debug.Log("基础设施创建完成");
		}

		private void InitializeGameSession()
		{
			gameSession = new GameSession();
			gameSession.Initialize(levelConfig, eventBus, externalShapeQueue);
			Debug.Log($"游戏会话初始化完成，棋盘数量: {gameSession.ChessboardCount}");
			if (IsChallengeScene() && gameSession.ChessboardCount == 0)
			{
				int? num = levelConfig?.GridConfigs?.Length;
				Debug.LogError("[SceneInitializer] 1014 创建了 0 个棋盘。" + $" GridConfigs={num.GetValueOrDefault()};" + " 请检查上一条 hydrated refs 日志和 Config/Grid 资源是否成功加载。");
			}
		}

		private void CreateViews()
		{
			EnsureContainersExist();
			CreateGridViews();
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
			if (!(winSkeletonData == null))
			{
				if (winSpineController == null)
				{
					winSpineController = GetComponentInChildren<WinSpineController>(true);
				}
				if (winSpineController == null)
				{
					GameObject controllerObject = new GameObject("WinSpineController");
					controllerObject.transform.SetParent(base.transform, false);
					winSpineController = controllerObject.AddComponent<WinSpineController>();
				}
				winSpineController.Initialize(eventBus, winSkeletonData, ClearMainBoardForWin, CompleteWinSequence);
			}
		}

		private void ClearMainBoardForWin()
		{
			if (!winBoardCleared)
			{
				winBoardCleared = true;
				GridView mainGridView = FindGridViewForSessionIndex(0);
				if (!(mainGridView == null))
				{
					mainGridView.Chessboard?.Clear();
					mainGridView.ClearAllHighlights();
					mainGridView.ClearAllPreviews();
					mainGridView.UpdateDirtyCells();
				}
			}
		}

		private void CompleteWinSequence()
		{
			if (winSequenceCompleted)
			{
				return;
			}
			winSequenceCompleted = true;
			ClearMainBoardForWin();
			MechanicOverlayView[] overlays = GetComponentsInChildren<MechanicOverlayView>(true);
			for (int i = 0; i < overlays.Length; i++)
			{
				overlays[i].ClearForWin();
				overlays[i].gameObject.SetActive(false);
			}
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
			}
			else if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
			{
				AdSkip();
			}
		}

		private void EnsureContainersExist()
		{
			if (gridContainer == null)
			{
				GameObject container = new GameObject("GridContainer");
				container.transform.SetParent(base.transform);
				gridContainer = container.transform;
			}
			if (shapeContainer == null)
			{
				GameObject container2 = new GameObject("ShapeContainer");
				container2.transform.SetParent(base.transform);
				shapeContainer = container2.transform;
			}
			if (gridContainer != null && !gridContainer.gameObject.activeSelf)
			{
				gridContainer.gameObject.SetActive(true);
			}
			if (shapeContainer != null && !shapeContainer.gameObject.activeSelf)
			{
				shapeContainer.gameObject.SetActive(true);
			}
		}

		private void CreateGridViews()
		{
			for (int oldIndex = 0; oldIndex < gridViews.Count; oldIndex++)
			{
				GridView oldView = gridViews[oldIndex];
				if (!(oldView == null))
				{
					oldView.gameObject.SetActive(false);
					oldView.Cleanup();
					UnityEngine.Object.Destroy(oldView.gameObject);
				}
			}
			if (gridContainer != null)
			{
				GridView[] orphanedViews = gridContainer.GetComponentsInChildren<GridView>(true);
				foreach (GridView orphanedView in orphanedViews)
				{
					if (!(orphanedView == null) && !gridViews.Contains(orphanedView))
					{
						orphanedView.gameObject.SetActive(false);
						orphanedView.Cleanup();
						UnityEngine.Object.Destroy(orphanedView.gameObject);
					}
				}
			}
			gridViews.Clear();
			List<GridConfigEntry> initialGrids;
			try
			{
				initialGrids = levelConfig?.GetAllInitialGrids();
			}
			catch (Exception ex2)
			{
				Debug.LogError($"[SceneInitializer] 获取初始棋盘布局失败: {ex2}");
				if (!IsChallengeScene())
				{
					return;
				}
				HydrateChallengeLevelReferences();
				initialGrids = levelConfig?.GetAllInitialGrids();
			}
			if (initialGrids == null)
			{
				Debug.LogError("[SceneInitializer] 初始棋盘布局为空，未创建 GridView。");
				return;
			}
			Debug.Log($"[SceneInitializer] 开始创建 GridView：sessionBoards={gameSession?.ChessboardCount ?? 0}, " + $"initialGrids={initialGrids.Count}, prefab={gridViewPrefab != null}, " + $"containerActive={gridContainer != null && gridContainer.gameObject.activeInHierarchy}");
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
				catch (Exception ex)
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

		private GridView CreateGridView(Chessboard chessboard, GridConfigEntry configEntry)
		{
			GridView gridView;
			if (gridViewPrefab != null)
			{
				gridView = UnityEngine.Object.Instantiate(gridViewPrefab, gridContainer);
			}
			else
			{
				GameObject gridObj = new GameObject("GridView_" + configEntry.GridName);
				gridObj.transform.SetParent(gridContainer);
				gridView = gridObj.AddComponent<GridView>();
			}
			ScreenOrientationType currentOrientation = OrientationDetector.DetectOrientation(Screen.width, Screen.height);
			OrientationLayoutData layoutData = configEntry.GetLayoutForOrientation(currentOrientation);
			gridView.transform.localPosition = new Vector3(layoutData.ScreenPosition.x, layoutData.ScreenPosition.y, 0f);
			if (layoutData.FitToArea != Vector2.zero)
			{
				chessboard.RecalculateCellSize(layoutData.FitToArea, layoutData.ScaleFactor);
			}
			Sprite backgroundSprite = configEntry.BackgroundSprite;
			if (backgroundSprite == null && hasLegacyMechanicJson && string.Equals(configEntry.GridName, "A_0", StringComparison.OrdinalIgnoreCase))
			{
				backgroundSprite = Resources.Load<Sprite>("Art/Background/bg");
			}
			bool hideEmptyShapeSlotBackground = backgroundSprite == null && chessboard?.Config != null && chessboard.Config.AllowRemoveShape && !chessboard.Config.AllowPlaceShape;
			gridView.SetEmptyShapeSlotBackgroundHidden(hideEmptyShapeSlotBackground);
			ConfigureShapeQueueVisuals(gridView);
			gridView.Initialize(chessboard, cellViewPool);
			gridView.SetBackgroundSprite(backgroundSprite, configEntry.BoardImageScale);
			return gridView;
		}

		private void ConfigureShapeQueueVisuals(GridView gridView)
		{
			if (!(gridView == null))
			{
				gridView.ConfigureShapeQueueVisuals(enableShapeQueueShadow, shapeQueueShadowColor, shapeQueueShadowOffset, shapeQueueShadowScale, shapeQueueShadowSortingOrder, enableShapeQueueRefillAnimation, shapeQueueRefillStartScale, shapeQueueRefillAnimationDuration);
			}
		}

		private void SetupInputAndInteraction()
		{
			inputHandler = GetComponent<InputHandler>();
			if (inputHandler == null)
			{
				inputHandler = base.gameObject.AddComponent<InputHandler>();
			}
			interactionController = GetComponent<BoardInteractionController>();
			if (interactionController == null)
			{
				interactionController = base.gameObject.AddComponent<BoardInteractionController>();
			}
			interactionController.Initialize(gameSession, eventBus, gridViews);
			if (idlePlacementHintController != null)
			{
				idlePlacementHintController.Initialize(gameSession, inputHandler, interactionController, gridViews);
				Debug.Log("无操作自动提示控制器已挂载并初始化");
			}
			Debug.Log("输入和交互系统设置完成");
		}

		private void InitializeEffects()
		{
			InitializeFeedbackSystem();
		}

		private void InitializeFeedbackSystem()
		{
			if (feedbackDispatcher == null)
			{
				feedbackDispatcher = GetComponent<FeedbackDispatcher>();
			}
			if (feedbackDispatcher == null)
			{
				feedbackDispatcher = base.gameObject.AddComponent<FeedbackDispatcher>();
			}
			feedbackDispatcher.Initialize(eventBus);
			BindChallengeGameOverFeedback();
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

		private void InitializeAudio()
		{
			Debug.Log("音频系统已整合到 FeedbackDispatcher（通过 SoundFeedbackPlayer）");
		}

		public ShapeView CreateShapeView(Shape shape, float cellSize, GridConfig gridConfig = null)
		{
			ShapeView shapeView;
			if (shapeViewPrefab != null)
			{
				shapeView = UnityEngine.Object.Instantiate(shapeViewPrefab, shapeContainer);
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

		public void LoadLevel(LevelConfig newLevelConfig)
		{
			if (newLevelConfig == null)
			{
				Debug.LogError("SceneInitializer: 新关卡配置为空!");
				return;
			}
			BeginAnalyticsRound();
			Cleanup();
			levelConfig = newLevelConfig;
			bool isChallengeLevel = newLevelConfig.EnableSpecialMechanics;
			string effectivePreviewJson = null;
			ConfigManager configManager = ConfigManager.Instance;
			if (isChallengeLevel)
			{
				string externalPreviewJson = ((configManager != null) ? configManager.ExternalPreviewJson : null);
				string embeddedPreviewJson = newLevelConfig.SpecialMechanicJson;
				effectivePreviewJson = (MechanicPreviewBridge.IsLegacyMechanicJson(externalPreviewJson) ? externalPreviewJson : (MechanicPreviewBridge.IsLegacyMechanicJson(embeddedPreviewJson) ? embeddedPreviewJson : null));
				hasLegacyMechanicJson = MechanicPreviewBridge.IsLegacyMechanicJson(effectivePreviewJson);
				externalShapeQueue = null;
				if (hasLegacyMechanicJson)
				{
					ApplySpecialRuntimeConfiguration(newLevelConfig, configManager);
				}
			}
			if ((isChallengeLevel && hasLegacyMechanicJson) || (configManager != null && (configManager.UseConfigManagerGameRules || !configManager.UsePlatformConfig)))
			{
				ApplySpecialRuleOverrides(configManager);
			}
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

		public void Cleanup()
		{
			RestoreSpecialBlockCollection();
			gameSession?.Cleanup();
			referenceImageOverlay?.Dispose();
			referenceImageOverlay = null;
			foreach (GridView gridView in gridViews)
			{
				if (gridView != null)
				{
					gridView.Cleanup();
					UnityEngine.Object.Destroy(gridView.gameObject);
				}
			}
			gridViews.Clear();
		}

		private void Update()
		{
			RefreshSpecialRuleOverrides();
			RefreshAnalyticsConfiguration();
			FlushAnalyticsProgress();
			if (isGameStarted && !isGameEnded)
			{
				float effectiveTimeLimit = timeLimit;
				float effectiveAutoSkipStep6 = autoSkipStep6;
				if (effectiveTimeLimit > 0f)
				{
					currentTime += Time.deltaTime;
					FlushAnalyticsProgress();
					if (currentTime >= effectiveTimeLimit)
					{
						TriggerTimeLimitSequence();
						gameSession?.GameOver(GameOverReason.NoValidMoves, true);
						if (autoSkipOnGameEnd && !hasLegacyMechanicJson)
						{
							AdSkip();
						}
					}
				}
				if (effectiveAutoSkipStep6 > 0f)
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
			if (!showDebugInfo || gameSession != null)
			{
			}
			if (orientationDetector != null)
			{
				orientationDetector.CheckForOrientationChange();
			}
			for (int i = 0; i < gridViews.Count; i++)
			{
				GridView view = gridViews[i];
				if (!(view == null))
				{
					view.UpdateDirtyCells();
				}
			}
		}

		private void ApplySpecialRuntimeConfiguration(LevelConfig source, ConfigManager manager)
		{
			if (!(source == null) && !(source.BlockTypeCollection == null) && !(manager == null))
			{
				if (originalSpecialBlockCollection == null)
				{
					originalSpecialBlockCollection = source.BlockTypeCollection;
				}
				runtimeSpecialBlockCollection = ExternalBlockTypeResolver.CloneAndCompleteCollection(originalSpecialBlockCollection, manager);
				if (runtimeSpecialBlockCollection != null)
				{
					source.BlockTypeCollection = runtimeSpecialBlockCollection;
					Debug.Log("[ChallengeLevel] Applied ConfigManager normal-block replacement collection.");
				}
			}
		}

		private void ApplySpecialRuleOverrides(ConfigManager manager)
		{
			if (!(manager == null))
			{
				CaptureSceneRuleSnapshot();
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
				}
				else
				{
					timeLimit = Mathf.Max(0f, manager.TimeLimit);
					autoSkipStep = NormalizeStepRule(manager.AutoSkipStep);
					autoSkipStep2 = NormalizeStepRule(manager.AutoSkipStep2);
					autoSkipStep3 = NormalizeStepRule(manager.AutoSkipStep3);
					autoSkipStep4 = NormalizeStepRule(manager.AutoSkipStep4);
					autoSkipStep6 = Mathf.Max(0f, manager.AutoSkipStep6);
					autoSkipStep7 = NormalizeStepRule(manager.AutoSkipStep7);
				}
			}
		}

		private void CaptureSceneRuleSnapshot()
		{
			if (!sceneRuleSnapshotCaptured)
			{
				sceneTimeLimit = timeLimit;
				sceneAutoSkipStep = autoSkipStep;
				sceneAutoSkipStep2 = autoSkipStep2;
				sceneAutoSkipStep3 = autoSkipStep3;
				sceneAutoSkipStep4 = autoSkipStep4;
				sceneAutoSkipStep6 = autoSkipStep6;
				sceneAutoSkipStep7 = autoSkipStep7;
				sceneRuleSnapshotCaptured = true;
			}
		}

		private static float NormalizeStepRule(float value)
		{
			return (value <= 0f) ? 0f : Mathf.Max(1f, value);
		}

		private void RefreshSpecialRuleOverrides()
		{
			ConfigManager manager = ConfigManager.Instance;
			if (manager == null || (manager.UsePlatformConfig && !IsChallengeScene() && !manager.UseConfigManagerGameRules))
			{
				return;
			}
			CaptureSceneRuleSnapshot();
			bool usePlatformRules = manager.UsePlatformConfig;
			if (specialRuleSnapshotInitialized && Mathf.Approximately(timeLimit, usePlatformRules ? Mathf.Max(0f, manager.TimeLimit) : sceneTimeLimit) && Mathf.Approximately(autoSkipStep, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep) : sceneAutoSkipStep) && Mathf.Approximately(autoSkipStep2, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep2) : sceneAutoSkipStep2) && Mathf.Approximately(autoSkipStep3, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep3) : sceneAutoSkipStep3) && Mathf.Approximately(autoSkipStep4, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep4) : sceneAutoSkipStep4) && Mathf.Approximately(autoSkipStep6, usePlatformRules ? Mathf.Max(0f, manager.AutoSkipStep6) : sceneAutoSkipStep6) && Mathf.Approximately(autoSkipStep7, usePlatformRules ? NormalizeStepRule(manager.AutoSkipStep7) : sceneAutoSkipStep7) && challengeEndFlowEnabled == manager.EnableChallengeEndFlow)
			{
				return;
			}
			bool hadSnapshot = specialRuleSnapshotInitialized;
			ApplySpecialRuleOverrides(manager);
			specialRuleSnapshotInitialized = true;
			if (hadSnapshot && isGameStarted)
			{
				if (playableAnalytics != null && playableAnalytics.Started && !playableAnalytics.Ended && playableAnalytics.ProgressMode == IvyAnalyticsProgressMode.Countdown)
				{
					analyticsRulesChanged = true;
					playableAnalytics.InvalidateProgress();
					Debug.LogWarning("[IvyAnalytics] Live rule edit reset the gameplay timer. Progress is disabled until the playable is reopened.");
				}
				autoSkipStepTriggeredAt = -1;
				autoSkipStep7NextTrigger = 0f;
				autoSkipStep7CurrentInterval = 0f;
				currentTime = 0f;
				currentTime6 = 0f;
			}
			Debug.Log("[SceneInitializer] Game Rules synchronized: " + $"time={timeLimit}, step={autoSkipStep}, loop={autoSkipStep2}, " + $"pickup={autoSkipStep3}, tailStep={autoSkipStep4}, " + $"shopSeconds={autoSkipStep6}, progressive={autoSkipStep7}, " + $"challengeEndFlow={challengeEndFlowEnabled}");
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

		private void ApplySpecialImageOverrides(ConfigManager manager)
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
			if (!(manager.WinPic != null))
			{
				return;
			}
			Sprite boardSprite = CreateConfigSprite(manager.WinPic);
			for (int j = 0; j < gridViews.Count; j++)
			{
				GridView view = gridViews[j];
				if (view?.Chessboard?.Config != null && !view.Chessboard.Config.AllowRemoveShape)
				{
					view.SetBackgroundSprite(boardSprite);
					break;
				}
			}
		}

		private static Image[] FindSpecialBackgroundImages()
		{
			List<Image> result = new List<Image>();
			Image[] images = Resources.FindObjectsOfTypeAll<Image>();
			foreach (Image image in images)
			{
				if (!(image == null) && image.gameObject.scene.IsValid())
				{
					string name = image.gameObject.name;
					if (name == "Vertical" || name == "Horizon" || name == "Background")
					{
						result.Add(image);
					}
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
			return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
		}

		private void BindChallengeGameOverFeedback()
		{
			UnbindChallengeGameOverFeedback();
			if (!IsChallengeScene())
			{
				return;
			}
			CanvasActivateFeedbackPlayer[] players = Resources.FindObjectsOfTypeAll<CanvasActivateFeedbackPlayer>();
			foreach (CanvasActivateFeedbackPlayer player in players)
			{
				if (!(player == null) && player.gameObject.scene.IsValid() && player.isActiveAndEnabled && player.TriggerEvent == GameEventType.GameOver)
				{
					player.SequenceCompleted += OnChallengeGameOverFeedbackCompleted;
					challengeGameOverFeedbackPlayers.Add(player);
					challengeGameOverFeedbackWaitSeconds = Mathf.Max(challengeGameOverFeedbackWaitSeconds, player.Delay + player.SequenceDelay);
				}
			}
			challengeGameOverFeedbackBound = challengeGameOverFeedbackPlayers.Count > 0;
			if (challengeGameOverFeedbackBound)
			{
				Debug.Log("[ChallengeLevel] GameOver subtitle sequence bound: " + $"{challengeGameOverFeedbackPlayers.Count} player(s), " + $"wait={challengeGameOverFeedbackWaitSeconds:0.###}s.");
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
			challengeGameOverFallbackCoroutine = StartCoroutine(CompleteChallengeGameOverAfterFeedbackTimeout());
		}

		private IEnumerator CompleteChallengeGameOverAfterFeedbackTimeout()
		{
			yield return new WaitForSeconds(Mathf.Max(0.05f, challengeGameOverFeedbackWaitSeconds + 0.1f));
			if (challengeGameOverSequencePending)
			{
				Debug.LogWarning("[ChallengeLevel] GameOver subtitle completion callback was not received before the fallback timeout; continuing the configured end flow.");
				CompleteChallengeGameOverEndFlow();
			}
			challengeGameOverFallbackCoroutine = null;
		}

		private void OnChallengeGameOverFeedbackCompleted()
		{
			if (challengeGameOverSequencePending)
			{
				challengeGameOverFeedbackPendingCount = Mathf.Max(0, challengeGameOverFeedbackPendingCount - 1);
				if (challengeGameOverFeedbackPendingCount == 0)
				{
					CompleteChallengeGameOverEndFlow();
				}
			}
		}

		private void CompleteChallengeGameOverEndFlow()
		{
			if (challengeGameOverSequencePending || !configuredEndCardShown)
			{
				challengeGameOverSequencePending = false;
				if (challengeGameOverFallbackCoroutine != null)
				{
					StopCoroutine(challengeGameOverFallbackCoroutine);
					challengeGameOverFallbackCoroutine = null;
				}
				InvokeChallengeAdSkipOnce(challengeGameOverReason);
				ShowConfiguredEndCard(challengeGameOverReason);
			}
		}

		private void BeginChallengeWinEndFlow()
		{
			if (!challengeEndFlowStarted)
			{
				challengeEndFlowStarted = true;
				InvokeChallengeAdSkipOnce("win animation");
				ShowConfiguredEndCard("win animation");
			}
		}

		private void InvokeChallengeAdSkipOnce(string reason)
		{
			if (autoSkipOnGameEnd && !challengeEndFlowAdSkipInvoked)
			{
				challengeEndFlowAdSkipInvoked = true;
				Debug.Log("[ChallengeLevel] Calling AdSkip once before EndCardWindow 1 (" + reason + ").");
				AdSkip();
			}
		}

		private bool ShowConfiguredEndCard(string reason)
		{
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
				foreach (Canvas canvas in canvases)
				{
					if (canvas != null && canvas.gameObject.scene.IsValid() && canvas.gameObject.name == "EndCardWindow 1")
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
				endCardCanvas.sortingOrder = 2000;
				endCardCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
				endCardCanvas.worldCamera = null;
				endCardCanvas.enabled = true;
			}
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
			Debug.Log("[ChallengeLevel] Showing configured tail card (" + reason + ").");
			return true;
		}

		private void LateUpdate()
		{
			if (referenceImageOverlay == null || !referenceImageOverlay.HasReferenceImage)
			{
				return;
			}
			referenceImageOverlay.Tick(Time.deltaTime);
			if (interactionController != null && interactionController.IsDraggingShape)
			{
				ShapeView shapeView = interactionController.CurrentShapeView;
				if (shapeView != null && shapeView.Shape != null)
				{
					bool hasValidPreview = interactionController.HasValidPlacementPreview;
					referenceImageOverlay.ReapplyGhostOverlay(shapeView, interactionController.CurrentDragGridPosition, hasValidPreview);
				}
			}
		}

		private void OnDestroy()
		{
			if (Instance == this)
			{
				Instance = null;
			}
			UnsubscribeFromEvents();
			Cleanup();
		}
	}
}
