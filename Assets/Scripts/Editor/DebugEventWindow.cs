using UnityEngine;
using UnityEditor;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Core;
using System.Collections.Generic;

namespace BlockPuzzle.Editor
{
    /// <summary>
    /// 调试窗口 - 用于在编辑器中直接发布游戏事件
    /// </summary>
    public class DebugEventWindow : EditorWindow
    {
        private Vector2 scrollPosition;
        private bool foldoutGameState = true;
        private bool foldoutScore = true;
        private bool foldoutMatch = true;
        private bool foldoutShape = true;
        private bool foldoutLayout = true;
        private bool foldoutCollection = true;

        // 事件参数
        private int comboCount = 1;
        private int scoreValue = 100;
        private int lineCount = 1;
        private int blocksCleared = 8;
        private GameState gameState = GameState.Playing;
        private GameOverReason gameOverReason = GameOverReason.NoValidMoves;
        private string blockTypeId = "normal";
        private int currentCollectionCount = 1;
        private int requiredCollectionCount = 10;

        [MenuItem("Tools/Debug/Event Publisher")]
        public static void ShowWindow()
        {
            var window = GetWindow<DebugEventWindow>("事件发布器");
            window.minSize = new Vector2(300, 400);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("请在运行模式下使用此工具", MessageType.Warning);
                return;
            }

            var eventBus = GetEventBus();
            if (eventBus == null)
            {
                EditorGUILayout.HelpBox("无法获取 EventBus，请确保 SceneInitializer 已初始化", MessageType.Error);
                return;
            }

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            DrawGameStateEvents(eventBus);
            DrawScoreEvents(eventBus);
            DrawMatchEvents(eventBus);
            DrawShapeEvents(eventBus);
            DrawLayoutEvents(eventBus);
            DrawCollectionEvents(eventBus);

            EditorGUILayout.EndScrollView();
        }

        private IEventBus GetEventBus()
        {
            if (SceneInitializer.Instance != null)
            {
                return SceneInitializer.Instance.EventBus;
            }
            return null;
        }

