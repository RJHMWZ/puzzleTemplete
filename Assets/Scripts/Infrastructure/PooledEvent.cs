using System.Collections.Generic;

namespace BlockPuzzle.Infrastructure
{
    /// <summary>
    /// 可池化事件基类
    /// 用于高频事件减少 GC 压力
    /// </summary>
    public abstract class PooledEvent<T> : IEvent where T : PooledEvent<T>, new()
    {
        private static readonly Stack<T> pool = new Stack<T>(16);
        private static readonly object poolLock = new object();
        private const int MAX_POOL_SIZE = 32;

        /// <summary>
        /// 从池中获取事件实例
        /// </summary>
        public static T Get()
        {
            lock (poolLock)
            {
                if (pool.Count > 0)
                {
                    return pool.Pop();
                }
            }
            return new T();
        }

        /// <summary>
        /// 归还事件到池中
        /// </summary>
        public void Return()
        {
            OnReturn();
            
            lock (poolLock)
            {
                if (pool.Count < MAX_POOL_SIZE)
                {
                    pool.Push((T)this);
                }
            }
        }

        /// <summary>
        /// 归还时重置状态
        /// </summary>
        protected virtual void OnReturn() { }
    }
}
