using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// BlockViewPool - 方块视觉对象池
    /// 用于优化方块渲染器的创建和销毁
    /// </summary>
    public class BlockViewPool
    {
        private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        private readonly Transform poolContainer;
        private readonly int maxCapacity;
        private readonly Sprite defaultSprite;
        
        // 统计信息（用于调试内存问题）
        private int totalCreated;
        private int totalReturned;
        
        /// <summary>
        /// 获取当前可用对象数量
        /// </summary>
        public int AvailableCount => pool.Count;
        
        /// <summary>
        /// 获取总创建数量（调试用）
        /// </summary>
        public int TotalCreated => totalCreated;
        
        /// <summary>
        /// 获取总归还数量（调试用）
        /// </summary>
        public int TotalReturned => totalReturned;
        
        /// <summary>
        /// 创建BlockView对象池
        /// </summary>
        /// <param name="parent">对象池容器的父对象</param>
        /// <param name="maxCapacity">最大容量（0表示无限制）</param>
        public BlockViewPool(Transform parent = null, int maxCapacity = 0)
        {
            this.maxCapacity = maxCapacity;
            totalCreated = 0;
            totalReturned = 0;
            
            // 创建对象池容器
            GameObject container = new GameObject("BlockViewPool");
            if (parent != null)
            {
                container.transform.SetParent(parent);
            }
            container.SetActive(false);
            poolContainer = container.transform;
            
            // 使用共享的缓存精灵，避免重复创建Texture2D
            defaultSprite = SpriteUtils.GetSquareSprite();
        }
        
        /// <summary>
        /// 从对象池获取SpriteRenderer
        /// </summary>
        public SpriteRenderer Get()
        {
            SpriteRenderer renderer;
            
            if (pool.Count > 0)
            {
                renderer = pool.Pop();
                // 确保从池中取出的对象状态正确
                if (renderer == null || renderer.gameObject == null)
                {
                    // 对象已被销毁，创建新的
                    renderer = CreateNewBlockRenderer();
                }
            }
            else
            {
                renderer = CreateNewBlockRenderer();
            }
            
            renderer.gameObject.SetActive(true);
            renderer.enabled = true;
            return renderer;
        }
        
        /// <summary>
        /// 将SpriteRenderer返回对象池
        /// </summary>
        public void Return(SpriteRenderer renderer)
        {
            if (renderer == null || renderer.gameObject == null)
            {
                return;
            }
            
            // 检查是否达到最大容量
            if (maxCapacity > 0 && pool.Count >= maxCapacity)
            {
                Object.Destroy(renderer.gameObject);
                return;
            }
            
            // 检查重复返回（使用HashSet会更高效，但Stack.Contains对于小池子够用）
            if (pool.Contains(renderer))
            {
                Debug.LogWarning("BlockViewPool: Attempting to return object that's already in pool.");
                return;
            }
            
            totalReturned++;
            
            // 重置状态
            ResetRenderer(renderer);
            renderer.gameObject.SetActive(false);
            renderer.transform.SetParent(poolContainer);
            
            pool.Push(renderer);
        }
        
        /// <summary>
        /// 预热对象池
        /// </summary>
        public void Prewarm(int count)
        {
            if (count <= 0)
            {
                return;
            }
            
            int targetCount = count;
            if (maxCapacity > 0)
            {
                targetCount = Mathf.Min(count, maxCapacity);
            }
            
            for (int i = 0; i < targetCount; i++)
            {
                SpriteRenderer renderer = CreateNewBlockRenderer();
                renderer.gameObject.SetActive(false);
                renderer.transform.SetParent(poolContainer);
                pool.Push(renderer);
            }
        }
        
        /// <summary>
        /// 清空对象池
        /// </summary>
        public void Clear()
        {
            while (pool.Count > 0)
            {
                SpriteRenderer renderer = pool.Pop();
                if (renderer != null)
                {
                    Object.Destroy(renderer.gameObject);
                }
            }
        }
        
        /// <summary>
        /// 创建新的方块渲染器
        /// </summary>
        private SpriteRenderer CreateNewBlockRenderer()
        {
            totalCreated++;
            GameObject blockObj = new GameObject("BlockRenderer");
            SpriteRenderer renderer = blockObj.AddComponent<SpriteRenderer>();
            renderer.sprite = defaultSprite;
            return renderer;
        }
        
        /// <summary>
        /// 重置渲染器状态
        /// </summary>
        private void ResetRenderer(SpriteRenderer renderer)
        {
            renderer.sprite = defaultSprite;
            renderer.color = Color.white;
            renderer.transform.localScale = Vector3.one;
            renderer.transform.localPosition = Vector3.zero;
            renderer.transform.localRotation = Quaternion.identity;
            renderer.sortingOrder = GameplaySortingOrders.CellBackground;
            // Luna/WebGL 兼容性：确保材质状态也被重置
            renderer.material.color = Color.white;
        }
        
        /// <summary>
        /// 输出调试信息
        /// </summary>
        public void LogDebugInfo()
        {
            Debug.Log($"[BlockViewPool] Created: {totalCreated}, Returned: {totalReturned}, Available: {pool.Count}, Leaked: {totalCreated - totalReturned - pool.Count}");
        }
        
        /// <summary>
        /// 销毁对象池
        /// </summary>
        public void Dispose()
        {
            Clear();
            if (poolContainer != null)
            {
                Object.Destroy(poolContainer.gameObject);
            }
        }
    }
}
