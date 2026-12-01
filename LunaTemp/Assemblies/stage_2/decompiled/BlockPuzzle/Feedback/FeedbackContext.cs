using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class FeedbackContext
	{
		public GameEventType EventType { get; set; }

		public Vector3 WorldPosition { get; set; }

		public Vector2Int GridPosition { get; set; }

		public Vector2Int PlacedPosition { get; set; }

		public bool HasPlacedPosition { get; set; }

		public Chessboard Chessboard { get; set; }

		public GridView GridView { get; set; }

		public int ComboCount { get; set; }

		public string BlockTypeId { get; set; }

		public BlockTypeData BlockType { get; set; }

		public Shape Shape { get; set; }

		public List<int> ClearedRows { get; set; }

		public List<int> ClearedColumns { get; set; }

		public List<int> PreviewRows { get; set; }

		public List<int> PreviewColumns { get; set; }

		public string DraggingBlockTypeId { get; set; }

		public Sprite DraggingBlockSprite { get; set; }

		public Color DraggingBlockColor { get; set; }

		public bool IsFromBoard { get; set; }

		public Vector3 CollectionTargetPosition { get; set; }

		public bool IsCollectionTarget { get; set; }

		public Sprite CollectionFlySprite { get; set; }

		public GameObject CollectionFlySpinePrefab { get; set; }

		public string CollectionFlyAnimation { get; set; }

		public string CollectionLandAnimation { get; set; }

		public string CollectionFlyStartBoneName { get; set; }

		public Vector3? CollectionFlyWorldScale { get; set; }

		public Vector3? CollectionFlyStartAnchorPosition { get; set; }

		public bool IsValidPlacement { get; set; }

		public ShapeView DragShapeView { get; set; }

		public int ClearScore { get; set; }

		public int ClearedBlockCount { get; set; }

		public List<Vector2Int> ClearedPositions { get; set; }

		public int MatchCount { get; set; }

		public bool IsComboClear { get; set; }

		public int ComboScore { get; set; }

		public string SourceShapeMainBlockTypeId { get; set; }
	}
}