        private void DrawGameStateEvents(IEventBus eventBus)
        {
            foldoutGameState = EditorGUILayout.Foldout(foldoutGameState, "游戏状态事件", true);
            if (!foldoutGameState) return;

            EditorGUI.indentLevel++;

            gameState = (GameState)EditorGUILayout.EnumPopup("目标状态", gameState);
            if (GUILayout.Button("发布 GameStateChangedEvent"))
            {
                eventBus.Publish(new GameStateChangedEvent(gameState, GameState.Playing));
                Debug.Log($"[DebugEvent] GameStateChangedEvent: {gameState}");
            }

            EditorGUILayout.Space(5);

            gameOverReason = (GameOverReason)EditorGUILayout.EnumPopup("失败原因", gameOverReason);
            if (GUILayout.Button("发布 GameOverEvent"))
            {
                eventBus.Publish(new GameOverEvent(gameOverReason, scoreValue));
                Debug.Log($"[DebugEvent] GameOverEvent: {gameOverReason}");
            }

            if (GUILayout.Button("发布 GameWinEvent"))
            {
                eventBus.Publish(new GameWinEvent(scoreValue));
                Debug.Log($"[DebugEvent] GameWinEvent: Score={scoreValue}");
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(10);
        }

        private void DrawScoreEvents(IEventBus eventBus)
        {
            foldoutScore = EditorGUILayout.Foldout(foldoutScore, "分数事件", true);
            if (!foldoutScore) return;

            EditorGUI.indentLevel++;

            scoreValue = EditorGUILayout.IntField("分数", scoreValue);
            if (GUILayout.Button("发布 ScoreChangedEvent"))
            {
                eventBus.Publish(new ScoreChangedEvent { CurrentScore = scoreValue, Delta = scoreValue });
                Debug.Log($"[DebugEvent] ScoreChangedEvent: {scoreValue}");
            }

            EditorGUILayout.Space(5);

            comboCount = EditorGUILayout.IntSlider("连击数", comboCount, 1, 10);
            if (GUILayout.Button("发布 ComboEvent"))
            {
                eventBus.Publish(new ComboEvent(comboCount, scoreValue, Vector3.zero));
                Debug.Log($"[DebugEvent] ComboEvent: Combo={comboCount}");
            }

            if (GUILayout.Button("发布 ComboChangedEvent"))
            {
                eventBus.Publish(new ComboChangedEvent { ComboCount = comboCount });
                Debug.Log($"[DebugEvent] ComboChangedEvent: {comboCount}");
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(10);
        }

        private void DrawMatchEvents(IEventBus eventBus)
        {
            foldoutMatch = EditorGUILayout.Foldout(foldoutMatch, "消除事件", true);
            if (!foldoutMatch) return;

            EditorGUI.indentLevel++;

            lineCount = EditorGUILayout.IntSlider("消除行数", lineCount, 1, 8);
            blocksCleared = EditorGUILayout.IntField("消除方块数", blocksCleared);

            if (GUILayout.Button("发布 LinesClearedEvent"))
            {
                var chessboard = GetFirstChessboard();
                eventBus.Publish(new LinesClearedEvent(lineCount, blocksCleared, scoreValue, chessboard));
                Debug.Log($"[DebugEvent] LinesClearedEvent: Lines={lineCount}, Blocks={blocksCleared}");
            }

            if (GUILayout.Button("发布 MatchClearedEvent"))
            {
                var chessboard = GetFirstChessboard();
                eventBus.Publish(new MatchClearedEvent(lineCount, blocksCleared, scoreValue, chessboard));
                Debug.Log($"[DebugEvent] MatchClearedEvent: Matches={lineCount}, Blocks={blocksCleared}");
            }

            if (GUILayout.Button("发布 GridClearedEvent"))
            {
                var chessboard = GetFirstChessboard();
                eventBus.Publish(new GridClearedEvent(chessboard, 0));
                Debug.Log("[DebugEvent] GridClearedEvent");
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(10);
        }

        private void DrawShapeEvents(IEventBus eventBus)
        {
            foldoutShape = EditorGUILayout.Foldout(foldoutShape, "形状事件", true);
            if (!foldoutShape) return;

            EditorGUI.indentLevel++;

            if (GUILayout.Button("发布 ShapePickedUpEvent"))
            {
                eventBus.Publish(new ShapePickedUpEvent(null, Vector3.zero));
                Debug.Log("[DebugEvent] ShapePickedUpEvent");
            }

            if (GUILayout.Button("发布 ShapeDropCancelledEvent"))
            {
                eventBus.Publish(new ShapeDropCancelledEvent(null, "Debug"));
                Debug.Log("[DebugEvent] ShapeDropCancelledEvent");
            }

            if (GUILayout.Button("发布 ShapeSlotRefilledEvent"))
            {
                var chessboard = GetFirstChessboard();
                eventBus.Publish(new ShapeSlotRefilledEvent(chessboard, 0, null));
                Debug.Log("[DebugEvent] ShapeSlotRefilledEvent");
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(10);
        }

        private void DrawLayoutEvents(IEventBus eventBus)
        {
            foldoutLayout = EditorGUILayout.Foldout(foldoutLayout, "布局事件", true);
            if (!foldoutLayout) return;

            EditorGUI.indentLevel++;

            if (GUILayout.Button("发布 LayoutChangedEvent"))
            {
                var chessboard = GetFirstChessboard();
                eventBus.Publish(new LayoutChangedEvent(chessboard, 0, "slot_0", 0, null));
                Debug.Log("[DebugEvent] LayoutChangedEvent");
            }

            if (GUILayout.Button("发布 BeforeLayoutChangeEvent"))
            {
                var chessboard = GetFirstChessboard();
                eventBus.Publish(new BeforeLayoutChangeEvent(chessboard, 0));
                Debug.Log("[DebugEvent] BeforeLayoutChangeEvent");
            }

            if (GUILayout.Button("发布 LayoutOrientationChangedEvent (横屏)"))
            {
                eventBus.Publish(new LayoutOrientationChangedEvent(
                    ScreenOrientationType.Landscape, 
                    ScreenOrientationType.Portrait, 
                    null));
                Debug.Log("[DebugEvent] LayoutOrientationChangedEvent: Landscape");
            }

            if (GUILayout.Button("发布 LayoutOrientationChangedEvent (竖屏)"))
            {
                eventBus.Publish(new LayoutOrientationChangedEvent(
                    ScreenOrientationType.Portrait, 
                    ScreenOrientationType.Landscape, 
                    null));
                Debug.Log("[DebugEvent] LayoutOrientationChangedEvent: Portrait");
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(10);
        }

        private void DrawCollectionEvents(IEventBus eventBus)
        {
            foldoutCollection = EditorGUILayout.Foldout(foldoutCollection, "收集事件", true);
            if (!foldoutCollection) return;

            EditorGUI.indentLevel++;

            blockTypeId = EditorGUILayout.TextField("方块类型ID", blockTypeId);
            currentCollectionCount = EditorGUILayout.IntField("当前数量", currentCollectionCount);
            requiredCollectionCount = EditorGUILayout.IntField("目标数量", requiredCollectionCount);

            if (GUILayout.Button("发布 CollectionProgressChangedEvent"))
            {
                eventBus.Publish(new CollectionProgressChangedEvent
                {
                    BlockTypeId = blockTypeId,
                    CurrentCount = currentCollectionCount,
                    RequiredCount = requiredCollectionCount,
                    IsGoalCompleted = currentCollectionCount >= requiredCollectionCount,
                    IsAllGoalsCompleted = false
                });
            }

            EditorGUI.indentLevel--;
        }

        private Chessboard GetFirstChessboard()
        {
            if (SceneInitializer.Instance?.Session != null)
            {
                var chessboards = SceneInitializer.Instance.Session.Chessboards;
                if (chessboards != null && chessboards.Count > 0)
                {
                    return chessboards[0];
                }
            }
            return null;
        }
    }
}
