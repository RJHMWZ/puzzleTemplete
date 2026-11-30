namespace BlockPuzzle.Infrastructure
{
    /// <summary>
    /// 通用对象池接口
    /// </summary>
    public interface IObjectPool<T> where T : class
    {
        /// <summary>
        /// 从池中获取对象
        /// </summary>
        T Get();

        /// <summary>
        /// 归还对象到池中
        /// </summary>
        void Return(T item);

        /// <summary>
        /// 池中可用对象数量
        /// </summary>
        int Count { get; }

        /// <summary>
        /// 清空池
        /// </summary>
        void Clear();
    }

    /// <summary>
    /// 可池化对象接口
    /// </summary>
    public interface IPoolable
    {
        /// <summary>
        /// 重置对象状态（归还池时调用）
        /// </summary>
        void OnReturnToPool();

        /// <summary>
        /// 从池中取出时调用
        /// </summary>
        void OnGetFromPool();
    }
}
