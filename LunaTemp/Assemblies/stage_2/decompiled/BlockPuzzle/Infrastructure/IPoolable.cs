namespace BlockPuzzle.Infrastructure
{
	public interface IPoolable
	{
		void OnReturnToPool();

		void OnGetFromPool();
	}
}
