using UnityEngine;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// 验证工具类 - 提供通用的参数验证方法
    /// </summary>
    public static class Validation
    {
        /// <summary>
        /// 验证对象不为空
        /// </summary>
        public static bool NotNull<T>(T obj, string name = null) where T : class
        {
            if (obj == null)
            {
                Debug.LogError($"Validation failed: {name ?? typeof(T).Name} is null");
                return false;
            }
            return true;
        }

        /// <summary>
        /// 验证字符串不为空
        /// </summary>
        public static bool NotNullOrEmpty(string str, string name = null)
        {
            if (string.IsNullOrEmpty(str))
            {
                Debug.LogError($"Validation failed: {name ?? "string"} is null or empty");
                return false;
            }
            return true;
        }

        /// <summary>
        /// 验证索引在范围内
        /// </summary>
        public static bool InRange(int index, int min, int max, string name = null)
        {
            if (index < min || index >= max)
            {
                Debug.LogError($"Validation failed: {name ?? "index"} ({index}) out of range [{min}, {max})");
                return false;
            }
            return true;
        }

        /// <summary>
        /// 验证位置在棋盘范围内
        /// </summary>
        public static bool InBounds(Vector2Int pos, int width, int height)
        {
            return pos.x >= 0 && pos.x < width && pos.y >= 0 && pos.y < height;
        }

        /// <summary>
        /// 验证数组不为空且有元素
        /// </summary>
        public static bool NotEmpty<T>(T[] array, string name = null)
        {
            if (array == null || array.Length == 0)
            {
                Debug.LogError($"Validation failed: {name ?? "array"} is null or empty");
                return false;
            }
            return true;
        }
    }
}
