using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 反馈分发器 - 订阅游戏事件并分发给所有注册的 FeedbackPlayer
    /// Luna/WebGL 优化：使用事件类型索引提高分发效率
    /// </summary>
    public class FeedbackDispatcher : MonoBehaviour
    {
        private static FeedbackDispatcher instance;
        private static List<FeedbackPlayer> players = new List<FeedbackPlayer>();
        private static List<SoundFeedbackPlayer> soundPlayers = new List<SoundFeedbackPlayer>();
        private static List<ActivateObjectFeedbackPlayer> activatePlayers = new List<ActivateObjectFeedbackPlayer>();
        
        // 按事件类型索引的播放器列表（优化分发效率）
        private static Dictionary<GameEventType, List<FeedbackPlayer>> playersByEventType = new Dictionary<GameEventType, List<FeedbackPlayer>>();
        private static Dictionary<GameEventType, List<SoundFeedbackPlayer>> soundPlayersByEventType = new Dictionary<GameEventType, List<SoundFeedbackPlayer>>();
        private static Dictionary<GameEventType, List<ActivateObjectFeedbackPlayer>> activatePlayersByEventType = new Dictionary<GameEventType, List<ActivateObjectFeedbackPlayer>>();
        private static bool indexDirty = true;  // 索引是否需要重建
        
        private IEventBus eventBus;
        private Dictionary<Chessboard, GridView> gridViewMap = new Dictionary<Chessboard, GridView>();
        
        // 收集目标类型缓存
        private HashSet<string> collectionTargetTypes = new HashSet<string>();
        private Dictionary<string, Sprite> collectionFlySprites = new Dictionary<string, Sprite>();

        // 记录当前拖动形状的主颜色，供 1014 客户端艺术字选择对应颜色预制体。
        private static string lastDraggingTypeId;
        private static Sprite lastDraggingSprite;
        private static Color lastDraggingColor = Color.white;
        // The line-clear preview event carries the source shape but not its
        // board anchor. Keep the latest valid drag anchor so the preview
        // player can evaluate targets from the shape itself, matching the
        // client event sequence (ShapeDragPreview -> LineClearPreview).
        private static Vector2Int lastDraggingGridPosition;
        private static bool hasDraggingGridPosition;
        
        public static FeedbackDispatcher Instance => instance;
        
        /// <summary>
        /// 注册 FeedbackPlayer
        /// </summary>
        public static void Register(FeedbackPlayer player)
        {
            if (player != null && !players.Contains(player))
            {
                players.Add(player);
                indexDirty = true;
            }
        }
        
        /// <summary>
        /// 注册 SoundFeedbackPlayer
        /// </summary>
        public static void Register(SoundFeedbackPlayer player)
        {
            if (player != null && !soundPlayers.Contains(player))
            {
                soundPlayers.Add(player);
                indexDirty = true;
            }
        }
        
        /// <summary>
        /// 注册 ActivateObjectFeedbackPlayer
        /// </summary>
        public static void Register(ActivateObjectFeedbackPlayer player)
        {
            if (player != null && !activatePlayers.Contains(player))
            {
                activatePlayers.Add(player);
                indexDirty = true;
            }
        }
        
        /// <summary>
        /// 注销 FeedbackPlayer
        /// </summary>
        public static void Unregister(FeedbackPlayer player)
        {
            if (player != null)
            {
                players.Remove(player);
                indexDirty = true;
            }
        }
        
        /// <summary>
        /// 注销 SoundFeedbackPlayer
        /// </summary>
        public static void Unregister(SoundFeedbackPlayer player)
        {
            if (player != null)
            {
                soundPlayers.Remove(player);
                indexDirty = true;
            }
        }
        
        /// <summary>
        /// 注销 ActivateObjectFeedbackPlayer
        /// </summary>
        public static void Unregister(ActivateObjectFeedbackPlayer player)
        {
            if (player != null)
            {
                activatePlayers.Remove(player);
                indexDirty = true;
            }
        }
        
        /// <summary>
        /// 重建事件类型索引
        /// </summary>
        private static void RebuildIndex()
        {
            playersByEventType.Clear();
            soundPlayersByEventType.Clear();
            activatePlayersByEventType.Clear();
            
            foreach (var player in players)
            {
                if (player == null) continue;
                var eventType = player.TriggerEvent;
                if (!playersByEventType.ContainsKey(eventType))
                {
                    playersByEventType[eventType] = new List<FeedbackPlayer>(4);
                }
                playersByEventType[eventType].Add(player);
            }
            
            // 为 ActivateObjectFeedbackPlayer 构建索引
            foreach (var player in activatePlayers)
            {
                if (player == null) continue;
                foreach (var eventType in player.GetListenedEventTypes())
                {
                    if (!activatePlayersByEventType.ContainsKey(eventType))
                    {
                        activatePlayersByEventType[eventType] = new List<ActivateObjectFeedbackPlayer>(4);
                    }
                    activatePlayersByEventType[eventType].Add(player);
                }
            }
            
            // SoundFeedbackPlayer 使用 eventConfigs 列表，不能简单索引
            // 保持原有的遍历方式
            
            indexDirty = false;
        }
        
        /// <summary>
        /// 初始化分发器
        /// </summary>
        public void Initialize(IEventBus eventBus)
        {
            instance = this;
            this.eventBus = eventBus;
            
            // 缓存收集目标类型
            CacheCollectionTargetTypes();
            
            SubscribeToEvents();
        }

        public void RefreshCollectionTargets()
        {
            CacheCollectionTargetTypes();
        }
        
        /// <summary>
        /// 缓存收集目标方块类型
        /// </summary>
        private void CacheCollectionTargetTypes()
        {
            collectionTargetTypes.Clear();
            collectionFlySprites.Clear();
            
            var levelConfig = SceneInitializer.Instance?.LevelConfig;
            if (levelConfig?.CollectionGoals == null) return;
            
            foreach (var goal in levelConfig.CollectionGoals)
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
        
        /// <summary>
        /// 注册 GridView（用于位置计算）
        /// </summary>
        public void RegisterGridView(Chessboard chessboard, GridView gridView)
        {
            if (chessboard == null || gridView == null) return;
            
            gridViewMap[chessboard] = gridView;
            
            // 触发 GridInitialized 事件
            Dispatch(new FeedbackContext
            {
                EventType = GameEventType.GridInitialized,
                Chessboard = chessboard,
                GridView = gridView
            });
        }
        
        /// <summary>
        /// 注销 GridView
        /// </summary>
        public void UnregisterGridView(Chessboard chessboard)
        {
            if (chessboard != null)
            {
                gridViewMap.Remove(chessboard);
            }
        }

        
        #region 事件订阅
        
        private void SubscribeToEvents()
        {
            if (eventBus == null) return;
            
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
        
        private void UnsubscribeFromEvents()
        {
            if (eventBus == null) return;
            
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
        
        #endregion
        
        #region 事件处理
        
        private void OnShapePlaced(ShapePlacedEvent e)
        {
            if (e?.TargetChessboard == null) return;
            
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
        
        private void OnBlockDestroyed(BlockDestroyedEvent e)
        {
            if (e?.Chessboard == null) return;
            
            gridViewMap.TryGetValue(e.Chessboard, out var gridView);
            
            string blockTypeId = e.Block.IsValid ? (e.Block.Type != null ? e.Block.Type.TypeId : null) : null;
            bool isCollectionTarget = !string.IsNullOrEmpty(blockTypeId) && collectionTargetTypes.Contains(blockTypeId);
            
            // 普通方块销毁事件
            Dispatch(new FeedbackContext
            {
                EventType = GameEventType.BlockDestroyed,
                Chessboard = e.Chessboard,
                GridView = gridView,
                GridPosition = e.Position,
                WorldPosition = GetWorldPosition(e.Chessboard, e.Position),
                BlockTypeId = blockTypeId,
                BlockType = e.Block.IsValid ? e.Block.Type : null,
                IsCollectionTarget = isCollectionTarget
            });
            
            // 如果是收集目标方块，额外发送收集飞行事件
            // Gem collection is dispatched by MechanicPreviewBridge with the
            // dedicated Fly sprite. Sending it here as well uses the board
            // sprite (which includes the tile backing) and creates a second,
            // visually incorrect fly icon.
            bool isMechanicGem = blockTypeId != null
                && blockTypeId.StartsWith("2_", System.StringComparison.Ordinal);
            if (isCollectionTarget && !isMechanicGem)
            {
                Vector3 targetPos = Vector3.zero;
                var display = CollectionGoalDisplay.Instance;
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
                        BlockType = e.Block.IsValid ? e.Block.Type : null,
                        CollectionTargetPosition = targetPos,
                        IsCollectionTarget = true
                    });
                }
            }
        }

        private Sprite GetCollectionFlySprite(string blockTypeId)
        {
            if (string.IsNullOrEmpty(blockTypeId)) return null;
            return collectionFlySprites.TryGetValue(blockTypeId, out var sprite) ? sprite : null;
        }

        public void PlayCollectionFlyToTarget(Chessboard chessboard, Vector2Int position, BlockTypeData flyBlockType, string targetBlockTypeId)
        {
            PlayCollectionFlyToTarget(chessboard, position, flyBlockType, targetBlockTypeId, null, null, null, null, null, null);
        }

        public void PlayCollectionFlyToTarget(
            Chessboard chessboard,
            Vector2Int position,
            BlockTypeData flyBlockType,
            string targetBlockTypeId,
            GameObject spinePrefab,
            string flyAnimation,
            string landAnimation,
            string flyStartBoneName = null,
            Vector3? flyWorldScale = null,
            Vector3? flyStartWorldPosition = null)
        {
            if (chessboard == null || string.IsNullOrEmpty(targetBlockTypeId)) return;

            gridViewMap.TryGetValue(chessboard, out var gridView);
            Vector3 targetPos = CollectionGoalDisplay.Instance != null
                ? CollectionGoalDisplay.Instance.GetGoalIconWorldPosition(targetBlockTypeId)
                : Vector3.zero;
            if (targetPos == Vector3.zero) return;

            Dispatch(new FeedbackContext
            {
                EventType = GameEventType.CollectionBlockDestroyed,
                Chessboard = chessboard,
                GridView = gridView,
                GridPosition = position,
                WorldPosition = flyStartWorldPosition ?? GetWorldPosition(chessboard, position),
                BlockTypeId = targetBlockTypeId,
                BlockType = flyBlockType,
                CollectionTargetPosition = targetPos,
                CollectionFlySprite = flyBlockType?.Sprite ?? GetCollectionFlySprite(targetBlockTypeId),
                CollectionFlySpinePrefab = spinePrefab,
                CollectionFlyAnimation = flyAnimation,
                CollectionLandAnimation = landAnimation,
                CollectionFlyStartBoneName = flyStartBoneName,
                CollectionFlyWorldScale = flyWorldScale,
                CollectionFlyStartAnchorPosition = flyStartWorldPosition,
                IsCollectionTarget = true
            });
        }
        
        private void OnLinesCleared(LinesClearedEvent e)
        {
            if (e?.Chessboard == null) return;
            
            gridViewMap.TryGetValue(e.Chessboard, out var gridView);
            
            // 获取当前连击数
            int currentCombo = 0;
            if (BlockPuzzle.Systems.SceneInitializer.Instance != null && 
                BlockPuzzle.Systems.SceneInitializer.Instance.Session != null && 
                BlockPuzzle.Systems.SceneInitializer.Instance.Session.ScoreManager != null)
            {
                currentCombo = BlockPuzzle.Systems.SceneInitializer.Instance.Session.ScoreManager.ComboCount;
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
        
        private void OnMatchCleared(MatchClearedEvent e)
        {
            if (e?.Chessboard == null) return;
            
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
        
        private void OnLineClearPreview(LineClearPreviewEvent e)
        {
            if (e?.Chessboard == null) return;
            
            gridViewMap.TryGetValue(e.Chessboard, out var gridView);
            
            Dispatch(new FeedbackContext
            {
                EventType = GameEventType.LineClearPreview,
                Chessboard = e.Chessboard,
                GridView = gridView,
                PreviewRows = e.PreviewRows,
                PreviewColumns = e.PreviewColumns,
                Shape = e.SourceShape,
                GridPosition = hasDraggingGridPosition ? lastDraggingGridPosition : Vector2Int.zero,
                DraggingBlockTypeId = lastDraggingTypeId,
                DraggingBlockSprite = lastDraggingSprite,
                DraggingBlockColor = lastDraggingColor
            });
        }
        
        private void OnShapeDragPreview(ShapeDragPreviewEvent e)
        {
            if (e?.Chessboard == null) return;
            
            gridViewMap.TryGetValue(e.Chessboard, out var gridView);

            // 缓存拖动形状中第一个有效方块的颜色；LinesCleared 事件本身不携带颜色。
            if (e.Shape != null && e.Shape.Blocks != null && e.Shape.Blocks.Length > 0)
            {
                if (e.Chessboard.IsValidPosition(e.GridPosition))
                {
                    lastDraggingGridPosition = e.GridPosition;
                    hasDraggingGridPosition = true;
                }

                foreach (var block in e.Shape.Blocks)
                {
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
                ComboCount = e?.ComboCount ?? 0,
                WorldPosition = e?.Position ?? Vector3.zero
            });
        }
        
        private void OnGridCleared(GridClearedEvent e)
        {
            if (e?.Chessboard == null) return;
            
            gridViewMap.TryGetValue(e.Chessboard, out var gridView);
            
            Dispatch(new FeedbackContext
            {
                EventType = GameEventType.GridCleared,
                Chessboard = e.Chessboard,
                GridView = gridView
            });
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
            if (e?.Chessboard == null) return;
            
            gridViewMap.TryGetValue(e.Chessboard, out var gridView);
            
            Dispatch(new FeedbackContext
            {
                EventType = GameEventType.ShapeSlotRefilled,
                Chessboard = e.Chessboard,
                GridView = gridView,
                Shape = e.NewShape
            });
        }
        
        private void OnShapePickedUp(ShapePickedUpEvent e)
        {
            if (e == null) return;
            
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
        
        #endregion

        
        #region 分发逻辑
        
        /// <summary>
        /// 分发 FeedbackContext 给所有匹配的 FeedbackPlayer
        /// 使用事件类型索引优化分发效率
        /// </summary>
        private void Dispatch(FeedbackContext context)
        {
            if (context == null) return;
            
            // 如果索引需要重建，先重建
            if (indexDirty)
            {
                RebuildIndex();
            }
            
            var eventType = context.EventType;
            
            // 分发给 FeedbackPlayer（使用索引）
            if (playersByEventType.TryGetValue(eventType, out var matchedPlayers))
            {
                foreach (var player in matchedPlayers)
                {
                    if (player == null || !player.enabled) continue;
                    if (!player.CanPlay(context)) continue;
                    
                    if (player.Delay > 0)
                    {
                        StartCoroutine(PlayDelayed(player, context));
                    }
                    else
                    {
                        player.Play(context);
                    }
                }
            }
            
            // 分发给 ActivateObjectFeedbackPlayer（使用索引）
            if (activatePlayersByEventType.TryGetValue(eventType, out var matchedActivatePlayers))
            {
                foreach (var player in matchedActivatePlayers)
                {
                    if (player == null || !player.enabled) continue;
                    if (!player.CanPlay(context)) continue;
                    
                    player.Play(context);
                }
            }
            
            // 分发给 SoundFeedbackPlayer（保持原有遍历方式，因为它们使用 eventConfigs 列表）
            foreach (var soundPlayer in soundPlayers)
            {
                if (soundPlayer == null || !soundPlayer.enabled) continue;
                if (!soundPlayer.CanPlay(context)) continue;
                
                soundPlayer.Play(context);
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
        
        #endregion
        
        #region 位置计算
        
        /// <summary>
        /// 获取网格位置对应的世界坐标
        /// </summary>
        public Vector3 GetWorldPosition(Chessboard chessboard, Vector2Int gridPos)
        {
            if (gridViewMap.TryGetValue(chessboard, out var gridView))
            {
                Vector3 localPos = gridView.GetCellWorldPosition(gridPos);
                return gridView.transform.TransformPoint(localPos);
            }
            
            // 回退计算
            float cellSize = (chessboard?.ActualCellSize ?? 100f) / 100f;
            float spacing = (chessboard?.Config?.CellSpacing ?? 2f) / 100f;
            return new Vector3(gridPos.x * (cellSize + spacing), gridPos.y * (cellSize + spacing), 0);
        }
        
        /// <summary>
        /// 获取 GridView
        /// </summary>
        public GridView GetGridView(Chessboard chessboard)
        {
            gridViewMap.TryGetValue(chessboard, out var gridView);
            return gridView;
        }
        
        #endregion
        
        #region 清理
        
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
        
        #endregion
    }
}
