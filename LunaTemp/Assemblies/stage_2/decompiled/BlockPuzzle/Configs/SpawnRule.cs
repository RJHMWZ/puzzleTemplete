using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class SpawnRule
	{
		[Tooltip("引用的形状变体ID")]
		public string VariantId;

		[Tooltip("随机权重（越大越容易被选中，仅对随机池有效）")]
		public int Weight = 1;
	}
}
