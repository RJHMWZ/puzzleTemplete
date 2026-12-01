using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class BlockTypeData
	{
		public string TypeId;

		public Color Color = Color.white;

		public Sprite Sprite;

		[Tooltip("背景精灵（可选）- 用于特殊方块，会显示在主精灵下方")]
		public Sprite BackgroundSprite;

		public bool HasBackground => BackgroundSprite != null;
	}
}
