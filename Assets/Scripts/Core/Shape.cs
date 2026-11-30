using UnityEngine;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// Shape - 多个方块的组合
    /// </summary>
    public class Shape
    {
        public ShapeTemplate Template { get; private set; }
        public int Rotation { get; private set; }
        public Block[] Blocks { get; private set; }

        private Vector2Int[] cachedOffsets;
        private int cachedRotation = -1;
        private Vector2Int[] runtimeOffsets;
        
        /// <summary>
        /// 从 ShapeTemplate + BlockTypeData 创建（单色形状）
        /// </summary>
        public Shape(ShapeTemplate template, BlockTypeData blockType)
        {
            Template = template;
            Rotation = 0;
            runtimeOffsets = null;

            if (template?.Offsets != null && template.Offsets.Length > 0)
            {
                Blocks = new Block[template.Offsets.Length];
                for (int i = 0; i < template.Offsets.Length; i++)
                    Blocks[i] = new Block(blockType);
            }
            else
            {
                Blocks = new Block[0];
            }
        }
        
        /// <summary>
        /// 从 ShapeTemplate + BlockTypeData数组 创建（多色形状）
        /// </summary>
        public Shape(ShapeTemplate template, BlockTypeData[] blockTypes)
        {
            Template = template;
            Rotation = 0;
            runtimeOffsets = null;

            if (template?.Offsets != null && template.Offsets.Length > 0)
            {
                Blocks = new Block[template.Offsets.Length];
                for (int i = 0; i < template.Offsets.Length; i++)
                {
                    BlockTypeData blockType = null;
                    if (blockTypes != null && blockTypes.Length > 0)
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

        /// <summary>
        /// 从方块数组和偏移量创建临时 Shape（用于从棋盘拖出）
        /// </summary>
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

            // 优先使用运行时偏移量（临时形状）
            Vector2Int[] baseOffsets;
            if (runtimeOffsets != null)
            {
                baseOffsets = runtimeOffsets;
            }
            // 其次使用模板偏移量
            else if (Template != null && Template.Offsets != null && Template.Offsets.Length > 0)
            {
                baseOffsets = Template.Offsets;
            }
            else
            {
                cachedOffsets = new Vector2Int[0];
                cachedRotation = Rotation;
                return cachedOffsets;
            }

            cachedOffsets = new Vector2Int[baseOffsets.Length];
            for (int i = 0; i < baseOffsets.Length; i++)
            {
                cachedOffsets[i] = RotatePoint(baseOffsets[i], Rotation);
            }
            cachedRotation = Rotation;
            return cachedOffsets;
        }

        /// <summary>
        /// 获取当前旋转状态（0-3，表示0°、90°、180°、270°）
        /// </summary>
        public int RotationState => Rotation / 90;

        /// <summary>
        /// 旋转形状
        /// </summary>
        public void Rotate(int degrees)
        {
            Rotation = (Rotation + degrees) % 360;
            if (Rotation < 0)
            {
                Rotation += 360;
            }
            cachedRotation = -1;
        }

        /// <summary>
        /// 设置旋转状态（0-3）
        /// </summary>
        public void SetRotation(int rotationState)
        {
            Rotation = (rotationState % 4) * 90;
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
                case 90:  return new Vector2Int(-point.y, point.x);
                case 180: return new Vector2Int(-point.x, -point.y);
                case 270: return new Vector2Int(point.y, -point.x);
                default:  return point;
            }
        }
    }
}
