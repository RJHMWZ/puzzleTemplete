using System.Collections.Generic;

namespace BlockPuzzle.Infrastructure
{
	public abstract class PooledEvent<T> : IEvent where T : PooledEvent<T>, new()
	{
		private static readonly Stack<T> pool = new Stack<T>(16);

		private static readonly object poolLock = new object();

		private const int MAX_POOL_SIZE = 32;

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

		public void Return()
		{
			OnReturn();
			lock (poolLock)
			{
				if (pool.Count < 32)
				{
					pool.Push((T)this);
				}
			}
		}

		protected virtual void OnReturn()
		{
		}
	}
}
