using System;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	[Serializable]
	public class BlockSoundMapping
	{
		public string BlockTypeId;

		public AudioClip Clip;
	}
}
