using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using Manager;
using MechanicPuzzle.Preview;
using MechanicPuzzle.Shared;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlockPuzzle.Tests.Editor
{
    public class IvyAnalyticsDeferredCollectionTests
    {
        [TestCase(1)]
        [TestCase(40)]
        public void LastMailboxClearWaitsForRealQueuedCollectionAndWins(int stepLimit)
        {
            using (var fixture = new MailboxFixture(stepLimit, 1))
            {
                int failures = 0;
                int wins = 0;
                fixture.Bus.Subscribe<GameOverEvent>(_ => failures++);
                fixture.Bus.Subscribe<GameWinEvent>(_ => wins++);
                fixture.PlaceFinalRow();

                Assert.AreEqual(GameState.Playing, fixture.Session.State);
                Assert.IsTrue(fixture.Session.IsAwaitingGoalSettlement);
                Assert.AreEqual(1, fixture.Session.PendingGoalCollectionCount);
                Assert.AreEqual(0, fixture.Session.CollectionTracker.GetProgress("4_1").current);
                Assert.Greater(fixture.Bridge.Runtime.PeekAnimationRequests().Count, 0);
                Assert.IsFalse(fixture.PlaceSingle(0, (fixture.FinalRow + 1) % 8), "No extra move is accepted while the final goal settles.");
                Assert.AreEqual(stepLimit, fixture.Session.SuccessfulPlacements);

                fixture.ProcessQueuedAnimationsWithoutVisuals();

                Assert.AreEqual(1, fixture.Session.CollectionTracker.GetProgress("4_1").current);
                Assert.AreEqual(GameState.Win, fixture.Session.State);
                Assert.AreEqual(1, wins);
                Assert.AreEqual(0, failures);
                Assert.AreEqual(0, fixture.Session.PendingGoalCollectionCount);
                Assert.IsFalse(fixture.Session.IsAwaitingGoalSettlement);
                fixture.CancelBridge();
                Assert.AreEqual(0, failures, "Cleanup after a real win must not emit a later failure.");
            }
        }

        [Test]
        public void SettledMailboxBelowGoalFailsOnceWithoutInventingSuccess()
        {
            using (var fixture = new MailboxFixture(1, 2))
            {
                var failures = new List<GameOverEvent>();
                int wins = 0;
                fixture.Bus.Subscribe<GameOverEvent>(failures.Add);
                fixture.Bus.Subscribe<GameWinEvent>(_ => wins++);
                fixture.PlaceFinalRow();
                Assert.IsTrue(fixture.Session.IsAwaitingGoalSettlement);
                fixture.ProcessQueuedAnimationsWithoutVisuals();
                Assert.AreEqual(1, fixture.Session.CollectionTracker.GetProgress("4_1").current);
                Assert.AreEqual(GameState.GameOver, fixture.Session.State);
                Assert.AreEqual(1, failures.Count);
                Assert.AreEqual(GameOverReason.OutOfSteps, failures[0].Reason);
                Assert.IsFalse(failures[0].IsPlayableAutoEnd);
                Assert.AreEqual(0, wins);
                fixture.CancelBridge();
                Assert.AreEqual(1, failures.Count);
            }
        }

        [Test]
        public void CanceledMailboxAnimationReleasesFinalMoveWithoutFabricatingCollection()
        {
            using (var fixture = new MailboxFixture(1, 1))
            {
                int failures = 0;
                fixture.Bus.Subscribe<GameOverEvent>(_ => failures++);
                fixture.PlaceFinalRow();
                Assert.IsTrue(fixture.Session.IsAwaitingGoalSettlement);
                fixture.CancelBridge();
                fixture.CancelBridge();
                Assert.AreEqual(GameState.GameOver, fixture.Session.State);
                Assert.AreEqual(1, failures);
                Assert.AreEqual(0, fixture.Session.PendingGoalCollectionCount);
                Assert.AreEqual(0, fixture.Session.CollectionTracker.GetProgress("4_1").current);
            }
        }

        [Test]
        public void ActiveMailboxAnimationRemainsPendingAfterItsWorkerEnds()
        {
            using (var fixture = new MailboxFixture(1, 1))
            {
                fixture.PlaceFinalRow();
                fixture.StartQueuedAnimationsWithRealOverlay();
                Assert.AreEqual(1, fixture.Session.PendingGoalCollectionCount, "The real mailbox action has started; its bread event has not occurred yet.");
                fixture.MarkWorkerFinished();
                IEnumerator watcher = fixture.CreateSettlementWatcher();
                Assert.IsTrue(watcher.MoveNext());
                Assert.IsTrue(watcher.MoveNext());
                Assert.AreEqual(1, fixture.Session.PendingGoalCollectionCount, "An active action outlives its scheduling worker.");
                Assert.AreEqual(GameState.Playing, fixture.Session.State);
                (watcher as IDisposable)?.Dispose();
            }
        }

        [Test]
        public void PausedFinalMailboxSettlementFinishesFailureOnResume()
        {
            using (var fixture = new MailboxFixture(1, 2))
            {
                int failures = 0;
                fixture.Bus.Subscribe<GameOverEvent>(_ => failures++);
                fixture.PlaceFinalRow();
                fixture.Session.Pause();
                fixture.ProcessQueuedAnimationsWithoutVisuals();
                Assert.AreEqual(GameState.Paused, fixture.Session.State);
                Assert.AreEqual(0, fixture.Session.PendingGoalCollectionCount);
                Assert.IsTrue(fixture.Session.IsAwaitingGoalSettlement);
                Assert.AreEqual(0, failures);
                fixture.Session.Resume();
                Assert.AreEqual(GameState.GameOver, fixture.Session.State);
                Assert.IsFalse(fixture.Session.IsAwaitingGoalSettlement);
                Assert.AreEqual(1, failures);
                fixture.Session.Resume();
                fixture.CancelBridge();
                Assert.AreEqual(1, failures);
            }
        }

        // Reflection only wires an isolated scene harness and advances the
        // existing animation-queue fallback. All hits/queues/collection/outcomes
        // come from actual TryPlaceShape -> MatchExecutor -> bridge callbacks.
        private sealed class MailboxFixture : IDisposable
        {
            private static readonly BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
            private readonly FieldInfo singleton = typeof(SceneInitializer).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            private readonly object previousInitializer;
            private readonly MatchExecutor.BlockClearInterceptor previousClearHook;
            private readonly GameObject root;
            private readonly GameObject ownedConfig;
            private readonly LevelConfig level;
            private readonly GridConfig grid;
            private readonly BlockTypeCollection types;
            private readonly BlockTypeData normal = new BlockTypeData { TypeId = "red", Color = Color.red };
            private readonly SceneInitializer initializer;
            private readonly int stepLimit;
            public readonly EventBus Bus = new EventBus();
            public readonly GameSession Session = new GameSession();
            public readonly MechanicPreviewBridge Bridge;
            public readonly int FinalRow;

            public MailboxFixture(int stepLimit, int required)
            {
                this.stepLimit = stepLimit;
                if (Object.FindObjectOfType<ConfigManager>() == null)
                {
                    ownedConfig = new GameObject("Deferred collection ConfigManager");
                    ownedConfig.AddComponent<ConfigManager>();
                }
                previousInitializer = singleton.GetValue(null);
                previousClearHook = MatchExecutor.BeforeBlockClear;
                singleton.SetValue(null, null);
                MatchExecutor.BeforeBlockClear = null;
                root = new GameObject("Real deferred mailbox fixture");
                root.SetActive(false);
                initializer = root.AddComponent<SceneInitializer>();
                singleton.SetValue(null, initializer);
                Set(initializer, "autoInitialize", false);

                level = ScriptableObject.CreateInstance<LevelConfig>();
                grid = ScriptableObject.CreateInstance<GridConfig>();
                types = ScriptableObject.CreateInstance<BlockTypeCollection>();
                types.BlockTypes.Add(normal);
                types.BlockTypes.Add(new BlockTypeData { TypeId = "4_1", Color = Color.yellow });
                grid.Width = grid.Height = 8;
                grid.AllowPlaceShape = true;
                grid.AutoRefillWhenEmpty = false;
                level.BlockTypeCollection = types;
                level.EnableGameOverCheck = false;
                level.EnableLayoutProgression = false;
                level.EnableSpecialMechanics = true;
                level.EnableStepLimit = level.EnableEarlyEndStepLimit = true;
                level.StepLimit = level.EarlyEndStepLimit = stepLimit;
                level.GridConfigs = new[] { new GridConfigEntry { SlotId = "Main", Config = grid } };
                var config = new MechanicLevelConfig { stepCount = stepLimit };
                config.target.values = new List<int> { MechanicBlockTypes.MailBox, 1, required };
                config.board[7][0] = new List<int> { MechanicBlockTypes.MailBox, 1 };
                for (int x = 1; x < 7; x++) config.board[7][x] = new List<int> { MechanicBlockTypes.Normal, 7 };
                string json = MechanicJsonCodec.ToJson(config);
                level.SpecialMechanicJson = json;
                Session.Initialize(level, Bus);
                Set(initializer, "levelConfig", level);
                Set(initializer, "gameSession", Session);
                Set(initializer, "eventBus", Bus);
                Bridge = root.AddComponent<MechanicPreviewBridge>();
                Set(Bridge, "applyOnStart", false);
                var registry = Resources.Load<MechanicVisualRegistry>("Config/Mechanic/MechanicVisualRegistry");
                Assert.IsNotNull(registry, "Use the real runtime registry before mapping the mailbox board.");
                Set(Bridge, "visualRegistry", registry);
                Bridge.ApplyJsonToSession(json, Session);
                Invoke(Bridge, "BindEvents", Bus);
                root.SetActive(true);
                Delegate installed = MatchExecutor.BeforeBlockClear;
                bool hasHook = false;
                if (installed != null)
                    foreach (Delegate callback in installed.GetInvocationList()) hasHook |= callback.Target == Bridge;
                if (!hasHook) Invoke(Bridge, "OnEnable");
                for (int y = 0; y < 8; y++)
                    if (Bridge.Runtime.cells[0, y].baseBlock?.type == MechanicBlockTypes.MailBox) FinalRow = y;
                Assert.AreEqual("mechanic_invisible_occupancy", Session.Chessboards[0].GetCell(0, FinalRow).CurrentBlock.Value.Type.TypeId,
                    "The real Spine mailbox uses invisible native occupancy; native collection must not count its target twice.");
            }

            public bool PlaceSingle(int x, int y)
            {
                var shape = new Shape(new[] { new Block(normal) }, new[] { Vector2Int.zero });
                return Session.TryPlaceShape(shape, Session.Chessboards[0], new Vector2Int(x, y), autoCheckGameOver: false);
            }

            public void PlaceFinalRow()
            {
                if (stepLimit == 40)
                {
                    // Thirty-nine genuine placements leave every column short
                    // of a match, preserving the mailbox row for move forty.
                    var rows = new List<int>();
                    for (int y = 0; y < 8 && rows.Count < 6; y++) if (y != FinalRow) rows.Add(y);
                    foreach (int y in rows)
                        for (int x = 1; x <= 6; x++) Assert.IsTrue(PlaceSingle(x, y));
                    for (int i = 0; i < 3; i++) Assert.IsTrue(PlaceSingle(7, rows[i]));
                }
                Assert.IsTrue(PlaceSingle(7, FinalRow));
                Assert.AreEqual(stepLimit, Session.SuccessfulPlacements);
            }

            public void ProcessQueuedAnimationsWithoutVisuals()
            {
                GridView view = CreateAnimationView();
                Invoke(Bridge, "PlayMechanicAnimationRequests", view, Bridge.Runtime.ConsumeAnimationRequests(), null);
            }

            public void StartQueuedAnimationsWithRealOverlay()
            {
                GridView view = CreateAnimationView();
                MechanicVisualRegistry registry = Resources.Load<MechanicVisualRegistry>("Config/Mechanic/MechanicVisualRegistry");
                Assert.IsNotNull(registry);
                var overlayObject = new GameObject("Real mailbox animation owner");
                overlayObject.transform.SetParent(root.transform);
                MechanicOverlayView overlay = overlayObject.AddComponent<MechanicOverlayView>();
                overlay.Bind(view, Bridge.Runtime, registry);
                Set(Bridge, "overlayView", overlay);
                Set(Bridge, "visualRegistry", registry);
                Invoke(Bridge, "PlayMechanicAnimationRequests", view, Bridge.Runtime.ConsumeAnimationRequests(), null);
            }

            public void MarkWorkerFinished()
            {
                Set(Bridge, "postClearMechanicUpdateScheduled", false);
                Set(Bridge, "postClearMechanicUpdatePending", false);
            }

            public IEnumerator CreateSettlementWatcher()
            {
                return (IEnumerator)Invoke(Bridge, "WatchPendingGoalCollections");
            }

            private GridView CreateAnimationView()
            {
                var viewObject = new GameObject("Animation board view");
                viewObject.transform.SetParent(root.transform);
                GridView view = viewObject.AddComponent<GridView>();
                Set(view, "chessboard", Session.Chessboards[0]);
                return view;
            }

            public void CancelBridge()
            {
                Invoke(Bridge, "OnDisable");
            }

            public void Dispose()
            {
                Invoke(Bridge, "OnDisable");
                Invoke(Bridge, "UnbindEvents");
                Session.Cleanup();
                Bus.Clear();
                Object.DestroyImmediate(root);
                singleton.SetValue(null, previousInitializer);
                MatchExecutor.BeforeBlockClear = previousClearHook;
                Object.DestroyImmediate(level);
                Object.DestroyImmediate(grid);
                Object.DestroyImmediate(types);
                if (ownedConfig != null) Object.DestroyImmediate(ownedConfig);
            }

            private static void Set(object target, string field, object value)
            {
                target.GetType().GetField(field, InstancePrivate).SetValue(target, value);
            }

            private static object Invoke(object target, string method, params object[] args)
            {
                return target.GetType().GetMethod(method, InstancePrivate).Invoke(target, args);
            }
        }
    }
}
