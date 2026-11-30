using System;
using System.Collections.Generic;
using System.Reflection;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Feedback;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using Manager;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlockPuzzle.Tests.Editor
{
    public class IvyAnalyticsIntegrationTests
    {
        private ConfigManager sceneConfigManager;
        private GameObject ownedConfigManagerObject;
        private float previousOpeningScore;

        [SetUp]
        public void SetUp()
        {
            // GameStatistics.Reset reads the scene's opening score. Supply a
            // real scene object so EditMode never creates the runtime-only
            // DontDestroyOnLoad fallback. Preserve a caller's existing scene.
            sceneConfigManager = Object.FindObjectOfType<ConfigManager>();
            if (sceneConfigManager == null)
            {
                ownedConfigManagerObject = new GameObject("Ivy integration ConfigManager");
                sceneConfigManager = ownedConfigManagerObject.AddComponent<ConfigManager>();
            }

            previousOpeningScore = sceneConfigManager.Score;
            sceneConfigManager.Score = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (ownedConfigManagerObject != null)
            {
                Object.DestroyImmediate(ownedConfigManagerObject);
            }
            else if (sceneConfigManager != null)
            {
                sceneConfigManager.Score = previousOpeningScore;
            }

            ownedConfigManagerObject = null;
            sceneConfigManager = null;
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(40)]
        public void CoincidentMoveAndTailCardLimitsProduceOneRealFailure(int steps)
        {
            using (var fixture = new SessionFixture(steps + 1, 2, steps, steps))
            {
                var failures = new List<GameOverEvent>();
                int wins = 0;
                fixture.Bus.Subscribe<GameOverEvent>(failures.Add);
                fixture.Bus.Subscribe<GameWinEvent>(_ => wins++);

                for (int step = 0; step < steps; step++)
                {
                    Assert.AreEqual(GameState.Playing, fixture.Session.State, "before placement " + (step + 1));
                    Assert.IsTrue(fixture.PlaceSingle(step, 0));
                    Assert.AreEqual(step + 1, fixture.Session.SuccessfulPlacements);
                    Assert.AreEqual(step + 1, fixture.Session.CurrentSteps);
                    Assert.AreEqual(step == steps - 1 ? 1 : 0, failures.Count);
                }

                Assert.AreEqual(GameState.GameOver, fixture.Session.State);
                Assert.AreEqual(0, wins);
                Assert.AreEqual(GameOverReason.OutOfSteps, failures[0].Reason);
                Assert.IsFalse(failures[0].IsPlayableAutoEnd);
                Assert.IsFalse(fixture.PlaceSingle(steps, 0), "A completed challenge must not accept another placement.");
                Assert.AreEqual(steps, fixture.Session.SuccessfulPlacements);
                Assert.AreEqual(1, failures.Count);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(40)]
        public void TailCardLimitWithoutMoveLimitIsAnAdvertisingEnd(int steps)
        {
            using (var fixture = new SessionFixture(steps + 1, 2, 0, steps))
            {
                var failures = new List<GameOverEvent>();
                fixture.Bus.Subscribe<GameOverEvent>(failures.Add);

                for (int step = 0; step < steps; step++)
                {
                    Assert.IsTrue(fixture.PlaceSingle(step, 0));
                    Assert.AreEqual(step == steps - 1 ? 1 : 0, failures.Count);
                }

                Assert.AreEqual(GameState.GameOver, fixture.Session.State);
                Assert.AreEqual(steps, fixture.Session.SuccessfulPlacements);
                Assert.AreEqual(GameOverReason.OutOfSteps, failures[0].Reason);
                Assert.IsTrue(failures[0].IsPlayableAutoEnd);
            }
        }

        [Test]
        public void EarlierTailCardLimitDoesNotConsumeTheLaterRealMoveLimit()
        {
            using (var fixture = new SessionFixture(4, 2, 3, 2))
            {
                var failures = new List<GameOverEvent>();
                fixture.Bus.Subscribe<GameOverEvent>(failures.Add);

                Assert.IsTrue(fixture.PlaceSingle(0, 0));
                Assert.AreEqual(GameState.Playing, fixture.Session.State);
                Assert.IsTrue(fixture.PlaceSingle(1, 0));

                Assert.AreEqual(2, fixture.Session.CurrentSteps);
                Assert.AreEqual(1, failures.Count);
                Assert.IsTrue(failures[0].IsPlayableAutoEnd);
            }
        }

        [Test]
        public void FinalMoveCanWinThroughRealLineClearBeforeEitherStepLimitFails()
        {
            var initial = new[]
            {
                new InitialBlockData { Position = Vector2Int.zero, BlockTypeId = SessionFixture.TestBlockId }
            };
            using (var fixture = new SessionFixture(2, 2, 1, 1, 2, initial))
            {
                var sequence = new List<string>();
                int destroyed = 0;
                int failures = 0;
                int placementsAtWin = -1;
                int collectedAtWin = -1;
                fixture.Bus.Subscribe<CollectionProgressChangedEvent>(e => sequence.Add("collect:" + e.CurrentCount));
                fixture.Bus.Subscribe<BlockDestroyedEvent>(_ => destroyed++);
                fixture.Bus.Subscribe<GameOverEvent>(_ => failures++);
                fixture.Bus.Subscribe<GameWinEvent>(_ =>
                {
                    sequence.Add("win");
                    placementsAtWin = fixture.Session.SuccessfulPlacements;
                    collectedAtWin = fixture.Session.CollectionTracker.GetProgress(SessionFixture.TestBlockId).current;
                });

                Assert.IsTrue(fixture.Board.HasBlockAt(Vector2Int.zero));
                Assert.IsTrue(fixture.PlaceSingle(1, 0));

                Assert.AreEqual(GameState.Win, fixture.Session.State);
                Assert.AreEqual(0, failures);
                Assert.AreEqual(2, destroyed, "Both blocks must pass through the real MatchExecutor destruction path.");
                Assert.AreEqual(0, fixture.Board.GetFilledCellCount());
                Assert.AreEqual(1, placementsAtWin);
                Assert.AreEqual(2, collectedAtWin);
                Assert.AreEqual(1, fixture.Session.CurrentSteps);
                CollectionAssert.AreEqual(new[] { "collect:1", "collect:2", "win" }, sequence);
            }
        }

        [Test]
        public void MultiBlockShapeCountsOnceAndRejectedPlacementsDoNotAdvanceProgress()
        {
            using (var fixture = new SessionFixture(8, 8))
            {
                int placedEvents = 0;
                fixture.Bus.Subscribe<ShapePlacedEvent>(_ => placedEvents++);
                Shape threeBlocks = fixture.NewShape(Vector2Int.zero, Vector2Int.right, Vector2Int.up);

                Assert.IsTrue(fixture.Session.TryPlaceShape(threeBlocks, fixture.Board, Vector2Int.zero, autoCheckGameOver: false));
                Assert.AreEqual(1, fixture.Session.SuccessfulPlacements);
                Assert.AreEqual(3, fixture.Session.TotalBlocksPlaced);
                Assert.IsFalse(fixture.PlaceSingle(0, 0), "An occupied cell must reject the next shape.");
                Assert.IsFalse(fixture.PlaceSingle(-1, 0), "An out-of-bounds cell must reject the next shape.");
                Assert.AreEqual(1, fixture.Session.SuccessfulPlacements);
                Assert.AreEqual(3, fixture.Session.TotalBlocksPlaced);
                Assert.AreEqual(1, placedEvents);

                Assert.IsTrue(fixture.PlaceSingle(3, 0));
                Assert.AreEqual(2, fixture.Session.SuccessfulPlacements);
                Assert.AreEqual(4, fixture.Session.TotalBlocksPlaced);
                Assert.AreEqual(2, placedEvents);
            }
        }

        [Test]
        public void ScoreConditionBindsIdempotentlyAndWinsOnTheCommittedFinalPlacement()
        {
            using (var fixture = new SessionFixture(3, 2, 1, 1))
            {
                var sequence = new List<string>();
                int failures = 0;
                int placementsAtWin = -1;
                fixture.Bus.Subscribe<ScoreChangedEvent>(e => sequence.Add("score:" + e.CurrentScore));
                fixture.Bus.Subscribe<GameOverEvent>(_ => failures++);
                fixture.Bus.Subscribe<GameWinEvent>(_ =>
                {
                    sequence.Add("win");
                    placementsAtWin = fixture.Session.SuccessfulPlacements;
                });
                var conditionObject = new GameObject("Ivy score integration fixture");
                ScoreWinCondition condition = null;
                try
                {
                    condition = conditionObject.AddComponent<ScoreWinCondition>();
                    condition.SetTargetScore(1);
                    condition.Bind(fixture.Session, fixture.Bus);
                    condition.Bind(fixture.Session, fixture.Bus);
                    Assert.AreEqual(2, fixture.Bus.GetSubscriberCount<ScoreChangedEvent>(), "One recorder and one score condition.");

                    Assert.IsTrue(fixture.PlaceSingle(0, 0));

                    Assert.AreEqual(GameState.Win, fixture.Session.State);
                    Assert.AreEqual(0, failures);
                    Assert.AreEqual(1, placementsAtWin, "The authoritative placement count must be available during the synchronous score win.");
                    CollectionAssert.AreEqual(new[] { "score:1", "win" }, sequence);
                }
                finally
                {
                    // Unity does not send OnDestroy to this never-played
                    // EditMode component. Release the binding explicitly there;
                    // PlayMode still verifies the production OnDestroy path.
                    if (!Application.isPlaying && condition != null)
                    {
                        condition.Bind(null, null);
                    }
                    Object.DestroyImmediate(conditionObject);
                }

                Assert.AreEqual(1, fixture.Bus.GetSubscriberCount<ScoreChangedEvent>(), "Condition cleanup must release its subscription.");
            }
        }

        [Test]
        public void RebindingScoreConditionReleasesThePreviousSession()
        {
            using (var first = new SessionFixture(3, 2))
            using (var second = new SessionFixture(3, 2))
            {
                var conditionObject = new GameObject("Ivy score rebind fixture");
                try
                {
                    var condition = conditionObject.AddComponent<ScoreWinCondition>();
                    condition.SetTargetScore(1);
                    condition.Bind(first.Session, first.Bus);
                    condition.Bind(second.Session, second.Bus);
                    Assert.AreEqual(0, first.Bus.GetSubscriberCount<ScoreChangedEvent>());
                    Assert.AreEqual(1, second.Bus.GetSubscriberCount<ScoreChangedEvent>());

                    Assert.IsTrue(first.PlaceSingle(0, 0));
                    Assert.AreEqual(GameState.Playing, first.Session.State);
                    Assert.IsTrue(second.PlaceSingle(0, 0));
                    Assert.AreEqual(GameState.Win, second.Session.State);
                }
                finally
                {
                    Object.DestroyImmediate(conditionObject);
                }
            }
        }

        // The fixture uses public game/configuration APIs only. Nothing directly
        // destroys blocks or fabricates collection, placement, win or loss events.
        internal sealed class SessionFixture : IDisposable
        {
            public const string TestBlockId = "ivy-integration-normal";
            public readonly EventBus Bus = new EventBus();
            public readonly GameSession Session = new GameSession();
            public readonly LevelConfig Level;
            public readonly GridConfig Grid;
            public readonly BlockTypeCollection Types;
            public readonly BlockTypeData Type = new BlockTypeData { TypeId = TestBlockId, Color = Color.red };
            public Chessboard Board => Session.Chessboards[0];

            public SessionFixture(int width, int height, int totalSteps = 0, int earlyEndSteps = 0,
                int collectionRequired = 0, InitialBlockData[] initialBlocks = null)
            {
                Level = ScriptableObject.CreateInstance<LevelConfig>();
                Grid = ScriptableObject.CreateInstance<GridConfig>();
                Types = ScriptableObject.CreateInstance<BlockTypeCollection>();
                Types.BlockTypes.Add(Type);
                Grid.Width = width;
                Grid.Height = height;
                Grid.AllowPlaceShape = true;
                Grid.AutoRefillWhenEmpty = false;
                Level.BlockTypeCollection = Types;
                Level.EnableGameOverCheck = false;
                Level.EnableLayoutProgression = false;
                Level.EnableStepLimit = totalSteps > 0;
                Level.StepLimit = totalSteps;
                Level.EnableEarlyEndStepLimit = earlyEndSteps > 0;
                Level.EarlyEndStepLimit = earlyEndSteps;
                Level.GridConfigs = new[]
                {
                    new GridConfigEntry
                    {
                        SlotId = "Main", LayoutIndex = 0, GridName = "Ivy integration board",
                        Config = Grid, InitialBlocks = initialBlocks
                    }
                };
                if (collectionRequired > 0)
                {
                    Level.CollectionGoals = new[]
                    {
                        new CollectionGoal { BlockTypeId = TestBlockId, RequiredCount = collectionRequired }
                    };
                }
                Session.Initialize(Level, Bus);
            }

            public Shape NewShape(params Vector2Int[] offsets)
            {
                var blocks = new Block[offsets.Length];
                for (int i = 0; i < blocks.Length; i++) blocks[i] = new Block(Type);
                return new Shape(blocks, offsets);
            }

            public bool PlaceSingle(int x, int y)
            {
                return Session.TryPlaceShape(NewShape(Vector2Int.zero), Board, new Vector2Int(x, y), autoCheckGameOver: false);
            }

            public void Dispose()
            {
                Session.Cleanup();
                Bus.Clear();
                Object.DestroyImmediate(Level);
                Object.DestroyImmediate(Grid);
                Object.DestroyImmediate(Types);
            }
        }
    }

    // Editor-only configuration/scene checks stay separate from the historical
    // PlayMode driver, which reflects only IvyAnalyticsIntegrationTests.
    public class IvyAnalyticsConfigurationTests
    {
        private ConfigManager sceneConfigManager;
        private GameObject ownedConfigManagerObject;

        [SetUp]
        public void SetUp()
        {
            // Reuse a caller's configuration without changing its fields.
            // If absent, supply a temporary scene object so GameStatistics.Reset
            // does not create the runtime-only DontDestroyOnLoad fallback.
            sceneConfigManager = Object.FindObjectOfType<ConfigManager>();
            if (sceneConfigManager == null)
            {
                ownedConfigManagerObject = new GameObject("Ivy configuration test ConfigManager");
                sceneConfigManager = ownedConfigManagerObject.AddComponent<ConfigManager>();
            }

        }

        [TearDown]
        public void TearDown()
        {
            if (ownedConfigManagerObject != null)
            {
                Object.DestroyImmediate(ownedConfigManagerObject);
            }

            ownedConfigManagerObject = null;
            sceneConfigManager = null;
        }

        [TestCase(40d, 10d, 10d)]
        [TestCase(10d, 40d, 10d)]
        [TestCase(10d, 10d, 10d)]
        [TestCase(0d, 15d, 15d)]
        [TestCase(15d, 0d, 15d)]
        [TestCase(-1d, 15d, 15d)]
        [TestCase(15d, -1d, 15d)]
        [TestCase(double.NaN, 15d, 15d)]
        [TestCase(15d, double.NaN, 15d)]
        [TestCase(double.PositiveInfinity, 15d, 15d)]
        [TestCase(15d, double.PositiveInfinity, 15d)]
        [TestCase(double.NegativeInfinity, 15d, 15d)]
        [TestCase(0d, 0d, 0d)]
        [TestCase(-1d, double.NaN, 0d)]
        [TestCase(double.PositiveInfinity, double.NegativeInfinity, 0d)]
        [TestCase(0.5d, 1.25d, 0.5d)]
        public void AutomaticBaselineUsesTheFirstFinitePositiveLimit(double first, double second, double expected)
        {
            Assert.AreEqual(expected, InvokeAnalyticsHelper("NearestPositiveLimit", first, second));
        }

        [TestCase(IvyAnalyticsTimeSource.Auto, 20d, 10d, IvyAnalyticsTimeSource.StoreTime)]
        [TestCase(IvyAnalyticsTimeSource.Auto, 10d, 20d, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(IvyAnalyticsTimeSource.Auto, 10d, 10d, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(IvyAnalyticsTimeSource.Auto, 0d, 10d, IvyAnalyticsTimeSource.StoreTime)]
        [TestCase(IvyAnalyticsTimeSource.Auto, 10d, 0d, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(IvyAnalyticsTimeSource.Auto, double.NaN, 10d, IvyAnalyticsTimeSource.StoreTime)]
        [TestCase(IvyAnalyticsTimeSource.Auto, 10d, double.PositiveInfinity, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(IvyAnalyticsTimeSource.Auto, 0d, 0d, IvyAnalyticsTimeSource.Auto)]
        [TestCase(IvyAnalyticsTimeSource.Auto, double.NaN, double.PositiveInfinity, IvyAnalyticsTimeSource.Auto)]
        [TestCase(IvyAnalyticsTimeSource.TailCardTime, 20d, 10d, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(IvyAnalyticsTimeSource.TailCardTime, 0d, 10d, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(IvyAnalyticsTimeSource.StoreTime, 10d, 20d, IvyAnalyticsTimeSource.StoreTime)]
        [TestCase(IvyAnalyticsTimeSource.StoreTime, 10d, 0d, IvyAnalyticsTimeSource.StoreTime)]
        public void CountdownUsesTheSelectedGameplayClockAndKeepsExplicitSources(
            IvyAnalyticsTimeSource requested, double tailLimit, double storeLimit, IvyAnalyticsTimeSource expected)
        {
            Assert.AreEqual(expected, InvokeAnalyticsHelper("ResolveTimeSource", requested, tailLimit, storeLimit));
        }

        [Test]
        public void MissingSourceFieldsUseAutomaticDefaultsWithoutOptingLegacyScenesIntoNewGameRules()
        {
            WithInactiveConfigManager(config =>
            {
                JsonUtility.FromJsonOverwrite("{\"AnalyticsProgressType\":1}", config);
                Assert.AreEqual(4, (int)config.AnalyticsStepSource);
                Assert.AreEqual(2, (int)config.AnalyticsTimeSource);
                Assert.IsTrue(config.UsePlatformConfig, "Missing master-switch fields must retain platform configuration compatibility.");
                Assert.IsFalse(config.UseConfigManagerGameRules,
                    "Older scenes must keep their serialized SceneInitializer rules unless explicitly migrated.");
            });
        }

        [TestCase(0, AnalyticsStepSourceSelection.关卡总步限, IvyAnalyticsStepSource.LevelStepLimit)]
        [TestCase(1, AnalyticsStepSourceSelection.试玩提前结束步数, IvyAnalyticsStepSource.EarlyEndStepLimit)]
        [TestCase(2, AnalyticsStepSourceSelection.首次商店跳转步数, IvyAnalyticsStepSource.FirstStoreStep)]
        [TestCase(3, AnalyticsStepSourceSelection.弹尾卡步数, IvyAnalyticsStepSource.TailCardStep)]
        [TestCase(4, AnalyticsStepSourceSelection.自动, IvyAnalyticsStepSource.Auto)]
        public void SerializedStepSourceNumbersRetainTheirExistingMeaning(int serialized,
            AnalyticsStepSourceSelection editorValue, IvyAnalyticsStepSource runtimeValue)
        {
            WithInactiveConfigManager(config =>
            {
                JsonUtility.FromJsonOverwrite("{\"AnalyticsStepSource\":" + serialized + "}", config);
                Assert.AreEqual(editorValue, config.AnalyticsStepSource);
                Assert.AreEqual(runtimeValue, (IvyAnalyticsStepSource)config.AnalyticsStepSource);
            });
        }

        [TestCase(0, AnalyticsTimeSourceSelection.尾卡时限, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(1, AnalyticsTimeSourceSelection.商店跳转时限, IvyAnalyticsTimeSource.StoreTime)]
        [TestCase(2, AnalyticsTimeSourceSelection.自动, IvyAnalyticsTimeSource.Auto)]
        public void SerializedTimeSourceNumbersRetainTheirExistingMeaning(int serialized,
            AnalyticsTimeSourceSelection editorValue, IvyAnalyticsTimeSource runtimeValue)
        {
            WithInactiveConfigManager(config =>
            {
                JsonUtility.FromJsonOverwrite("{\"AnalyticsTimeSource\":" + serialized + "}", config);
                Assert.AreEqual(editorValue, config.AnalyticsTimeSource);
                Assert.AreEqual(runtimeValue, (IvyAnalyticsTimeSource)config.AnalyticsTimeSource);
            });
        }

        [TestCase("Assets/Scenes/1004.unity", 10f)]
        [TestCase("Assets/Scenes/1014.unity", 0f)]
        public void ShippedScenesOptIntoTheirGameRulesAndAutomaticAnalyticsSources(string scenePath, float firstStoreStep)
        {
            WithShippedSceneConfig(scenePath, config =>
            {
                Assert.IsTrue(config.UseConfigManagerGameRules);
                Assert.AreEqual(AnalyticsStepSourceSelection.自动, config.AnalyticsStepSource);
                Assert.AreEqual(AnalyticsTimeSourceSelection.自动, config.AnalyticsTimeSource);
                Assert.AreEqual(firstStoreStep, config.AutoSkipStep,
                    "Migrating the configuration owner must preserve each scene's existing first store jump.");
            });
        }

        [Test]
        public void Scene1004DownloadButtonsUseTrackedEntry()
        {
            WithShippedSceneConfig("Assets/Scenes/1004.unity", config =>
            {
                var trackedButtons = new List<string>();
                foreach (GameObject root in config.gameObject.scene.GetRootGameObjects())
                {
                    foreach (Button button in root.GetComponentsInChildren<Button>(true))
                    {
                        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                        {
                            var method = button.onClick.GetPersistentMethodName(i);
                            Assert.AreNotEqual(nameof(SceneInitializer.AdSkip), method, button.name + " bypasses CTA reporting.");
                            if (method != nameof(SceneInitializer.OnCtaClicked)) continue;

                            Assert.IsInstanceOf<SceneInitializer>(button.onClick.GetPersistentTarget(i));
                            Assert.AreNotEqual(UnityEngine.Events.UnityEventCallState.Off, button.onClick.GetPersistentListenerState(i));
                            trackedButtons.Add(button.transform.parent.name + "/" + button.name.TrimEnd());
                        }
                    }
                }

                CollectionAssert.IsSubsetOf(new[] { "Top/Set", "bottom/icon", "bottom/Button", "ReplayPanel/Button" },
                    trackedButtons, "All shipped 1004 download buttons, including the hidden endcard, must report before redirecting.");
            });
        }

        [Test]
        public void OnlyUserClicksReportCtaBeforeEndingTheChallenge()
        {
            var owner = new GameObject("CTA entry fixture");
            owner.SetActive(false);
            try
            {
                var initializer = owner.AddComponent<SceneInitializer>();
                var events = new List<string>();
                bool endedAtClick = true;
                var analytics = new IvyPlayableAnalytics(name =>
                {
                    events.Add(name);
                    endedAtClick = initializer.Analytics.Ended;
                });
                SetAnalyticsField(initializer, "playableAnalytics", analytics);

                initializer.AdSkip();
                Assert.IsTrue(analytics.Ended);
                Assert.IsEmpty(events, "Automatic store redirection must not report a click.");

                analytics.BeginRound();
                initializer.OnCtaClicked();
                initializer.OnCtaClicked();
                Assert.IsTrue(analytics.Ended);
                Assert.IsFalse(endedAtClick, "Report the user click before AdSkip ends the challenge.");
                CollectionAssert.AreEqual(new[] { "IvyCtaClicked" }, events, "The same frame may receive multiple UI callbacks.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void FeedbackPlayerObservesBothEndcardsBeforeTheyAppear()
        {
            var owner = new GameObject("Endcard feedback fixture");
            owner.SetActive(false);
            try
            {
                var immediate = new GameObject("Immediate panel");
                immediate.transform.SetParent(owner.transform, false);
                var delayed = new GameObject("Delayed canvas", typeof(Canvas)).GetComponent<Canvas>();
                delayed.transform.SetParent(owner.transform, false);
                var player = owner.AddComponent<CanvasActivateFeedbackPlayer>();
                var fields = new UnityEditor.SerializedObject(player);
                fields.FindProperty("immediatePanel").objectReferenceValue = immediate;
                fields.FindProperty("delayedCanvas").objectReferenceValue = delayed;
                fields.ApplyModifiedPropertiesWithoutUndo();

                typeof(CanvasActivateFeedbackPlayer).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(player, null);
                foreach (GameObject panel in new[] { immediate, delayed.gameObject })
                {
                    Assert.IsFalse(panel.activeSelf, "Registration must not show " + panel.name);
                    var observer = panel.GetComponent<IvyAnalyticsVisibilityObserver>();
                    Assert.NotNull(observer, panel.name + " must be observed before its first activation.");
                    IvyAnalyticsVisibilityObserver.Observe(panel);
                    Assert.AreEqual(1, panel.GetComponents<IvyAnalyticsVisibilityObserver>().Length,
                        "Scene and feedback registration may target the same panel.");
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void Scene1004AutomaticBaselineReportsFirstStageOnThirdRealPlacement()
        {
            WithShippedSceneConfig("Assets/Scenes/1004.unity", config =>
            {
                using (var fixture = new IvyAnalyticsIntegrationTests.SessionFixture(8, 8))
                {
                    WithAnalyticsInitializer(fixture, config, initializer =>
                    {
                        double total = (double)InvokeAnalyticsInstance(initializer, "GetAnalyticsTotal",
                            IvyAnalyticsProgressMode.FixedSteps, config, IvyAnalyticsTimeSource.Auto);
                        Assert.AreEqual(10d, total, "Read the effective first store rule from the shipped 1004 configuration.");
                        var events = new List<string>();
                        var analytics = new IvyPlayableAnalytics(events.Add);
                        analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, total);
                        analytics.IvyChallengeStarted();
                        SetAnalyticsField(initializer, "playableAnalytics", analytics);
                        fixture.Bus.Subscribe<ShapePlacedEvent>(_ => InvokeAnalyticsInstance(initializer, "FlushAnalyticsProgress"));

                        Assert.IsTrue(fixture.PlaceSingle(0, 0));
                        Assert.IsTrue(fixture.PlaceSingle(1, 0));
                        CollectionAssert.AreEqual(new[] { "IvyChallengeStarted" }, events);
                        Assert.IsFalse(fixture.PlaceSingle(1, 0), "Rejected placement must not reach the third step.");
                        Assert.AreEqual(2, fixture.Session.SuccessfulPlacements);
                        Assert.IsTrue(fixture.PlaceSingle(2, 0));
                        CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25" }, events);
                        Assert.AreEqual(3, analytics.PlacementCount);
                        Assert.AreEqual(GameState.Playing, fixture.Session.State);
                    });
                }
            });
        }

        [TestCase(12f, 24f, IvyAnalyticsTimeSource.TailCardTime)]
        [TestCase(24f, 12f, IvyAnalyticsTimeSource.StoreTime)]
        public void AutomaticTwelveSecondBaselineFlushesTheChosenGameplayTimerAtThreeSixAndNineSeconds(
            float tailLimit, float storeLimit, IvyAnalyticsTimeSource expectedSource)
        {
            WithInactiveConfigManager(config =>
            {
                config.TimeLimit = tailLimit;
                config.AutoSkipStep6 = storeLimit;
                using (var fixture = new IvyAnalyticsIntegrationTests.SessionFixture(8, 8))
                {
                    WithAnalyticsInitializer(fixture, config, initializer =>
                    {
                        var source = (IvyAnalyticsTimeSource)InvokeAnalyticsHelper("ResolveTimeSource",
                            (IvyAnalyticsTimeSource)config.AnalyticsTimeSource, (double)tailLimit, (double)storeLimit);
                        Assert.AreEqual(expectedSource, source);
                        double total = (double)InvokeAnalyticsInstance(initializer, "GetAnalyticsTotal",
                            IvyAnalyticsProgressMode.Countdown, config, source);
                        Assert.AreEqual(12d, total);
                        var events = new List<string>();
                        var analytics = new IvyPlayableAnalytics(events.Add);
                        analytics.Configure(IvyAnalyticsProgressMode.Countdown, total);
                        analytics.IvyChallengeStarted();
                        SetAnalyticsField(initializer, "playableAnalytics", analytics);
                        SetAnalyticsField(initializer, "analyticsTimeSource", source);
                        for (int second = 0; second <= 9; second++)
                        {
                            // Different clocks catch accidentally sampling the
                            // other gameplay timer after resolving the baseline.
                            SetAnalyticsField(initializer, "currentTime", source == IvyAnalyticsTimeSource.TailCardTime ? (float)second : 100f);
                            SetAnalyticsField(initializer, "currentTime6", source == IvyAnalyticsTimeSource.StoreTime ? (float)second : 100f);
                            InvokeAnalyticsInstance(initializer, "FlushAnalyticsProgress");
                            InvokeAnalyticsInstance(initializer, "FlushAnalyticsProgress");
                            Assert.AreEqual(second >= 3, events.Contains("IvyChallengePass25"), "second " + second);
                            Assert.AreEqual(second >= 6, events.Contains("IvyChallengePass50"), "second " + second);
                            Assert.AreEqual(second >= 9, events.Contains("IvyChallengePass75"), "second " + second);
                        }
                        CollectionAssert.AreEqual(new[]
                        {
                            "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75"
                        }, events);
                        Assert.IsFalse(analytics.Ended);
                    });
                }
            });
        }

        [TestCase("Assets/Scenes/1004.unity")]
        [TestCase("Assets/Scenes/1014.unity")]
        public void DisabledPlatformConfigKeepsAuthoredRulesAndStillSynchronizesEndFlow(string scenePath)
        {
            WithSceneRuleFixture(scenePath, (initializer, config) =>
            {
                float[] authored = ReadSceneRules(initializer);
                ConfigurePlatformRules(config, 20f);
                config.UsePlatformConfig = false;
                config.UseConfigManagerGameRules = true;
                config.EnableChallengeEndFlow = false;
                InvokeAnalyticsInstance(initializer, "RefreshSpecialRuleOverrides");
                CollectionAssert.AreEqual(authored, ReadSceneRules(initializer));
                Assert.AreEqual(false, ReadAnalyticsField(initializer, "challengeEndFlowEnabled"));

                ConfigurePlatformRules(config, 40f);
                config.EnableChallengeEndFlow = true;
                InvokeAnalyticsInstance(initializer, "RefreshSpecialRuleOverrides");
                CollectionAssert.AreEqual(authored, ReadSceneRules(initializer));
                Assert.AreEqual(true, ReadAnalyticsField(initializer, "challengeEndFlowEnabled"));
            });
        }

        [TestCase("Assets/Scenes/1004.unity")]
        [TestCase("Assets/Scenes/1014.unity")]
        public void DisablingPlatformConfigRestoresTheFirstSceneSnapshotAcrossRuleReapplication(string scenePath)
        {
            WithSceneRuleFixture(scenePath, (initializer, config) =>
            {
                float[] authored = ReadSceneRules(initializer);
                float[] platform = ConfigurePlatformRules(config, 20f);
                config.UsePlatformConfig = true;
                config.UseConfigManagerGameRules = true;
                // Initialize and LoadLevel both use this rule application path.
                InvokeAnalyticsInstance(initializer, "ApplySpecialRuleOverrides", config);
                CollectionAssert.AreEqual(platform, ReadSceneRules(initializer));

                config.UsePlatformConfig = false;
                config.UseConfigManagerGameRules = false;
                InvokeAnalyticsInstance(initializer, "RefreshSpecialRuleOverrides");
                CollectionAssert.AreEqual(authored, ReadSceneRules(initializer),
                    "The master switch must restore both scenes even when the legacy opt-in is false.");

                config.UsePlatformConfig = true;
                platform = ConfigurePlatformRules(config, 40f);
                InvokeAnalyticsInstance(initializer, "ApplySpecialRuleOverrides", config);
                CollectionAssert.AreEqual(platform, ReadSceneRules(initializer));
                // New-round refresh state must not replace the original snapshot
                // with the preceding round's platform values.
                SetAnalyticsField(initializer, "specialRuleSnapshotInitialized", false);
                config.UsePlatformConfig = false;
                InvokeAnalyticsInstance(initializer, "ApplySpecialRuleOverrides", config);
                CollectionAssert.AreEqual(authored, ReadSceneRules(initializer));
            });
        }

        [TestCase("Assets/Scenes/1004.unity", false)]
        [TestCase("Assets/Scenes/1014.unity", true)]
        public void EnabledPlatformConfigPreservesTheLegacySceneOptIn(string scenePath, bool challengeScene)
        {
            WithSceneRuleFixture(scenePath, (initializer, config) =>
            {
                float[] authored = ReadSceneRules(initializer);
                float[] platform = ConfigurePlatformRules(config, 20f);
                config.UsePlatformConfig = true;
                config.UseConfigManagerGameRules = false;
                InvokeAnalyticsInstance(initializer, "RefreshSpecialRuleOverrides");
                CollectionAssert.AreEqual(challengeScene ? platform : authored, ReadSceneRules(initializer));
            });
        }

        private static readonly string[] SceneRuleFieldNames =
        {
            "timeLimit", "autoSkipStep", "autoSkipStep2", "autoSkipStep3", "autoSkipStep4", "autoSkipStep6", "autoSkipStep7"
        };

        private static float[] ConfigurePlatformRules(ConfigManager config, float first)
        {
            config.TimeLimit = first;
            config.AutoSkipStep = first + 1;
            config.AutoSkipStep2 = first + 2;
            config.AutoSkipStep3 = first + 3;
            config.AutoSkipStep4 = first + 4;
            config.AutoSkipStep6 = first + 5;
            config.AutoSkipStep7 = first + 6;
            return new[] { first, first + 1, first + 2, first + 3, first + 4, first + 5, first + 6 };
        }

        private static float[] ReadSceneRules(SceneInitializer initializer)
        {
            var result = new float[SceneRuleFieldNames.Length];
            for (int i = 0; i < result.Length; i++) result[i] = (float)ReadAnalyticsField(initializer, SceneRuleFieldNames[i]);
            return result;
        }

        private static object ReadAnalyticsField(SceneInitializer initializer, string name)
        {
            FieldInfo field = typeof(SceneInitializer).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(field, "Missing runtime scene rule: " + name);
            return field.GetValue(initializer);
        }

        private static void WithSceneRuleFixture(string scenePath, Action<SceneInitializer, ConfigManager> verify)
        {
            WithShippedSceneConfig(scenePath, sceneConfig =>
            {
                SceneInitializer authored = null;
                foreach (GameObject root in sceneConfig.gameObject.scene.GetRootGameObjects())
                {
                    authored = root.GetComponentInChildren<SceneInitializer>(true);
                    if (authored != null) break;
                }
                Assert.NotNull(authored);
                WithInactiveConfigManager(config =>
                {
                    var owner = new GameObject("Ivy scene rule fallback fixture");
                    owner.SetActive(false);
                    FieldInfo singleton = typeof(ConfigManager).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static);
                    Assert.NotNull(singleton);
                    object previous = singleton.GetValue(null);
                    try
                    {
                        var initializer = owner.AddComponent<SceneInitializer>();
                        foreach (string field in SceneRuleFieldNames)
                            SetAnalyticsField(initializer, field, ReadAnalyticsField(authored, field));
                        SetAnalyticsField(initializer, "levelConfig", ReadAnalyticsField(authored, "levelConfig"));
                        singleton.SetValue(null, config);
                        verify(initializer, config);
                    }
                    finally
                    {
                        singleton.SetValue(null, previous);
                        Object.DestroyImmediate(owner);
                    }
                });
            });
        }

        private static void WithShippedSceneConfig(string scenePath, Action<ConfigManager> verify)
        {
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool openedForTest = !scene.IsValid() || !scene.isLoaded;
            if (openedForTest) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                var managers = new List<ConfigManager>();
                foreach (GameObject root in scene.GetRootGameObjects())
                    managers.AddRange(root.GetComponentsInChildren<ConfigManager>(true));
                Assert.AreEqual(1, managers.Count, "Each playable must have one authoritative scene configuration.");
                verify(managers[0]);
            }
            finally
            {
                if (openedForTest) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static object InvokeAnalyticsHelper(string name, params object[] arguments)
        {
            MethodInfo method = typeof(SceneInitializer).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method, "Missing analytics source resolver: " + name);
            return method.Invoke(null, arguments);
        }

        private static object InvokeAnalyticsInstance(SceneInitializer initializer, string name, params object[] arguments)
        {
            MethodInfo method = typeof(SceneInitializer).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(method, "Missing analytics configuration path: " + name);
            return method.Invoke(initializer, arguments);
        }

        private static void SetAnalyticsField(SceneInitializer initializer, string name, object value)
        {
            FieldInfo field = typeof(SceneInitializer).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(field, "Missing runtime analytics state: " + name);
            field.SetValue(initializer, value);
        }

        private static void WithAnalyticsInitializer(IvyAnalyticsIntegrationTests.SessionFixture fixture, ConfigManager config, Action<SceneInitializer> verify)
        {
            var owner = new GameObject("Ivy effective runtime configuration fixture");
            owner.SetActive(false);
            try
            {
                var initializer = owner.AddComponent<SceneInitializer>();
                SetAnalyticsField(initializer, "gameSession", fixture.Session);
                InvokeAnalyticsInstance(initializer, "ApplySpecialRuleOverrides", config);
                verify(initializer);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private static void WithInactiveConfigManager(Action<ConfigManager> verify)
        {
            var owner = new GameObject("Ivy analytics serialized configuration fixture");
            owner.SetActive(false);
            try
            {
                // Keep Awake from registering a second singleton. These tests
                // inspect Unity's field defaults and JSON serialization only.
                verify(owner.AddComponent<ConfigManager>());
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

    }
}
