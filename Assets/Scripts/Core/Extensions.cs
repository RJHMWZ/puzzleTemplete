using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Core
{
    /// <summary>
    /// 扩展方法集合
    /// </summary>
    public static class Extensions
    {
        #region Vector2Int Extensions

        /// <summary>
        /// 获取四方向邻居
        /// </summary>
        public static IEnumerable<Vector2Int> GetNeighbors(this Vector2Int pos)
        {
            yield return pos + Vector2Int.up;
            yield return pos + Vector2Int.down;
            yield return pos + Vector2Int.left;
            yield return pos + Vector2Int.right;
        }

        /// <summary>
        /// 获取八方向邻居
        /// </summary>
        public static IEnumerable<Vector2Int> GetNeighbors8(this Vector2Int pos)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    yield return new Vector2Int(pos.x + dx, pos.y + dy);
                }
            }
        }

        /// <summary>
        /// 曼哈顿距离
        /// </summary>
        public static int ManhattanDistance(this Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        #endregion

        #region List Extensions

        /// <summary>
        /// 随机打乱列表
        /// </summary>
        public static void Shuffle<T>(this IList<T> list)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = Random.Range(0, n + 1);
                (list[k], list[n]) = (list[n], list[k]);
            }
        }

        /// <summary>
        /// 随机获取一个元素
        /// </summary>
        public static T RandomElement<T>(this IList<T> list)
        {
            if (list == null || list.Count == 0) return default;
            return list[Random.Range(0, list.Count)];
        }

        #endregion

        #region Color Extensions

        /// <summary>
        /// 设置透明度
        /// </summary>
        public static Color WithAlpha(this Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        /// <summary>
        /// 变亮
        /// </summary>
        public static Color Brighten(this Color color, float amount)
        {
            return Color.Lerp(color, Color.white, amount);
        }

        /// <summary>
        /// 变暗
        /// </summary>
        public static Color Darken(this Color color, float amount)
        {
            return Color.Lerp(color, Color.black, amount);
        }

        #endregion

        #region Transform Extensions

        /// <summary>
        /// 重置本地变换
        /// </summary>
        public static void ResetLocal(this Transform transform)
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        /// <summary>
        /// 销毁所有子对象
        /// </summary>
        public static void DestroyAllChildren(this Transform transform)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(transform.GetChild(i).gameObject);
            }
        }

        #endregion
    }
}
