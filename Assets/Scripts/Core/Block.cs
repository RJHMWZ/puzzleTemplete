using BlockPuzzle.Configs;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// Block - 最基础的游戏单位
    /// 使用结构体减少 GC 压力
    /// </summary>
    public struct Block
    {
        public BlockTypeData Type;
        public int[] BlockGroupVariants;
        
        private byte flags;
        
        private const byte FLAG_SELECTED = 1;
        private const byte FLAG_ANIMATING = 2;

        public bool IsSelected
        {
            get => (flags & FLAG_SELECTED) != 0;
            set => flags = value ? (byte)(flags | FLAG_SELECTED) : (byte)(flags & ~FLAG_SELECTED);
        }

        public bool IsAnimating
        {
            get => (flags & FLAG_ANIMATING) != 0;
            set => flags = value ? (byte)(flags | FLAG_ANIMATING) : (byte)(flags & ~FLAG_ANIMATING);
        }

        public Block(BlockTypeData type)
        {
            Type = type;
            BlockGroupVariants = null;
            flags = 0;
        }
        
        public bool IsValid => Type != null;
    }
}
