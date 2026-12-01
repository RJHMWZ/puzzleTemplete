using System;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class GridConfigEntry
	{
		[Tooltip("棋盘槽位ID：标识这个棋盘属于哪个位置（如 A, B, Main 等）")]
		public string SlotId = "Main";

		[Tooltip("布局序号：同一SlotId内的切换顺序，0=初始，1=第1次全消后...")]
		public int LayoutIndex = 0;

		public GridConfig Config;

		public Vector2 ScreenPosition;

		public string GridName;

		[Header("背景设置")]
		[Tooltip("棋盘背景图（用于SpriteRenderer）")]
		public Sprite BackgroundSprite;

		[Tooltip("棋盘背景图片独立缩放（不影响棋盘本身大小，仅改变背景图）")]
		public Vector2 BoardImageScale = Vector2.one;

		[Header("初始方块布局")]
		public InitialBlockData[] InitialBlocks;

		[Header("格子状态")]
		public CellStateData[] CellStates;

		[Header("响应式布局")]
		[Tooltip("多方向布局数据，为空时使用ScreenPosition作为默认")]
		public OrientationLayoutData[] OrientationLayouts;

		public OrientationLayoutData GetLayoutForOrientation(ScreenOrientationType orientation)
		{
			if (OrientationLayouts != null)
			{
				OrientationLayoutData[] orientationLayouts = OrientationLayouts;
				foreach (OrientationLayoutData layout in orientationLayouts)
				{
					if (layout != null && layout.Orientation == orientation)
					{
						return layout;
					}
				}
			}
			return new OrientationLayoutData
			{
				Orientation = orientation,
				ScreenPosition = ScreenPosition,
				FitToArea = (Config?.FitToArea ?? new Vector2(400f, 400f)),
				ScaleFactor = 1f
			};
		}

		public bool HasLayoutForOrientation(ScreenOrientationType orientation)
		{
			if (OrientationLayouts == null)
			{
				return false;
			}
			OrientationLayoutData[] orientationLayouts = OrientationLayouts;
			foreach (OrientationLayoutData layout in orientationLayouts)
			{
				if (layout != null && layout.Orientation == orientation)
				{
					return true;
				}
			}
			return false;
		}
	}
}
