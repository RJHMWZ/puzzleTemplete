using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "BlockTypeCollection", menuName = "BlockPuzzle/BlockTypeCollection")]
	public class BlockTypeCollection : ScriptableObject
	{
		[Header("方块类型列表")]
		public List<BlockTypeData> BlockTypes = new List<BlockTypeData>();

		private Dictionary<string, BlockTypeData> lookup;

		public int Count => BlockTypes?.Count ?? 0;

		public BlockTypeData[] GetAllTypes()
		{
			return BlockTypes?.ToArray() ?? new BlockTypeData[0];
		}

		public BlockTypeData GetType(string typeId)
		{
			if (string.IsNullOrEmpty(typeId))
			{
				return null;
			}
			EnsureLookup();
			if (lookup.TryGetValue(typeId, out var data))
			{
				return data;
			}
			return null;
		}

		public BlockTypeData GetTypeByIndex(int index)
		{
			if (BlockTypes == null || index < 0 || index >= BlockTypes.Count)
			{
				return null;
			}
			return BlockTypes[index];
		}

		private void EnsureLookup()
		{
			if (lookup != null)
			{
				return;
			}
			lookup = new Dictionary<string, BlockTypeData>();
			if (BlockTypes == null)
			{
				return;
			}
			foreach (BlockTypeData data in BlockTypes)
			{
				if (data != null && !string.IsNullOrEmpty(data.TypeId))
				{
					lookup[data.TypeId] = data;
				}
			}
		}

		public void ClearCache()
		{
			lookup = null;
		}

		private void OnEnable()
		{
			lookup = null;
		}
	}
}
