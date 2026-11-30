using System;
using System.Collections.Generic;

namespace BlockPuzzle.Infrastructure
{
    /// <summary>
    /// 通用对象池实现
    /// </summary>
    public class GenericObjectPool<T> : IObjectPool<T> where T : class, new()
    {
        private readonly Stack<T> pool;
        private readonly int maxSize;
        private readonly Action<T> onGet;
        private readonly Action<T> onReturn;

        public int Count => pool.Count;

        public GenericObjectPool(int initialSize = 16, int maxSize = 64, Action<T> onGet = null, Action<T> onReturn = null)
        {
            this.maxSize = maxSize;
            this.onGet = onGet;
            this.onReturn = onReturn;
            this.pool = new Stack<T>(initialSize);

            // 预热池
            for (int i = 0; i < initialSize; i++)
            {
                pool.Push(new T());
            }
        }

        public T Get()
        {
            T item = pool.Count > 0 ? pool.Pop() : new T();
            
            onGet?.Invoke(item);
            
            if (item is IPoolable poolable)
            {
                poolable.OnGetFromPool();
            }

            return item;
        }

        public void Return(T item)
        {
            if (item == null) return;

            if (pool.Count >= maxSize) return;

            onReturn?.Invoke(item);
            
            if (item is IPoolable poolable)
            {
                poolable.OnReturnToPool();
            }

            pool.Push(item);
        }

        public void Clear()
        {
            pool.Clear();
        }
    }
}
