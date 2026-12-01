using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class CellViewPool
	{
		private readonly Stack<CellView> pool = new Stack<CellView>();

		private readonly CellView prefab;

		private readonly Transform poolContainer;

		private readonly int maxCapacity;

		private int totalCreated;

		private int totalReturned;

		public int AvailableCount => pool.Count;

		public int TotalCreated => totalCreated;

		public int TotalReturned => totalReturned;

		public CellViewPool(CellView prefab = null, Transform parent = null, int maxCapacity = 0)
		{
			this.prefab = prefab;
			this.maxCapacity = maxCapacity;
			totalCreated = 0;
			totalReturned = 0;
			GameObject container = new GameObject("CellViewPool");
			if (parent != null)
			{
				container.transform.SetParent(parent);
			}
			container.SetActive(false);
			poolContainer = container.transform;
		}

		public CellView Get()
		{
			CellView cellView;
			if (pool.Count > 0)
			{
				cellView = pool.Pop();
				if (cellView == null || cellView.gameObject == null)
				{
					cellView = CreateNewCellView();
				}
			}
			else
			{
				cellView = CreateNewCellView();
			}
			if (cellView == null)
			{
				return null;
			}
			cellView.gameObject.SetActive(true);
			return cellView;
		}

		public void Return(CellView cellView)
		{
			if (!(cellView == null) && !(cellView.gameObject == null))
			{
				if (maxCapacity > 0 && pool.Count >= maxCapacity)
				{
					Object.Destroy(cellView.gameObject);
					return;
				}
				if (pool.Contains(cellView))
				{
					Debug.LogWarning("CellViewPool: Attempting to return object that's already in pool.");
					return;
				}
				totalReturned++;
				cellView.Reset();
				cellView.gameObject.SetActive(false);
				cellView.transform.SetParent(poolContainer);
				pool.Push(cellView);
			}
		}

		public void Prewarm(int count)
		{
			if (count > 0)
			{
				int targetCount = count;
				if (maxCapacity > 0)
				{
					targetCount = Mathf.Min(count, maxCapacity);
				}
				for (int i = 0; i < targetCount; i++)
				{
					CellView cellView = CreateNewCellView();
					cellView.gameObject.SetActive(false);
					cellView.transform.SetParent(poolContainer);
					pool.Push(cellView);
				}
			}
		}

		public void Clear()
		{
			while (pool.Count > 0)
			{
				CellView cellView = pool.Pop();
				if (cellView != null)
				{
					Object.Destroy(cellView.gameObject);
				}
			}
		}

		private CellView CreateNewCellView()
		{
			totalCreated++;
			if (prefab != null)
			{
				return Object.Instantiate(prefab);
			}
			GameObject cellObj = new GameObject("CellView");
			return cellObj.AddComponent<CellView>();
		}

		public void LogDebugInfo()
		{
			Debug.Log($"[CellViewPool] Created: {totalCreated}, Returned: {totalReturned}, Available: {pool.Count}, Leaked: {totalCreated - totalReturned - pool.Count}");
		}

		public void Dispose()
		{
			Clear();
			if (poolContainer != null)
			{
				Object.Destroy(poolContainer.gameObject);
			}
		}
	}
}
