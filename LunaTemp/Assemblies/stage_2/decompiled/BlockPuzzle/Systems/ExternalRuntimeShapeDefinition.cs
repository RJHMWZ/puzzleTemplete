using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ExternalRuntimeShapeDefinition
	{
		public BlockTypeData[] BlockTypes;

		public Vector2Int[] Offsets;

		public Shape CreateShape()
		{
			if (BlockTypes == null || Offsets == null || BlockTypes.Length == 0 || BlockTypes.Length != Offsets.Length)
			{
				return null;
			}
			Block[] blocks = new Block[BlockTypes.Length];
			for (int i = 0; i < blocks.Length; i++)
			{
				blocks[i] = new Block(BlockTypes[i]);
			}
			return new Shape(blocks, (Vector2Int[])Offsets.Clone());
		}
	}
}
