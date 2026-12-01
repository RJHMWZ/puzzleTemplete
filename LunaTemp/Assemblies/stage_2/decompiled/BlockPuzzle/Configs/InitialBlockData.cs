using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class InitialBlockData
	{
		public Vector2Int Position;

		public string BlockTypeId;

		public int GroupId;

		[Tooltip("是否使用随机颜色")]
		public bool UseRandomColor = false;

		[Tooltip("随机颜色池（为空则从所有颜色中随机）")]
		public string[] RandomColorPool;

		public BlockTypeData GetBlockType(BlockTypeCollection collection)
		{
			if (collection != null && !string.IsNullOrEmpty(BlockTypeId))
			{
				return collection.GetType(BlockTypeId);
			}
			return null;
		}

		public string GetActualBlockTypeId(BlockTypeCollection collection, System.Random random = null)
		{
			if (!UseRandomColor)
			{
				return BlockTypeId;
			}
			if (collection == null)
			{
				return BlockTypeId;
			}
			random = random ?? new System.Random();
			if (RandomColorPool != null && RandomColorPool.Length != 0)
			{
				return RandomColorPool[random.Next(RandomColorPool.Length)];
			}
			BlockTypeData[] allTypes = collection.GetAllTypes();
			if (allTypes != null && allTypes.Length != 0)
			{
				return allTypes[random.Next(allTypes.Length)].TypeId;
			}
			return BlockTypeId;
		}
	}
}
