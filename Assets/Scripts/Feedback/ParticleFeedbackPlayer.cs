using System;
using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Views;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 方块类型到特效预制体的映射
    /// </summary>
    [Serializable]
    public class BlockEffectMapping
    {
        public string BlockTypeId;
        public GameObject EffectPrefab;
    }
    
    /// <summary>
    /// 粒子特效播放器 - 在事件位置生成粒子特效
    /// Luna/WebGL 优化：限制同时播放的特效数量
    /// </summary>
    public class ParticleFeedbackPlayer : FeedbackPlayer
    {
        [Header("方块类型过滤")]
        [Tooltip("方块类型过滤（为空表示不过滤）")]
        [SerializeField] private List<string> blockTypeFilter = new List<string>();
        
        [Header("特效配置")]
        [SerializeField] private GameObject defaultEffectPrefab;
        [SerializeField] private List<BlockEffectMapping> blockEffects = new List<BlockEffectMapping>();
        [SerializeField] private Vector3 offset = Vector3.zero;
        
        [Header("缩放配置")]
        [SerializeField] private bool scaleWithCell = true;
        [SerializeField] private float baseScale = 1f;
        [SerializeField] private float baseCellSize = 50f;
        
        [Header("Luna/WebGL 性能优化")]
        [Tooltip("最大同时播放的特效数量（0=不限制）")]
        [SerializeField] private int maxConcurrentEffects = 15;
        
        [Tooltip("对象池预热数量")]
        [SerializeField] private int poolWarmupCount = 10;
        
        // 对象池（使用 prefab 的 InstanceID 作为键，避免平台下引用键不稳定）
        private Dictionary<int, Queue<GameObject>> effectPools = new Dictionary<int, Queue<GameObject>>();

        // 实例 -> prefab 池键映射（避免回收时依赖外部 prefab 引用）
        private Dictionary<int, int> instanceToPrefabMap = new Dictionary<int, int>();
        
        // 当前活动特效计数
        private int currentActiveEffects = 0;
        
        // 缓存的协程等待对象
        private Dictionary<float, WaitForSeconds> cachedWaits = new Dictionary<float, WaitForSeconds>();
        
        public override bool CanPlay(FeedbackContext context)
        {
            if (!base.CanPlay(context)) return false;
            
            // 方块类型过滤
            if (blockTypeFilter != null && blockTypeFilter.Count > 0)
            {
                if (!string.IsNullOrEmpty(context.BlockTypeId))
                {
                    if (!blockTypeFilter.Contains(context.BlockTypeId)) return false;
                }
            }
            
            return true;
        }
        
        public override void Play(FeedbackContext context)
        {
            // Luna/WebGL 优化：限制同时播放的特效数量
            if (maxConcurrentEffects > 0 && currentActiveEffects >= maxConcurrentEffects)
            {
                return;
            }
            
            var prefab = GetPrefabForBlockType(context.BlockTypeId);
            if (prefab == null) return;
            
            Vector3 position = context.WorldPosition + offset;
            SpawnEffect(position, prefab, context);
        }
        
        private GameObject GetPrefabForBlockType(string blockTypeId)
        {
            if (!string.IsNullOrEmpty(blockTypeId) && blockEffects != null)
            {
                foreach (var mapping in blockEffects)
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
            var effectObj = GetFromPool(prefab);
            if (effectObj == null) return;
            
            currentActiveEffects++;
            
            // 修复预制体偏移：由于对象池在复用对象时，可能会受到父节点（Transform）在之前运行中被动画修改后的影响。
            // 因此我们需要确保特效被激活时，先将其挂载到正确的父节点，并重置 Local 属性或直接给定确切的 Position。
            effectObj.transform.SetParent(transform, false);
            effectObj.transform.position = position;
            effectObj.transform.rotation = Quaternion.identity;
            effectObj.transform.localScale = Vector3.one * GetEffectScale(context);
            // Apply the layer on every activation, including pooled instances.
            // Imported particle prefabs otherwise keep their authored order (often 0)
            // and disappear behind board blocks in Luna/WebGL.
            GameplaySortingOrders.ApplyToHierarchy(effectObj, GameplaySortingOrders.BoardEffect);
            
            effectObj.SetActive(true);
            
            var player = effectObj.GetComponent<AnimatorEffectPlayer>();
            if (player != null)
            {
                player.Play(() => {
                    currentActiveEffects--;
                    ReturnToPool(effectObj);
                });
            }
            else
            {
                // Imported effects commonly keep emitters below the prefab root.
                var particleSystems = effectObj.GetComponentsInChildren<ParticleSystem>(true);
                if (particleSystems.Length > 0)
                {
                    float duration = 0.1f;
                    for (int i = 0; i < particleSystems.Length; i++)
                    {
                        ParticleSystem ps = particleSystems[i];
                        if (ps == null) continue;
                        ps.Clear();
                        ps.Play();
                        duration = Mathf.Max(duration, ps.main.duration + ps.main.startLifetime.constantMax);
                    }

                    StartCoroutine(ReturnToPoolDelayed(effectObj, duration));
                }
                else
                {
                    currentActiveEffects--;
                    ReturnToPool(effectObj);
                }
            }
        }

        
        private float GetEffectScale(FeedbackContext context)
        {
            if (!scaleWithCell) return baseScale;
            
            float currentCellSize = baseCellSize; // 默认使用基准大小
            if (context.GridView != null)
            {
                // GridView.CellSize 是世界单位，需要转换为像素单位进行比较
                currentCellSize = context.GridView.CellSize * 100f;
            }
            
            float baseCellSizeValue = baseCellSize > 0 ? baseCellSize : 50f;
            return baseScale * (currentCellSize / baseCellSizeValue);
        }
        
        private System.Collections.IEnumerator ReturnToPoolDelayed(GameObject instance, float delay)
        {
            // 使用缓存的 WaitForSeconds 避免每次都创建新对象
            if (!cachedWaits.TryGetValue(delay, out var wait))
            {
                wait = new WaitForSeconds(delay);
                // 只缓存常用的延迟值
                if (cachedWaits.Count < 10)
                {
                    cachedWaits[delay] = wait;
                }
            }
            yield return wait;
            currentActiveEffects--;
            ReturnToPool(instance);
        }
        
        #region 对象池
        
        private GameObject GetFromPool(GameObject prefab)
        {
            if (prefab == null) return null;

            int prefabPoolKey = prefab.GetInstanceID();
            
            if (!effectPools.TryGetValue(prefabPoolKey, out var pool))
            {
                pool = new Queue<GameObject>();
                effectPools[prefabPoolKey] = pool;
            }
            
            if (pool.Count > 0)
            {
                var obj = pool.Dequeue();
                if (obj != null)
                {
                    instanceToPrefabMap[obj.GetInstanceID()] = prefabPoolKey;
                    return obj;
                }
            }

            var newObj = Instantiate(prefab, transform);
            instanceToPrefabMap[newObj.GetInstanceID()] = prefabPoolKey;
            return newObj;
        }
        
        private void ReturnToPool(GameObject instance)
        {
            if (instance == null) return;

            int instanceId = instance.GetInstanceID();
            if (!instanceToPrefabMap.TryGetValue(instanceId, out int prefabPoolKey))
            {
                // 无法确定来源池，直接销毁避免错误入池
                Destroy(instance);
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
            if (prefab == null || count <= 0) return;

            int prefabPoolKey = prefab.GetInstanceID();
            
            if (!effectPools.TryGetValue(prefabPoolKey, out var pool))
            {
                pool = new Queue<GameObject>();
                effectPools[prefabPoolKey] = pool;
            }
            
            for (int i = 0; i < count; i++)
            {
                var instance = Instantiate(prefab, transform);
                instance.SetActive(false);
                instanceToPrefabMap[instance.GetInstanceID()] = prefabPoolKey;
                pool.Enqueue(instance);
            }
        }
        
        public void ClearAllPools()
        {
            foreach (var kvp in effectPools)
            {
                while (kvp.Value.Count > 0)
                {
                    var obj = kvp.Value.Dequeue();
                    if (obj != null) Destroy(obj);
                }
            }
            effectPools.Clear();
            instanceToPrefabMap.Clear();
        }
        
        #endregion
        
        private void OnDestroy()
        {
            ClearAllPools();
        }
    }
}
