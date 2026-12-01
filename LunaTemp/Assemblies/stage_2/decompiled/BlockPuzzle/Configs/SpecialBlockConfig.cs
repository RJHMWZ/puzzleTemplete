using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class SpecialBlockConfig
	{
		[Tooltip("特殊方块的类型ID")]
		public string BlockTypeId;

		[Tooltip("该类型特殊方块的数量")]
		public int Count = 1;

		[Tooltip("出现概率（0-1）")]
		[Range(0f, 1f)]
		public float Chance = 1f;

		[Tooltip("BlockGroup 飞出的四个普通方块颜色，0 为随机，1-7 对应关卡编辑器的颜色顺序")]
		public int[] BlockGroupVariants = new int[4];
	}
}
