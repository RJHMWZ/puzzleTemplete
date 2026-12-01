using BlockPuzzle.Configs;

namespace BlockPuzzle.Core
{
	public struct Block
	{
		public BlockTypeData Type;

		public int[] BlockGroupVariants;

		private byte flags;

		private const byte FLAG_SELECTED = 1;

		private const byte FLAG_ANIMATING = 2;

		public bool IsSelected
		{
			get
			{
				return (flags & 1) != 0;
			}
			set
			{
				flags = (value ? ((byte)(flags | 1u)) : ((byte)(flags & 0xFFFFFFFEu)));
			}
		}

		public bool IsAnimating
		{
			get
			{
				return (flags & 2) != 0;
			}
			set
			{
				flags = (value ? ((byte)(flags | 2u)) : ((byte)(flags & 0xFFFFFFFDu)));
			}
		}

		public bool IsValid => Type != null;

		public Block(BlockTypeData type)
		{
			Type = type;
			BlockGroupVariants = null;
			flags = 0;
		}
	}
}
