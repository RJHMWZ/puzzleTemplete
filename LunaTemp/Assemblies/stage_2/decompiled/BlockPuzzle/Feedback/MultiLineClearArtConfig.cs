using System;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	[Serializable]
	public class MultiLineClearArtConfig
	{
		[Tooltip("最小消除行数")]
		public int MinLines = 2;

		[Tooltip("最大消除行数")]
		public int MaxLines = 2;

		[Tooltip("对应的艺术字配置")]
		public LineClearArtEntry ArtEntry;
	}
}
