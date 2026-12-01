using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class ShapeVariant
	{
		[Tooltip("变体ID，如 L_Red, T_Rainbow")]
		public string VariantId;

		[Tooltip("显示名称")]
		public string DisplayName;

		[Tooltip("形状模板ID（来自ShapeLibrary）")]
		public string TemplateId;

		[Tooltip("颜色模式")]
		public ShapeColorMode ColorMode = ShapeColorMode.SingleColor;

		[Tooltip("方块类型ID（SingleColor模式使用）")]
		public string BlockTypeId;

		[Tooltip("随机颜色池（Random模式使用，为空则从所有颜色中随机）")]
		public string[] RandomColorPool;

		[Header("特殊方块设置")]
		[Tooltip("特殊方块配置列表（支持多种特殊方块）")]
		public SpecialBlockConfig[] SpecialBlocks;

		public bool HasSpecialBlocks => SpecialBlocks != null && SpecialBlocks.Length != 0;
	}
}
