using System;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class OrientationLayoutData
	{
		[Tooltip("布局适用的屏幕方向")]
		public ScreenOrientationType Orientation;

		[Tooltip("棋盘在该布局下的屏幕位置")]
		public Vector2 ScreenPosition;

		[Tooltip("棋盘在该布局下的自适应区域")]
		public Vector2 FitToArea = new Vector2(400f, 400f);

		[Tooltip("全局缩放因子")]
		public float ScaleFactor = 1f;
	}
}
