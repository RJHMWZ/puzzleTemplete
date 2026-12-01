using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class ComboLightEffect
	{
		public int MinComboCount;

		[Tooltip("在范围内触发连击时显示的预制体")]
		[FormerlySerializedAs("LightPrefab")]
		public GameObject TriggerPrefab;

		[Tooltip("在触发范围内未触发消除特效时待机显示的预制体")]
		public GameObject IdlePrefab;

		public Vector2 Offset;

		public Vector3 Scale = Vector3.one;
	}
}
