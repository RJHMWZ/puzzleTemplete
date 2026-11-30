using UnityEngine;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// ViewPoolManager - 视图对象池管理器
    /// 集中管理所有视图相关的对象池
    /// </summary>
    public class ViewPoolManager : MonoBehaviour
    {
        [Header("对象池设置")]
        [SerializeField] private int cellViewPrewarmCount = 100;
        [SerializeField] private int blockViewPrewarmCount = 50;
        [SerializeField] private int cellViewMaxCapacity = 500;
        [SerializeField] private int blockViewMaxCapacity = 200;
        
        [Header("预制体")]
        [SerializeField] private CellView cellViewPrefab;
        
        // 对象池实例
        private CellViewPool cellViewPool;
        private BlockViewPool blockViewPool;
        
        // 单例
        private static ViewPoolManager instance;
        public static ViewPoolManager Instance => instance;
        
        /// <summary>
        /// CellView对象池
        /// </summary>
        public CellViewPool CellViewPool => cellViewPool;
        
        /// <summary>
        /// BlockView对象池
        /// </summary>
        public BlockViewPool BlockViewPool => blockViewPool;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            instance = this;
            InitializePools();
        }
        
        /// <summary>
        /// 初始化所有对象池
        /// </summary>
        private void InitializePools()
        {
            // 创建CellView对象池
            cellViewPool = new CellViewPool(cellViewPrefab, transform, cellViewMaxCapacity);
            
            // 创建BlockView对象池
            blockViewPool = new BlockViewPool(transform, blockViewMaxCapacity);
            
            // 预热对象池
            PrewarmPools();
        }
        
        /// <summary>
        /// 预热所有对象池
        /// </summary>
        public void PrewarmPools()
        {
            if (cellViewPool != null && cellViewPrewarmCount > 0)
            {
                cellViewPool.Prewarm(cellViewPrewarmCount);
            }
            
            if (blockViewPool != null && blockViewPrewarmCount > 0)
            {
                blockViewPool.Prewarm(blockViewPrewarmCount);
            }
        }
        
        /// <summary>
        /// 清空所有对象池
        /// </summary>
        public void ClearAllPools()
        {
            cellViewPool?.Clear();
            blockViewPool?.Clear();
        }
        
        /// <summary>
        /// 获取对象池状态信息
        /// </summary>
        public string GetPoolStatus()
        {
            int cellAvailable = cellViewPool?.AvailableCount ?? 0;
            int blockAvailable = blockViewPool?.AvailableCount ?? 0;
            
            return $"CellViewPool: {cellAvailable} available, BlockViewPool: {blockAvailable} available";
        }
        
        private void OnDestroy()
        {
            cellViewPool?.Dispose();
            blockViewPool?.Dispose();
            
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
