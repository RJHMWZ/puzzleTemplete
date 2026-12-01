using System;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	[Serializable]
	public class BlockEffectMapping
	{
		public string BlockTypeId;

		public GameObject EffectPrefab;
	}
}
