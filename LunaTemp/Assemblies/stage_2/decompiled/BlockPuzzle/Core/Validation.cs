using UnityEngine;

namespace BlockPuzzle.Core
{
	public static class Validation
	{
		public static bool NotNull<T>(T obj, string name = null) where T : class
		{
			if (obj == null)
			{
				Debug.LogError("Validation failed: " + (name ?? typeof(T).Name) + " is null");
				return false;
			}
			return true;
		}

		public static bool NotNullOrEmpty(string str, string name = null)
		{
			if (string.IsNullOrEmpty(str))
			{
				Debug.LogError("Validation failed: " + (name ?? "string") + " is null or empty");
				return false;
			}
			return true;
		}

		public static bool InRange(int index, int min, int max, string name = null)
		{
			if (index < min || index >= max)
			{
				Debug.LogError(string.Format("Validation failed: {0} ({1}) out of range [{2}, {3})", name ?? "index", index, min, max));
				return false;
			}
			return true;
		}

		public static bool InBounds(Vector2Int pos, int width, int height)
		{
			return pos.x >= 0 && pos.x < width && pos.y >= 0 && pos.y < height;
		}

		public static bool NotEmpty<T>(T[] array, string name = null)
		{
			if (array == null || array.Length == 0)
			{
				Debug.LogError("Validation failed: " + (name ?? "array") + " is null or empty");
				return false;
			}
			return true;
		}
	}
}
