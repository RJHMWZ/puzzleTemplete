using UnityEngine;
using System.Collections.Generic;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 方块类型数据
    /// </summary>
    [System.Serializable]
    public class BlockTypeData
    {
        public string TypeId;
        public Color Color = Color.white;
        public Sprite Sprite;
        
        [Tooltip("背景精灵（可选）- 用于特殊方块，会显示在主精灵下方")]
        public Sprite BackgroundSprite;
        
        /// <summary>
        /// 是否有背景精灵（用于判断是否为特殊方块）
        /// </summary>
        public bool HasBackground => BackgroundSprite != null;
    }

    /// <summary>
    /// 方块类型集合 - 在一个文件中管理所有方块类型
    /// </summary>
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
            if (string.IsNullOrEmpty(typeId)) return null;
            
            EnsureLookup();
            if (lookup.TryGetValue(typeId, out var data))
                return data;
            return null;
        }

        public BlockTypeData GetTypeByIndex(int index)
        {
            if (BlockTypes == null || index < 0 || index >= BlockTypes.Count)
                return null;
            return BlockTypes[index];
        }

        private void EnsureLookup()
        {
            if (lookup != null) return;
            
            lookup = new Dictionary<string, BlockTypeData>();
            if (BlockTypes == null) return;
            
            foreach (var data in BlockTypes)
            {
                if (data != null && !string.IsNullOrEmpty(data.TypeId))
                    lookup[data.TypeId] = data;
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
