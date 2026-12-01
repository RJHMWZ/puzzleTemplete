using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Infrastructure
{
	public class ObjectPool<T> : IObjectPool<T> where T : class
	{
		private readonly Stack<T> pool = new Stack<T>();

		private readonly Func<T> createFunc;

		private readonly Action<T> onGet;

		private readonly Action<T> onReturn;

		private readonly int maxCapacity;

		public int AvailableCount => pool.Count;

		public int Count => pool.Count;

		public ObjectPool(Func<T> createFunc, Action<T> onGet = null, Action<T> onReturn = null, int maxCapacity = 0)
		{
			if (createFunc == null)
			{
				throw new ArgumentNullException("createFunc");
			}
			this.createFunc = createFunc;
			this.onGet = onGet;
			this.onReturn = onReturn;
			this.maxCapacity = maxCapacity;
		}

		public T Get()
		{
			T obj = ((pool.Count <= 0) ? createFunc() : pool.Pop());
			onGet?.Invoke(obj);
			return obj;
		}

		public void Return(T obj)
		{
			if (obj == null)
			{
				throw new ArgumentNullException("obj");
			}
			if (maxCapacity > 0 && pool.Count >= maxCapacity)
			{
				Debug.LogWarning($"ObjectPool<{typeof(T).Name}> reached max capacity ({maxCapacity}). Object discarded.");
				return;
			}
			if (pool.Contains(obj))
			{
				Debug.LogWarning("ObjectPool<" + typeof(T).Name + ">: Attempting to return object that's already in pool.");
				return;
			}
			onReturn?.Invoke(obj);
			pool.Push(obj);
		}

		public void Prewarm(int count)
		{
			if (count <= 0)
			{
				throw new ArgumentException("Prewarm count must be positive", "count");
			}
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

		public void Clear()
		{
			pool.Clear();
		}
	}
}
