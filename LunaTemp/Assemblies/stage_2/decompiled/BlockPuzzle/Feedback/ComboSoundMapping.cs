using System;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	[Serializable]
	public class ComboSoundMapping
	{
		[Tooltip("最小连击数（包含）")]
		public int MinCombo;

		[Tooltip("最大连击数（包含，0表示无上限）")]
		public int MaxCombo;

		public AudioClip Clip;
	}
}
