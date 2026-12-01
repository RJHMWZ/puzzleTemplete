using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Core
{
	public static class Extensions
	{
		public static IEnumerable<Vector2Int> GetNeighbors(this Vector2Int pos)
		{
			yield return pos + Vector2Int.up;
			yield return pos + Vector2Int.down;
			yield return pos + Vector2Int.left;
			yield return pos + Vector2Int.right;
		}

		public static IEnumerable<Vector2Int> GetNeighbors8(this Vector2Int pos)
		{
			for (int dx = -1; dx <= 1; dx++)
			{
				for (int dy = -1; dy <= 1; dy++)
				{
					if (dx != 0 || dy != 0)
					{
						yield return new Vector2Int(pos.x + dx, pos.y + dy);
					}
				}
			}
		}

		public static int ManhattanDistance(this Vector2Int a, Vector2Int b)
		{
			return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
		}

		public static void Shuffle<T>(this IList<T> list)
		{
			int j = list.Count;
			while (j > 1)
			{
				j--;
				int i = Random.Range(0, j + 1);
				int index = i;
				int index2 = j;
				T val = list[j];
				T val2 = list[i];
				T val4 = (list[index] = val);
				val4 = (list[index2] = val2);
			}
		}

		public static T RandomElement<T>(this IList<T> list)
		{
			if (list == null || list.Count == 0)
			{
				return default(T);
			}
			return list[Random.Range(0, list.Count)];
		}

		public static Color WithAlpha(this Color color, float alpha)
		{
			return new Color(color.r, color.g, color.b, alpha);
		}

		public static Color Brighten(this Color color, float amount)
		{
			return Color.Lerp(color, Color.white, amount);
		}

		public static Color Darken(this Color color, float amount)
		{
			return Color.Lerp(color, Color.black, amount);
		}

		public static void ResetLocal(this Transform transform)
		{
			transform.localPosition = Vector3.zero;
			transform.localRotation = Quaternion.identity;
			transform.localScale = Vector3.one;
		}

		public static void DestroyAllChildren(this Transform transform)
		{
			for (int i = transform.childCount - 1; i >= 0; i--)
			{
				Object.Destroy(transform.GetChild(i).gameObject);
			}
		}
	}
}
