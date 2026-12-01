using BlockPuzzle.Configs;
using UnityEngine;

namespace BlockPuzzle.Core
{
	public class Shape
	{
		private Vector2Int[] cachedOffsets;

		private int cachedRotation = -1;

		private Vector2Int[] runtimeOffsets;

		public ShapeTemplate Template { get; private set; }

		public int Rotation { get; private set; }

		public Block[] Blocks { get; private set; }

		public int RotationState => Rotation / 90;

		public Shape(ShapeTemplate template, BlockTypeData blockType)
		{
			Template = template;
			Rotation = 0;
			runtimeOffsets = null;
			if (template?.Offsets != null && template.Offsets.Length != 0)
			{
				Blocks = new Block[template.Offsets.Length];
				for (int i = 0; i < template.Offsets.Length; i++)
				{
					Blocks[i] = new Block(blockType);
				}
			}
			else
			{
				Blocks = new Block[0];
			}
		}

		public Shape(ShapeTemplate template, BlockTypeData[] blockTypes)
		{
			Template = template;
			Rotation = 0;
			runtimeOffsets = null;
			if (template?.Offsets != null && template.Offsets.Length != 0)
			{
				Blocks = new Block[template.Offsets.Length];
				for (int i = 0; i < template.Offsets.Length; i++)
				{
					BlockTypeData blockType = null;
					if (blockTypes != null && blockTypes.Length != 0)
					{
						int colorIndex = Mathf.Min(i, blockTypes.Length - 1);
						blockType = blockTypes[colorIndex];
					}
					Blocks[i] = new Block(blockType);
				}
			}
			else
			{
				Blocks = new Block[0];
			}
		}

		public Shape(Block[] blocks, Vector2Int[] offsets)
		{
			Template = null;
			Rotation = 0;
			Blocks = blocks ?? new Block[0];
			runtimeOffsets = offsets ?? new Vector2Int[0];
			cachedOffsets = null;
			cachedRotation = -1;
		}

		public Vector2Int[] GetRotatedOffsets()
		{
			if (cachedRotation == Rotation && cachedOffsets != null)
			{
				return cachedOffsets;
			}
			Vector2Int[] baseOffsets;
			if (runtimeOffsets != null)
			{
				baseOffsets = runtimeOffsets;
			}
			else
			{
				if (Template == null || Template.Offsets == null || Template.Offsets.Length == 0)
				{
					cachedOffsets = new Vector2Int[0];
					cachedRotation = Rotation;
					return cachedOffsets;
				}
				baseOffsets = Template.Offsets;
			}
			cachedOffsets = new Vector2Int[baseOffsets.Length];
			for (int i = 0; i < baseOffsets.Length; i++)
			{
				cachedOffsets[i] = RotatePoint(baseOffsets[i], Rotation);
			}
			cachedRotation = Rotation;
			return cachedOffsets;
		}

		public void Rotate(int degrees)
		{
			Rotation = (Rotation + degrees) % 360;
			if (Rotation < 0)
			{
				Rotation += 360;
			}
			cachedRotation = -1;
		}

		public void SetRotation(int rotationState)
		{
			Rotation = rotationState % 4 * 90;
			if (Rotation < 0)
			{
				Rotation += 360;
			}
			cachedRotation = -1;
		}

		private Vector2Int RotatePoint(Vector2Int point, int rotation)
		{
			switch (rotation)
			{
			case 90:
				return new Vector2Int(-point.y, point.x);
			case 180:
				return new Vector2Int(-point.x, -point.y);
			case 270:
				return new Vector2Int(point.y, -point.x);
			default:
				return point;
			}
		}
	}
}
