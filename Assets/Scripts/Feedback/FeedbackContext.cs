using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 反馈上下文 - 包含事件相关的所有信息
    /// </summary>
    public class FeedbackContext
    {
        /// <summary>
        /// 事件类型
        /// </summary>
        public GameEventType EventType { get; set; }
        
        /// <summary>
        /// 事件发生的世界坐标
        /// </summary>
        public Vector3 WorldPosition { get; set; }
        
        /// <summary>
        /// 事件发生的网格坐标
        /// </summary>
        public Vector2Int GridPosition { get; set; }

        public Vector2Int PlacedPosition { get; set; }
        public bool HasPlacedPosition { get; set; }
        
        /// <summary>
        /// 相关的棋盘
        /// </summary>
        public Chessboard Chessboard { get; set; }
        
        /// <summary>
        /// 相关的 GridView
        /// </summary>
        public GridView GridView { get; set; }
        
        /// <summary>
        /// 连击数（用于 Combo 事件）
        /// </summary>
        public int ComboCount { get; set; }
        
        /// <summary>
        /// 方块类型 ID（用于 BlockDestroyed 事件）
        /// </summary>
        public string BlockTypeId { get; set; }
        
        /// <summary>
        /// 方块类型数据（用于 BlockDestroyed 事件）
        /// </summary>
        public BlockTypeData BlockType { get; set; }
        
        /// <summary>
        /// 相关的形状（用于 ShapePlaced 事件）
        /// </summary>
        public Shape Shape { get; set; }
        
        /// <summary>
        /// 消除的行（用于 LinesCleared 事件）
        /// </summary>
        public List<int> ClearedRows { get; set; }
        
        /// <summary>
        /// 消除的列（用于 LinesCleared 事件）
        /// </summary>
        public List<int> ClearedColumns { get; set; }
        
        /// <summary>
        /// 预览的行（用于 LineClearPreview 事件）
        /// </summary>
        public List<int> PreviewRows { get; set; }
        
        /// <summary>
        /// 预览的列（用于 LineClearPreview 事件）
        /// </summary>
        public List<int> PreviewColumns { get; set; }

        public string DraggingBlockTypeId { get; set; }
        public Sprite DraggingBlockSprite { get; set; }
        public Color DraggingBlockColor { get; set; }
        
        /// <summary>
        /// 是否从棋盘拖出（用于 ShapePickedUp 事件）
        /// </summary>
        public bool IsFromBoard { get; set; }
        
        /// <summary>
        /// 收集目标位置（用于 CollectionBlockDestroyed 事件）
        /// </summary>
        public Vector3 CollectionTargetPosition { get; set; }
        
        /// <summary>
        /// 是否是收集目标方块（用于 BlockDestroyed 事件）
        /// </summary>
        public bool IsCollectionTarget { get; set; }

        public Sprite CollectionFlySprite { get; set; }
        public GameObject CollectionFlySpinePrefab { get; set; }
        public string CollectionFlyAnimation { get; set; }
        public string CollectionLandAnimation { get; set; }
        public string CollectionFlyStartBoneName { get; set; }
        public Vector3? CollectionFlyWorldScale { get; set; }
        public Vector3? CollectionFlyStartAnchorPosition { get; set; }
        
        /// <summary>
        /// 是否是有效的放置位置（用于 ShapeDragPreview 事件）
        /// </summary>
        public bool IsValidPlacement { get; set; }
        
        /// <summary>
        /// 当前拖动的 ShapeView（用于 ShapeDragPreview 事件）
        /// </summary>
        public ShapeView DragShapeView { get; set; }
        
        /// <summary>
        /// 消除获得的分数（用于 LinesCleared 事件）
        /// </summary>
        public int ClearScore { get; set; }
        
        /// <summary>
        /// 消除的方块数量（用于 LinesCleared 和 MatchCleared 事件）
        /// </summary>
        public int ClearedBlockCount { get; set; }
        
        /// <summary>
        /// 消除的位置列表（用于 MatchCleared 事件）
        /// </summary>
        public List<Vector2Int> ClearedPositions { get; set; }
        
        /// <summary>
        /// 匹配数量（用于 MatchCleared 事件）
        /// </summary>
        public int MatchCount { get; set; }

        public bool IsComboClear { get; set; }
        public int ComboScore { get; set; }

        /// <summary>
        /// 触发此次消除的源形状拖拽来源所包含的主要方块类型（用于判断特效类型）
        /// </summary>
        public string SourceShapeMainBlockTypeId { get; set; }
    }
}
