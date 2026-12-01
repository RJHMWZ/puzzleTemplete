using System;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class UIElementLayout
	{
		[Tooltip("元素名称（仅用于显示）")]
		public string Name;

		[Tooltip("目标 Transform")]
		public Transform Target;

		[Tooltip("横屏布局")]
		public LayoutData Landscape = new LayoutData();

		[Tooltip("竖屏布局")]
		public LayoutData Portrait = new LayoutData();
	}
}
