namespace BlockPuzzle.Infrastructure
{
	public interface IObjectPool<T> where T : class
	{
		int Count { get; }

		T Get();

		void Return(T item);

		void Clear();
	}
}
