using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 形状创建事件
    /// </summary>
    public class ShapeCreatedEvent : IEvent
    {
        public Shape Shape { get; set; }
        public Chessboard SourceChessboard { get; set; }

        public ShapeCreatedEvent(Shape shape, Chessboard sourceChessboard = null)
        {
            Shape = shape;
            SourceChessboard = sourceChessboard;
        }
    }

    /// <summary>
    /// 形状放置事件
    /// </summary>
    public class ShapePlacedEvent : IEvent
    {
        public Shape Shape { get; set; }
        public Chessboard TargetChessboard { get; set; }
        public Vector2Int Position { get; set; }

        public ShapePlacedEvent(Shape shape, Chessboard targetChessboard, Vector2Int position)
        {
            Shape = shape;
            TargetChessboard = targetChessboard;
            Position = position;
        }
    }

    /// <summary>
    /// 形状移除事件
    /// </summary>
    public class ShapeRemovedEvent : IEvent
    {
        public Shape Shape { get; set; }
        public Chessboard SourceChessboard { get; set; }

        public ShapeRemovedEvent(Shape shape, Chessboard sourceChessboard)
        {
            Shape = shape;
            SourceChessboard = sourceChessboard;
        }
    }

    /// <summary>
    /// 方块销毁事件
    /// </summary>
    public class BlockDestroyedEvent : IEvent
    {
        public Block Block { get; set; }
        public Chessboard Chessboard { get; set; }
        public Vector2Int Position { get; set; }

        public BlockDestroyedEvent(Block block, Chessboard chessboard, Vector2Int position)
        {
            Block = block;
            Chessboard = chessboard;
            Position = position;
        }
    }

    /// <summary>
    /// 顺序消除动画到达某个方块、即将移除其视觉时发布。
    /// 机制运行时可在此刻接管快照（例如收集飞行动画）。
    /// </summary>
    public class BlockClearVisualReachedEvent : IEvent
    {
        public Block Block { get; }
        public Chessboard Chessboard { get; }
        public Vector2Int Position { get; }
        public bool SnapshotClaimed { get; set; }

        public BlockClearVisualReachedEvent(Block block, Chessboard chessboard, Vector2Int position)
        {
            Block = block;
            Chessboard = chessboard;
            Position = position;
        }
    }

    /// <summary>
    /// 匹配发现事件
    /// </summary>
    public class MatchFoundEvent : IEvent
    {
        public MatchResult Match { get; set; }
        public Chessboard Chessboard { get; set; }

        public MatchFoundEvent(MatchResult match, Chessboard chessboard)
        {
            Match = match;
            Chessboard = chessboard;
        }
    }

    /// <summary>
    /// 通用消除完成事件 - 任何规则触发消除时都会发布一次
    /// 与 LinesClearedEvent 不同，这个事件不区分消除类型（行列/区块等）
    /// </summary>
    public class MatchClearedEvent : IEvent
    {
        /// <summary>
        /// 匹配数量（消除的行/列/区块数）
        /// </summary>
        public int MatchCount { get; set; }
        
        /// <summary>
        /// 消除的方块总数
        /// </summary>
        public int TotalBlocksCleared { get; set; }
        
        /// <summary>
        /// 消除获得的总分数
        /// </summary>
        public int TotalScore { get; set; }
        
        /// <summary>
        /// 关联的棋盘
        /// </summary>
        public Chessboard Chessboard { get; set; }
        
        /// <summary>
        /// 所有被消除的位置
        /// </summary>
        public List<Vector2Int> ClearedPositions { get; set; }

        /// <summary>
        /// 触发消除的源形状所包含的主要方块类型（用于判断特效类型）
        /// </summary>
        public string SourceShapeMainBlockTypeId { get; set; }

        public MatchClearedEvent(int matchCount, int totalBlocksCleared, int totalScore, 
            Chessboard chessboard, List<Vector2Int> clearedPositions = null, string sourceShapeMainBlockTypeId = null)
        {
            MatchCount = matchCount;
            TotalBlocksCleared = totalBlocksCleared;
            TotalScore = totalScore;
            Chessboard = chessboard;
            ClearedPositions = clearedPositions ?? new List<Vector2Int>();
            SourceShapeMainBlockTypeId = sourceShapeMainBlockTypeId;
        }
    }

    /// <summary>
    /// 消除完成事件
    /// </summary>
    public class LinesClearedEvent : IEvent
    {
        public int LineCount { get; set; }
        public int TotalBlocksCleared { get; set; }
        public int TotalScore { get; set; }
        public Chessboard Chessboard { get; set; }
        
        /// <summary>
        /// 被消除的行索引列表
        /// </summary>
        public List<int> ClearedRows { get; set; }
        
        /// <summary>
        /// 被消除的列索引列表
        /// </summary>
        public List<int> ClearedColumns { get; set; }

        /// <summary>
        /// 本次消除的放置位置（用于顺序消除波次与机制动画对齐）。
        /// </summary>
        public Vector2Int PlacedPosition { get; set; }
        public bool HasPlacedPosition { get; set; }

        /// <summary>
        /// 本次消除的所有位置。
        /// </summary>
        public List<Vector2Int> ClearedPositions { get; set; }
        
        /// <summary>
        /// 触发消除的源形状所包含的主要方块类型（用于判断特效类型）
        /// </summary>
        public string SourceShapeMainBlockTypeId { get; set; }

        public LinesClearedEvent(int lineCount, int totalBlocksCleared, int totalScore, Chessboard chessboard)
        {
            LineCount = lineCount;
            TotalBlocksCleared = totalBlocksCleared;
            TotalScore = totalScore;
            Chessboard = chessboard;
            ClearedRows = new List<int>();
            ClearedColumns = new List<int>();
            PlacedPosition = Vector2Int.zero;
            HasPlacedPosition = false;
            ClearedPositions = new List<Vector2Int>();
        }
        
        public LinesClearedEvent(int lineCount, int totalBlocksCleared, int totalScore, Chessboard chessboard, 
            List<int> clearedRows, List<int> clearedColumns, string sourceShapeMainBlockTypeId = null)
        {
            LineCount = lineCount;
            TotalBlocksCleared = totalBlocksCleared;
            TotalScore = totalScore;
            Chessboard = chessboard;
            ClearedRows = clearedRows ?? new List<int>();
            ClearedColumns = clearedColumns ?? new List<int>();
            SourceShapeMainBlockTypeId = sourceShapeMainBlockTypeId;
            PlacedPosition = Vector2Int.zero;
            HasPlacedPosition = false;
            ClearedPositions = new List<Vector2Int>();
        }

        public LinesClearedEvent(int lineCount, int totalBlocksCleared, int totalScore, Chessboard chessboard,
            List<int> clearedRows, List<int> clearedColumns, Vector2Int placedPosition, bool hasPlacedPosition,
            List<Vector2Int> clearedPositions = null, string sourceShapeMainBlockTypeId = null)
        {
            LineCount = lineCount;
            TotalBlocksCleared = totalBlocksCleared;
            TotalScore = totalScore;
            Chessboard = chessboard;
            ClearedRows = clearedRows ?? new List<int>();
            ClearedColumns = clearedColumns ?? new List<int>();
            PlacedPosition = placedPosition;
            HasPlacedPosition = hasPlacedPosition;
            ClearedPositions = clearedPositions ?? new List<Vector2Int>();
            SourceShapeMainBlockTypeId = sourceShapeMainBlockTypeId;
        }
    }

    /// <summary>
    /// 连击事件
    /// 当达到连击条件时发布，用于触发连击艺术字和连击音效
    /// </summary>
    public class ComboEvent : IEvent
    {
        /// <summary>
        /// 连击数
        /// </summary>
        public int ComboCount { get; set; }
        
        /// <summary>
        /// 本次连击获得的分数
        /// </summary>
        public int Score { get; set; }
        
        /// <summary>
        /// 连击发生的位置（用于显示特效）
        /// </summary>
        public Vector3 Position { get; set; }
        
        /// <summary>
        /// 关联的棋盘
        /// </summary>
        public Chessboard Chessboard { get; set; }

        public ComboEvent(int comboCount, int score, Vector3 position, Chessboard chessboard = null)
        {
            ComboCount = comboCount;
            Score = score;
            Position = position;
            Chessboard = chessboard;
        }
    }

    /// <summary>
    /// 步数改变事件
    /// </summary>
    public class StepCountChangedEvent : IEvent
    {
        public int CurrentSteps { get; set; }
        public int MaxSteps { get; set; }

        public StepCountChangedEvent(int currentSteps, int maxSteps)
        {
            CurrentSteps = currentSteps;
            MaxSteps = maxSteps;
        }
    }

    /// <summary>
    /// 游戏状态改变事件
    /// </summary>
    public class GameStateChangedEvent : IEvent
    {
        public GameState NewState { get; set; }
        public GameState OldState { get; set; }

        public GameStateChangedEvent(GameState newState, GameState oldState)
        {
            NewState = newState;
            OldState = oldState;
        }
    }

    /// <summary>
    /// 游戏失败事件
    /// </summary>
    public class GameOverEvent : IEvent
    {
        public GameOverReason Reason { get; set; }
        public int FinalScore { get; set; }
        public int TotalBlocksPlaced { get; set; }
        public bool IsPlayableAutoEnd { get; set; }

        public GameOverEvent(GameOverReason reason, int finalScore = 0, int totalBlocksPlaced = 0, bool isPlayableAutoEnd = false)
        {
            Reason = reason;
            FinalScore = finalScore;
            TotalBlocksPlaced = totalBlocksPlaced;
            IsPlayableAutoEnd = isPlayableAutoEnd;
        }
    }

    /// <summary>
    /// 游戏胜利事件
    /// </summary>
    public class GameWinEvent : IEvent
    {
        public int FinalScore { get; set; }
        public int TotalBlocksPlaced { get; set; }

        public GameWinEvent(int finalScore = 0, int totalBlocksPlaced = 0)
        {
            FinalScore = finalScore;
            TotalBlocksPlaced = totalBlocksPlaced;
        }
    }
    
    /// <summary>
    /// 棋盘全消除事件（当棋盘从有方块变为完全空时触发）
    /// </summary>
    public class GridClearedEvent : IEvent
    {
        public Chessboard Chessboard { get; set; }
        public int ChessboardIndex { get; set; }

        public GridClearedEvent(Chessboard chessboard, int chessboardIndex)
        {
            Chessboard = chessboard;
            ChessboardIndex = chessboardIndex;
        }
    }
    
    /// <summary>
    /// 形状槽填充事件（当形状槽为空时自动填充新形状）
    /// </summary>
    public class ShapeSlotRefilledEvent : IEvent
    {
        public Chessboard Chessboard { get; set; }
        public int ChessboardIndex { get; set; }
        public Shape NewShape { get; set; }

        public ShapeSlotRefilledEvent(Chessboard chessboard, int chessboardIndex, Shape newShape)
        {
            Chessboard = chessboard;
            ChessboardIndex = chessboardIndex;
            NewShape = newShape;
        }
    }
    
    /// <summary>
    /// 布局切换事件（当槽位全消后切换到下一个布局时触发）
    /// </summary>
    public class LayoutChangedEvent : IEvent
    {
        public Chessboard Chessboard { get; set; }
        public int ChessboardIndex { get; set; }
        public string SlotId { get; set; }
        public int NewLayoutIndex { get; set; }
        public Configs.GridConfigEntry NewGridEntry { get; set; }

        public LayoutChangedEvent(Chessboard chessboard, int chessboardIndex, string slotId, int newLayoutIndex, Configs.GridConfigEntry newGridEntry)
        {
            Chessboard = chessboard;
            ChessboardIndex = chessboardIndex;
            SlotId = slotId;
            NewLayoutIndex = newLayoutIndex;
            NewGridEntry = newGridEntry;
        }
    }
    
    /// <summary>
    /// 布局切换前事件（在布局切换前触发，让视图先更新显示消除效果）
    /// </summary>
    public class BeforeLayoutChangeEvent : IEvent
    {
        public Chessboard Chessboard { get; set; }
        public int ChessboardIndex { get; set; }

        public BeforeLayoutChangeEvent(Chessboard chessboard, int chessboardIndex)
        {
            Chessboard = chessboard;
            ChessboardIndex = chessboardIndex;
        }
    }
    
    /// <summary>
    /// 形状被选择拖动事件（当方块被选择并开始拖动时触发）
    /// </summary>
    public class ShapePickedUpEvent : IEvent
    {
        /// <summary>
        /// 被拾取的形状
        /// </summary>
        public Shape Shape { get; set; }
        
        /// <summary>
        /// 来源棋盘（如果是从棋盘拖出）
        /// </summary>
        public Chessboard SourceChessboard { get; set; }
        
        /// <summary>
        /// 拾取位置（世界坐标）
        /// </summary>
        public Vector3 WorldPosition { get; set; }
        
        /// <summary>
        /// 是否从棋盘拖出
        /// </summary>
        public bool IsFromBoard { get; set; }

        public ShapePickedUpEvent(Shape shape, Vector3 worldPosition, Chessboard sourceChessboard = null, bool isFromBoard = false)
        {
            Shape = shape;
            WorldPosition = worldPosition;
            SourceChessboard = sourceChessboard;
            IsFromBoard = isFromBoard;
        }
    }

    /// <summary>
    /// 行列消除预览事件（拖动形状时检测到可消除的行列）
    /// </summary>
    public class LineClearPreviewEvent : IEvent
    {
        /// <summary>
        /// 可消除的行索引列表
        /// </summary>
        public List<int> PreviewRows { get; set; }
        
        /// <summary>
        /// 可消除的列索引列表
        /// </summary>
        public List<int> PreviewColumns { get; set; }
        
        /// <summary>
        /// 关联的棋盘
        /// </summary>
        public Chessboard Chessboard { get; set; }
        
        /// <summary>
        /// 触发预览的来源形状
        /// </summary>
        public Shape SourceShape { get; set; }
        
        /// <summary>
        /// 是否有可消除的行列
        /// </summary>
        public bool HasPreview => (PreviewRows != null && PreviewRows.Count > 0) || 
                                   (PreviewColumns != null && PreviewColumns.Count > 0);

        public LineClearPreviewEvent(List<int> previewRows, List<int> previewColumns, Chessboard chessboard, Shape sourceShape = null)
        {
            PreviewRows = previewRows ?? new List<int>();
            PreviewColumns = previewColumns ?? new List<int>();
            Chessboard = chessboard;
            SourceShape = sourceShape;
        }
    }

    /// <summary>
    /// 布局方向切换事件
    /// 当屏幕方向变化导致布局切换时触发
    /// </summary>
    public class LayoutOrientationChangedEvent : IEvent
    {
        /// <summary>
        /// 新的屏幕方向
        /// </summary>
        public ScreenOrientationType NewOrientation { get; set; }
        
        /// <summary>
        /// 旧的屏幕方向
        /// </summary>
        public ScreenOrientationType OldOrientation { get; set; }
        
        /// <summary>
        /// 关联的关卡配置
        /// </summary>
        public Configs.LevelConfig LevelConfig { get; set; }

        public LayoutOrientationChangedEvent(
            ScreenOrientationType newOrientation,
            ScreenOrientationType oldOrientation,
            Configs.LevelConfig levelConfig)
        {
            NewOrientation = newOrientation;
            OldOrientation = oldOrientation;
            LevelConfig = levelConfig;
        }
    }

    /// <summary>
    /// 收集进度变化事件
    /// 当收集型方块被消除时发布
    /// </summary>
    public class CollectionProgressChangedEvent : IEvent
    {
        /// <summary>
        /// 方块类型ID
        /// </summary>
        public string BlockTypeId { get; set; }
        
        /// <summary>
        /// 当前收集数量
        /// </summary>
        public int CurrentCount { get; set; }
        
        /// <summary>
        /// 目标收集数量
        /// </summary>
        public int RequiredCount { get; set; }
        
        /// <summary>
        /// 该目标是否已完成
        /// </summary>
        public bool IsGoalCompleted { get; set; }
        
        /// <summary>
        /// 所有目标是否都已完成
        /// </summary>
        public bool IsAllGoalsCompleted { get; set; }
    }

    /// <summary>
    /// 形状拖动预览事件（拖动形状时实时发布，用于预览消除效果）
    /// </summary>
    public class ShapeDragPreviewEvent : IEvent
    {
        /// <summary>
        /// 被拖动的形状
        /// </summary>
        public Shape Shape { get; set; }
        
        /// <summary>
        /// 目标棋盘
        /// </summary>
        public Chessboard Chessboard { get; set; }
        
        /// <summary>
        /// 预览放置的网格位置
        /// </summary>
        public Vector2Int GridPosition { get; set; }
        
        /// <summary>
        /// 是否是有效的放置位置
        /// </summary>
        public bool IsValidPlacement { get; set; }
        
        /// <summary>
        /// 当前拖动的 ShapeView
        /// </summary>
        public Views.ShapeView ShapeView { get; set; }

        public ShapeDragPreviewEvent(Shape shape, Chessboard chessboard, Vector2Int gridPosition, bool isValidPlacement, Views.ShapeView shapeView = null)
        {
            Shape = shape;
            Chessboard = chessboard;
            GridPosition = gridPosition;
            IsValidPlacement = isValidPlacement;
            ShapeView = shapeView;
        }
    }

    /// <summary>
    /// 形状放置取消事件（当形状拖动被取消时发布）
    /// </summary>
    public class ShapeDropCancelledEvent : IEvent
    {
        /// <summary>
        /// 被取消的形状
        /// </summary>
        public Shape Shape { get; set; }
        
        /// <summary>
        /// 取消原因
        /// </summary>
        public string Reason { get; set; }

        public ShapeDropCancelledEvent(Shape shape, string reason = null)
        {
            Shape = shape;
            Reason = reason;
        }
    }

    /// <summary>
    /// 游戏状态枚举
    /// </summary>
    public enum GameState
    {
        Playing,
        Paused,
        GameOver,
        Win
    }

    /// <summary>
    /// 游戏结束原因
    /// </summary>
    public enum GameOverReason
    {
        NoValidMoves,      // 没有可用的移动（所有形状都无法放置）
        OutOfTime,         // 时间耗尽（预留）
        OutOfSteps,        // 步数耗尽
        ManualQuit         // 手动退出
    }
}
