using System;
using System.Collections.Generic;

namespace BlockPuzzle.Infrastructure
{
    /// <summary>
    /// Generic object pool implementation for memory optimization
    /// Supports prewarming and maximum capacity limits
    /// </summary>
    public class ObjectPool<T> : IObjectPool<T> where T : class
    {
        private readonly Stack<T> pool = new Stack<T>();
        private readonly Func<T> createFunc;
        private readonly Action<T> onGet;
        private readonly Action<T> onReturn;
        private readonly int maxCapacity;
        
        /// <summary>
        /// Get the current number of available objects in the pool
        /// </summary>
        public int AvailableCount => pool.Count;
        
        /// <summary>
        /// Get the current number of available objects in the pool (IObjectPool interface)
        /// </summary>
        public int Count => pool.Count;
        
        /// <summary>
        /// Create a new object pool
        /// </summary>
        /// <param name="createFunc">Function to create new objects</param>
        /// <param name="onGet">Optional callback when object is retrieved</param>
        /// <param name="onReturn">Optional callback when object is returned</param>
        /// <param name="maxCapacity">Maximum pool capacity (0 = unlimited)</param>
        public ObjectPool(
            Func<T> createFunc,
            Action<T> onGet = null,
            Action<T> onReturn = null,
            int maxCapacity = 0)
        {
            if (createFunc == null)
            {
                throw new ArgumentNullException(nameof(createFunc));
            }
            
            this.createFunc = createFunc;
            this.onGet = onGet;
            this.onReturn = onReturn;
            this.maxCapacity = maxCapacity;
        }
        
        /// <summary>
        /// Get an object from the pool (creates new if pool is empty)
        /// </summary>
        public T Get()
        {
            T obj;
            
            if (pool.Count > 0)
            {
                obj = pool.Pop();
            }
            else
            {
                obj = createFunc();
            }
            
            onGet?.Invoke(obj);
            return obj;
        }
        
        /// <summary>
        /// Return an object to the pool for reuse
        /// </summary>
        public void Return(T obj)
        {
            if (obj == null)
            {
                throw new ArgumentNullException(nameof(obj));
            }
            
            // Check if we've reached max capacity
            if (maxCapacity > 0 && pool.Count >= maxCapacity)
            {
                // Pool is full, discard the object
                UnityEngine.Debug.LogWarning($"ObjectPool<{typeof(T).Name}> reached max capacity ({maxCapacity}). Object discarded.");
                return;
            }
            
            // Check for duplicate returns
            if (pool.Contains(obj))
            {
                UnityEngine.Debug.LogWarning($"ObjectPool<{typeof(T).Name}>: Attempting to return object that's already in pool.");
                return;
            }
            
            onReturn?.Invoke(obj);
            pool.Push(obj);
        }
        
        /// <summary>
        /// Pre-warm the pool by creating objects in advance
        /// </summary>
        public void Prewarm(int count)
        {
            if (count <= 0)
            {
                throw new ArgumentException("Prewarm count must be positive", nameof(count));
            }
            
            // Respect max capacity if set
            int targetCount = count;
            if (maxCapacity > 0)
            {
                targetCount = Math.Min(count, maxCapacity);
            }
            
            for (int i = 0; i < targetCount; i++)
            {
                T obj = createFunc();
                onReturn?.Invoke(obj);
                pool.Push(obj);
            }
        }
        
        /// <summary>
        /// Clear all objects from the pool
        /// </summary>
        public void Clear()
        {
            pool.Clear();
        }
    }
}
