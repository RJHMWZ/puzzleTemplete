using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// CellViewPool - CellView对象池
    /// 用于优化格子视图的创建和销毁
    /// </summary>
    public class CellViewPool
    {
        private readonly Stack<CellView> pool = new Stack<CellView>();
        private readonly CellView prefab;
        private readonly Transform poolContainer;
        private readonly int maxCapacity;
        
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
        /// 创建CellView对象池
        /// </summary>
        /// <param name="prefab">CellView预制体（可为null，将创建默认对象）</param>
        /// <param name="parent">对象池容器的父对象</param>
        /// <param name="maxCapacity">最大容量（0表示无限制）</param>
        public CellViewPool(CellView prefab = null, Transform parent = null, int maxCapacity = 0)
        {
            this.prefab = prefab;
            this.maxCapacity = maxCapacity;
            totalCreated = 0;
            totalReturned = 0;
            
            // 创建对象池容器
            GameObject container = new GameObject("CellViewPool");
            if (parent != null)
            {
                container.transform.SetParent(parent);
            }
            container.SetActive(false);
            poolContainer = container.transform;
        }
        
        /// <summary>
        /// 从对象池获取CellView
        /// </summary>
        public CellView Get()
        {
            CellView cellView;
            
            if (pool.Count > 0)
            {
                cellView = pool.Pop();
                // 确保从池中取出的对象状态正确
                if (cellView == null || cellView.gameObject == null)
                {
                    // 对象已被销毁，创建新的
                    cellView = CreateNewCellView();
                }
            }
            else
            {
                cellView = CreateNewCellView();
            }
            
            // Unity may return a null instance when a stripped WebGL prefab
            // reference cannot be instantiated.  Let GridView fall back to a
            // runtime CellView instead of throwing during the first board
            // creation and leaving 1014 with no visible views.
            if (cellView == null)
            {
                return null;
            }

            cellView.gameObject.SetActive(true);
            return cellView;
        }
        
        /// <summary>
        /// 将CellView返回对象池
        /// </summary>
        public void Return(CellView cellView)
        {
            if (cellView == null || cellView.gameObject == null)
            {
                return;
            }
            
            // 检查是否达到最大容量
            if (maxCapacity > 0 && pool.Count >= maxCapacity)
            {
                UnityEngine.Object.Destroy(cellView.gameObject);
                return;
            }
            
            // 检查重复返回
            if (pool.Contains(cellView))
            {
                Debug.LogWarning("CellViewPool: Attempting to return object that's already in pool.");
                return;
            }
            
            totalReturned++;
            
            // 重置状态
            cellView.Reset();
            cellView.gameObject.SetActive(false);
            cellView.transform.SetParent(poolContainer);
            
            pool.Push(cellView);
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
                CellView cellView = CreateNewCellView();
                cellView.gameObject.SetActive(false);
                cellView.transform.SetParent(poolContainer);
                pool.Push(cellView);
            }
        }
        
        /// <summary>
        /// 清空对象池
        /// </summary>
        public void Clear()
        {
            while (pool.Count > 0)
            {
                CellView cellView = pool.Pop();
                if (cellView != null)
                {
                    UnityEngine.Object.Destroy(cellView.gameObject);
                }
            }
        }
        
        /// <summary>
        /// 创建新的CellView
        /// </summary>
        private CellView CreateNewCellView()
        {
            totalCreated++;
            
            if (prefab != null)
            {
                return UnityEngine.Object.Instantiate(prefab);
            }
            
            // 创建默认CellView
            GameObject cellObj = new GameObject("CellView");
            return cellObj.AddComponent<CellView>();
        }
        
        /// <summary>
        /// 输出调试信息
        /// </summary>
        public void LogDebugInfo()
        {
            Debug.Log($"[CellViewPool] Created: {totalCreated}, Returned: {totalReturned}, Available: {pool.Count}, Leaked: {totalCreated - totalReturned - pool.Count}");
        }
        
        /// <summary>
        /// 销毁对象池
        /// </summary>
        public void Dispose()
        {
            Clear();
            if (poolContainer != null)
            {
                UnityEngine.Object.Destroy(poolContainer.gameObject);
            }
        }
    }
}
