using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// 形状放置验证器 - 检查形状是否可以放置
    /// </summary>
    public class ShapePlacementValidator
    {
        private readonly Chessboard chessboard;

        public ShapePlacementValidator(Chessboard board)
        {
            this.chessboard = board;
        }

        /// <summary>
        /// 检查形状是否可以放置在棋盘的任意位置
        /// </summary>
        public bool CanPlaceAnywhere(Shape shape)
        {
            if (!chessboard.Config.AllowPlaceShape || shape == null) return false;

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            if (offsets == null || offsets.Length == 0) return false;

            // 计算形状的边界框
            int minX = 0, maxX = 0, minY = 0, maxY = 0;
            foreach (var offset in offsets)
            {
                minX = Mathf.Min(minX, offset.x);
                maxX = Mathf.Max(maxX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxY = Mathf.Max(maxY, offset.y);
            }

            // 计算有效的放置范围
            int startX = -minX;
            int endX = chessboard.Config.Width - 1 - maxX;
            int startY = -minY;
            int endY = chessboard.Config.Height - 1 - maxY;

            // 遍历所有可能的锚点位置
            for (int x = startX; x <= endX; x++)
            {
                for (int y = startY; y <= endY; y++)
                {
                    if (CanPlaceAt(offsets, new Vector2Int(x, y)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 检查形状（考虑所有旋转状态）是否可以放置在棋盘的任意位置
        /// 注意：当前游戏不需要旋转，直接调用 CanPlaceAnywhere
        /// </summary>
        public bool CanPlaceAnywhereWithRotation(Shape shape)
        {
            // 当前游戏不需要旋转检测，直接检查当前状态
            return CanPlaceAnywhere(shape);
            
            /* 旋转检测代码（暂时禁用）
            if (!chessboard.Config.AllowPlaceShape || shape == null) return false;

            // 保存原始旋转状态
            int originalRotation = shape.RotationState;
            
            // 检查4个旋转状态（0°, 90°, 180°, 270°）
            for (int i = 0; i < 4; i++)
            {
                shape.SetRotation(i);
                if (CanPlaceAnywhere(shape))
                {
                    shape.SetRotation(originalRotation);
                    return true;
                }
            }

            shape.SetRotation(originalRotation);
            return false;
            */
        }

        /// <summary>
        /// 获取形状可以放置的所有有效位置
        /// </summary>
        public List<Vector2Int> GetValidPositions(Shape shape)
        {
            var validPositions = new List<Vector2Int>();

            if (!chessboard.Config.AllowPlaceShape || shape == null) return validPositions;

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            if (offsets == null || offsets.Length == 0) return validPositions;

            // 计算形状的边界框
            int minX = 0, maxX = 0, minY = 0, maxY = 0;
            foreach (var offset in offsets)
            {
                minX = Mathf.Min(minX, offset.x);
                maxX = Mathf.Max(maxX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxY = Mathf.Max(maxY, offset.y);
            }

            // 计算有效的放置范围
            int startX = -minX;
            int endX = chessboard.Config.Width - 1 - maxX;
            int startY = -minY;
            int endY = chessboard.Config.Height - 1 - maxY;

            for (int x = startX; x <= endX; x++)
            {
                for (int y = startY; y <= endY; y++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    if (CanPlaceAt(offsets, pos))
                    {
                        validPositions.Add(pos);
                    }
                }
            }

            return validPositions;
        }

        /// <summary>
        /// 检查形状是否可以放置在指定位置
        /// </summary>
        private bool CanPlaceAt(Vector2Int[] offsets, Vector2Int position)
        {
            foreach (var offset in offsets)
            {
                Vector2Int cellPos = position + offset;

                if (!chessboard.IsValidPosition(cellPos))
                    return false;

                if (chessboard.IsPlacementReserved(cellPos))
                    return false;

                if (!chessboard.Cells[cellPos.x, cellPos.y].CanPlaceBlock)
                    return false;
            }
            return true;
        }
    }
}
