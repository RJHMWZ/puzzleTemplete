using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	[Serializable]
	public class LineClearArtEntry
	{
		[Tooltip("艺术字预制体")]
		public GameObject Prefab;

		[Tooltip("颜色随机模式（兼容旧版列表配置）")]
		public bool RandomColorMode = false;

		[Tooltip("艺术字预制体列表（勾选随机模式后生效）")]
		public List<GameObject> Prefabs = new List<GameObject>();

		[Tooltip("按客户端颜色调色板索引对应的艺术字预制体")]
		public GameObject[] ColorPrefabs;

		[Tooltip("播放的音效")]
		public AudioClip AudioClip;

		[Tooltip("音效音量")]
		[Range(0f, 1f)]
		public float Volume = 1f;

		[Tooltip("显示持续时间")]
		public float Duration = 1.5f;

		[Tooltip("艺术字整体缩放倍率（仅影响该条目，默认 1）")]
		[Min(0.01f)]
		public float ScaleMultiplier = 1f;

		public GameObject GetPrefab(int colorIndex = -1)
		{
			if (colorIndex >= 0 && ColorPrefabs != null && colorIndex < ColorPrefabs.Length && ColorPrefabs[colorIndex] != null)
			{
				return ColorPrefabs[colorIndex];
			}
			if (RandomColorMode && Prefabs != null && Prefabs.Count > 0)
			{
				int index = UnityEngine.Random.Range(0, Prefabs.Count);
				return Prefabs[index];
			}
			if (Prefab != null)
			{
				return Prefab;
			}
			if (Prefabs != null && Prefabs.Count > 0)
			{
				return Prefabs[0];
			}
			if (ColorPrefabs != null && ColorPrefabs.Length != 0)
			{
				for (int i = 0; i < ColorPrefabs.Length; i++)
				{
					if (ColorPrefabs[i] != null)
					{
						return ColorPrefabs[i];
					}
				}
			}
			return null;
		}
	}
}
