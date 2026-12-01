using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Views;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class ParticleFeedbackPlayer : FeedbackPlayer
	{
		[Header("方块类型过滤")]
		[Tooltip("方块类型过滤（为空表示不过滤）")]
		[SerializeField]
		private List<string> blockTypeFilter = new List<string>();

		[Header("特效配置")]
		[SerializeField]
		private GameObject defaultEffectPrefab;

		[SerializeField]
		private List<BlockEffectMapping> blockEffects = new List<BlockEffectMapping>();

		[SerializeField]
		private Vector3 offset = Vector3.zero;

		[Header("缩放配置")]
		[SerializeField]
		private bool scaleWithCell = true;

		[SerializeField]
		private float baseScale = 1f;

		[SerializeField]
		private float baseCellSize = 50f;

		[Header("Luna/WebGL 性能优化")]
		[Tooltip("最大同时播放的特效数量（0=不限制）")]
		[SerializeField]
		private int maxConcurrentEffects = 15;

		[Tooltip("对象池预热数量")]
		[SerializeField]
		private int poolWarmupCount = 10;

		private Dictionary<int, Queue<GameObject>> effectPools = new Dictionary<int, Queue<GameObject>>();

		private Dictionary<int, int> instanceToPrefabMap = new Dictionary<int, int>();

		private int currentActiveEffects = 0;

		private Dictionary<float, WaitForSeconds> cachedWaits = new Dictionary<float, WaitForSeconds>();

		public override bool CanPlay(FeedbackContext context)
		{
			if (!base.CanPlay(context))
			{
				return false;
			}
			if (blockTypeFilter != null && blockTypeFilter.Count > 0 && !string.IsNullOrEmpty(context.BlockTypeId) && !blockTypeFilter.Contains(context.BlockTypeId))
			{
				return false;
			}
			return true;
		}

		public override void Play(FeedbackContext context)
		{
			if (maxConcurrentEffects <= 0 || currentActiveEffects < maxConcurrentEffects)
			{
				GameObject prefab = GetPrefabForBlockType(context.BlockTypeId);
				if (!(prefab == null))
				{
					Vector3 position = context.WorldPosition + offset;
					SpawnEffect(position, prefab, context);
				}
			}
		}

		private GameObject GetPrefabForBlockType(string blockTypeId)
		{
			if (!string.IsNullOrEmpty(blockTypeId) && blockEffects != null)
			{
				foreach (BlockEffectMapping mapping in blockEffects)
				{
					if (mapping?.BlockTypeId == blockTypeId && mapping.EffectPrefab != null)
					{
						return mapping.EffectPrefab;
					}
				}
			}
			return defaultEffectPrefab;
		}

		private void SpawnEffect(Vector3 position, GameObject prefab, FeedbackContext context)
		{
			GameObject effectObj = GetFromPool(prefab);
			if (effectObj == null)
			{
				return;
			}
			currentActiveEffects++;
			effectObj.transform.SetParent(base.transform, false);
			effectObj.transform.position = position;
			effectObj.transform.rotation = Quaternion.identity;
			effectObj.transform.localScale = Vector3.one * GetEffectScale(context);
			GameplaySortingOrders.ApplyToHierarchy(effectObj, 600);
			effectObj.SetActive(true);
			AnimatorEffectPlayer player = effectObj.GetComponent<AnimatorEffectPlayer>();
			if (player != null)
			{
				player.Play(delegate
				{
					currentActiveEffects--;
					ReturnToPool(effectObj);
				});
				return;
			}
			ParticleSystem[] particleSystems = effectObj.GetComponentsInChildren<ParticleSystem>(true);
			if (particleSystems.Length != 0)
			{
				float duration = 0.1f;
				foreach (ParticleSystem ps in particleSystems)
				{
					if (!(ps == null))
					{
						ps.Clear();
						ps.Play();
						duration = Mathf.Max(duration, ps.main.duration + ps.main.startLifetime.constantMax);
					}
				}
				StartCoroutine(ReturnToPoolDelayed(effectObj, duration));
			}
			else
			{
				currentActiveEffects--;
				ReturnToPool(effectObj);
			}
		}

		private float GetEffectScale(FeedbackContext context)
		{
			if (!scaleWithCell)
			{
				return baseScale;
			}
			float currentCellSize = baseCellSize;
			if (context.GridView != null)
			{
				currentCellSize = context.GridView.CellSize * 100f;
			}
			float baseCellSizeValue = ((baseCellSize > 0f) ? baseCellSize : 50f);
			return baseScale * (currentCellSize / baseCellSizeValue);
		}

		private IEnumerator ReturnToPoolDelayed(GameObject instance, float delay)
		{
			if (!cachedWaits.TryGetValue(delay, out var wait))
			{
				wait = new WaitForSeconds(delay);
				if (cachedWaits.Count < 10)
				{
					cachedWaits[delay] = wait;
				}
			}
			yield return wait;
			currentActiveEffects--;
			ReturnToPool(instance);
		}

		private GameObject GetFromPool(GameObject prefab)
		{
			if (prefab == null)
			{
				return null;
			}
			int prefabPoolKey = prefab.GetInstanceID();
			if (!effectPools.TryGetValue(prefabPoolKey, out var pool))
			{
				pool = new Queue<GameObject>();
				effectPools[prefabPoolKey] = pool;
			}
			if (pool.Count > 0)
			{
				GameObject obj = pool.Dequeue();
				if (obj != null)
				{
					instanceToPrefabMap[obj.GetInstanceID()] = prefabPoolKey;
					return obj;
				}
			}
			GameObject newObj = Object.Instantiate(prefab, base.transform);
			instanceToPrefabMap[newObj.GetInstanceID()] = prefabPoolKey;
			return newObj;
		}

		private void ReturnToPool(GameObject instance)
		{
			if (instance == null)
			{
				return;
			}
			int instanceId = instance.GetInstanceID();
			if (!instanceToPrefabMap.TryGetValue(instanceId, out var prefabPoolKey))
			{
				Object.Destroy(instance);
				return;
			}
			instance.SetActive(false);
			if (!effectPools.TryGetValue(prefabPoolKey, out var pool))
			{
				pool = new Queue<GameObject>();
				effectPools[prefabPoolKey] = pool;
			}
			pool.Enqueue(instance);
		}

		public void WarmupPool(GameObject prefab, int count)
		{
			if (!(prefab == null) && count > 0)
			{
				int prefabPoolKey = prefab.GetInstanceID();
				if (!effectPools.TryGetValue(prefabPoolKey, out var pool))
				{
					pool = new Queue<GameObject>();
					effectPools[prefabPoolKey] = pool;
				}
				for (int i = 0; i < count; i++)
				{
					GameObject instance = Object.Instantiate(prefab, base.transform);
					instance.SetActive(false);
					instanceToPrefabMap[instance.GetInstanceID()] = prefabPoolKey;
					pool.Enqueue(instance);
				}
			}
		}

		public void ClearAllPools()
		{
			foreach (KeyValuePair<int, Queue<GameObject>> kvp in effectPools)
			{
				while (kvp.Value.Count > 0)
				{
					GameObject obj = kvp.Value.Dequeue();
					if (obj != null)
					{
						Object.Destroy(obj);
					}
				}
			}
			effectPools.Clear();
			instanceToPrefabMap.Clear();
		}

		private void OnDestroy()
		{
			ClearAllPools();
		}
	}
}
