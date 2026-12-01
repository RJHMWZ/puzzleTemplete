using System;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class LayoutData
	{
		[Tooltip("位置")]
		public Vector2 Position;

		[Tooltip("缩放")]
		public Vector3 Scale = Vector3.one;

		[Tooltip("旋转角度 (Z轴)")]
		public float Rotation = 0f;

		[Tooltip("是否激活")]
		public bool IsActive = true;

		[Header("RectTransform 专用")]
		[Tooltip("使用锚点位置")]
		public bool UseAnchoredPosition = false;

		[Tooltip("锚点位置")]
		public Vector2 AnchoredPosition;

		[Tooltip("尺寸增量")]
		public Vector2 SizeDelta;
	}
}
