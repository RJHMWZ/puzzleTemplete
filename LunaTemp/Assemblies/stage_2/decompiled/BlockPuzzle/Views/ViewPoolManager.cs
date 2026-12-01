using UnityEngine;

namespace BlockPuzzle.Views
{
	public class ViewPoolManager : MonoBehaviour
	{
		[Header("对象池设置")]
		[SerializeField]
		private int cellViewPrewarmCount = 100;

		[SerializeField]
		private int blockViewPrewarmCount = 50;

		[SerializeField]
		private int cellViewMaxCapacity = 500;

		[SerializeField]
		private int blockViewMaxCapacity = 200;

		[Header("预制体")]
		[SerializeField]
		private CellView cellViewPrefab;

		private CellViewPool cellViewPool;

		private BlockViewPool blockViewPool;

		private static ViewPoolManager instance;

		public static ViewPoolManager Instance => instance;

		public CellViewPool CellViewPool => cellViewPool;

		public BlockViewPool BlockViewPool => blockViewPool;

		private void Awake()
		{
			if (instance != null && instance != this)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			instance = this;
			InitializePools();
		}

		private void InitializePools()
		{
			cellViewPool = new CellViewPool(cellViewPrefab, base.transform, cellViewMaxCapacity);
			blockViewPool = new BlockViewPool(base.transform, blockViewMaxCapacity);
			PrewarmPools();
		}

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

		public void ClearAllPools()
		{
			cellViewPool?.Clear();
			blockViewPool?.Clear();
		}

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
