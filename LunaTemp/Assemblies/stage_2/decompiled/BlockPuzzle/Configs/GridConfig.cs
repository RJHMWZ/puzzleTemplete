using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "Grid", menuName = "BlockPuzzle/Grid")]
	public class GridConfig : ScriptableObject
	{
		[Header("尺寸")]
		public int Width = 10;

		public int Height = 10;

		[Header("布局")]
		public float CellSpacing = 2f;

		public float GridPadding = 10f;

		[Header("方块渲染")]
		[Tooltip("方块渲染目标像素尺寸。X/Y <= 0 时，会回退为当前格子像素尺寸 * BlockFillRatio")]
		public Vector2 BlockPixelSize = Vector2.zero;

		[Range(0f, 1.5f)]
		[Tooltip("未显式配置 BlockPixelSize 时，方块相对格子尺寸的填充比例")]
		public float BlockFillRatio = 0.9f;

		[Header("自适应缩放")]
		public bool AutoScale = true;

		public float MaxCellSize = 50f;

		public float MinCellSize = 20f;

		public Vector2 FitToArea = new Vector2(400f, 400f);

		[Header("交互")]
		public bool AllowPlaceShape = true;

		public bool AllowRemoveShape = false;

		[Tooltip("形状移除模式：ByOriginalShape=按原始形状移除，ByConnectedBlocks=按相连方块移除")]
		public ShapeRemoveMode RemoveMode = ShapeRemoveMode.ByOriginalShape;

		[Tooltip("点击棋盘任意位置即可拖动形状（适用于形状槽）")]
		public bool ClickAnywhereToPickup = false;

		[Header("自动填充")]
		[Tooltip("当Grid为空时，是否从形状池自动生成新形状")]
		public bool AutoRefillWhenEmpty = false;

		[Header("消除规则")]
		public ScriptableObject[] MatchRuleConfigs;

		public Vector2 GetResolvedBlockPixelSize(float cellPixelSize)
		{
			float fallbackSize = Mathf.Max(0f, cellPixelSize * BlockFillRatio);
			float width = ((BlockPixelSize.x > 0f) ? BlockPixelSize.x : fallbackSize);
			float height = ((BlockPixelSize.y > 0f) ? BlockPixelSize.y : fallbackSize);
			return new Vector2(width, height);
		}
	}
}
