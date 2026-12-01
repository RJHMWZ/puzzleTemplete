using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class BlockViewPool
	{
		private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

		private readonly Transform poolContainer;

		private readonly int maxCapacity;

		private readonly Sprite defaultSprite;

		private int totalCreated;

		private int totalReturned;

		public int AvailableCount => pool.Count;

		public int TotalCreated => totalCreated;

		public int TotalReturned => totalReturned;

		public BlockViewPool(Transform parent = null, int maxCapacity = 0)
		{
			this.maxCapacity = maxCapacity;
			totalCreated = 0;
			totalReturned = 0;
			GameObject container = new GameObject("BlockViewPool");
			if (parent != null)
			{
				container.transform.SetParent(parent);
			}
			container.SetActive(false);
			poolContainer = container.transform;
			defaultSprite = SpriteUtils.GetSquareSprite();
		}

		public SpriteRenderer Get()
		{
			SpriteRenderer renderer;
			if (pool.Count > 0)
			{
				renderer = pool.Pop();
				if (renderer == null || renderer.gameObject == null)
				{
					renderer = CreateNewBlockRenderer();
				}
			}
			else
			{
				renderer = CreateNewBlockRenderer();
			}
			renderer.gameObject.SetActive(true);
			renderer.enabled = true;
			return renderer;
		}

		public void Return(SpriteRenderer renderer)
		{
			if (!(renderer == null) && !(renderer.gameObject == null))
			{
				if (maxCapacity > 0 && pool.Count >= maxCapacity)
				{
					Object.Destroy(renderer.gameObject);
					return;
				}
				if (pool.Contains(renderer))
				{
					Debug.LogWarning("BlockViewPool: Attempting to return object that's already in pool.");
					return;
				}
				totalReturned++;
				ResetRenderer(renderer);
				renderer.gameObject.SetActive(false);
				renderer.transform.SetParent(poolContainer);
				pool.Push(renderer);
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
					SpriteRenderer renderer = CreateNewBlockRenderer();
					renderer.gameObject.SetActive(false);
					renderer.transform.SetParent(poolContainer);
					pool.Push(renderer);
				}
			}
		}

		public void Clear()
		{
			while (pool.Count > 0)
			{
				SpriteRenderer renderer = pool.Pop();
				if (renderer != null)
				{
					Object.Destroy(renderer.gameObject);
				}
			}
		}

		private SpriteRenderer CreateNewBlockRenderer()
		{
			totalCreated++;
			GameObject blockObj = new GameObject("BlockRenderer");
			SpriteRenderer renderer = blockObj.AddComponent<SpriteRenderer>();
			renderer.sprite = defaultSprite;
			return renderer;
		}

		private void ResetRenderer(SpriteRenderer renderer)
		{
			renderer.sprite = defaultSprite;
			renderer.color = Color.white;
			renderer.transform.localScale = Vector3.one;
			renderer.transform.localPosition = Vector3.zero;
			renderer.transform.localRotation = Quaternion.identity;
			renderer.sortingOrder = 0;
			renderer.material.color = Color.white;
		}

		public void LogDebugInfo()
		{
			Debug.Log($"[BlockViewPool] Created: {totalCreated}, Returned: {totalReturned}, Available: {pool.Count}, Leaked: {totalCreated - totalReturned - pool.Count}");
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
