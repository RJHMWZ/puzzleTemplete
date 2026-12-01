using UnityEngine;

namespace BlockPuzzle.Views
{
	public static class SpriteUtils
	{
		public const float DefaultPixelsPerUnit = 100f;

		private static Sprite cachedSquareSprite;

		public static Sprite GetSquareSprite()
		{
			if (cachedSquareSprite == null)
			{
				cachedSquareSprite = CreateSquareSprite(100, Color.white);
			}
			return cachedSquareSprite;
		}

		public static Sprite CreateSquareSprite(int size = 100, Color? color = null)
		{
			Color fillColor = color ?? Color.white;
			Texture2D texture = new Texture2D(size, size);
			texture.filterMode = FilterMode.Point;
			Color[] colors = new Color[size * size];
			for (int i = 0; i < colors.Length; i++)
			{
				colors[i] = fillColor;
			}
			texture.SetPixels(colors);
			texture.Apply();
			return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
		}

		public static Sprite CreateRoundedSquareSprite(int size = 100, int cornerRadius = 10, Color? color = null)
		{
			Color fillColor = color ?? Color.white;
			Texture2D texture = new Texture2D(size, size);
			texture.filterMode = FilterMode.Bilinear;
			Color[] colors = new Color[size * size];
			float halfSize = (float)size / 2f;
			float innerRadius = halfSize - (float)cornerRadius;
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = Mathf.Abs((float)x - halfSize + 0.5f);
					float dy = Mathf.Abs((float)y - halfSize + 0.5f);
					if (dx > innerRadius && dy > innerRadius)
					{
						float cornerDist = Mathf.Sqrt(Mathf.Pow(dx - innerRadius, 2f) + Mathf.Pow(dy - innerRadius, 2f));
						if (cornerDist <= (float)cornerRadius)
						{
							colors[y * size + x] = fillColor;
						}
						else
						{
							colors[y * size + x] = Color.clear;
						}
					}
					else
					{
						colors[y * size + x] = fillColor;
					}
				}
			}
			texture.SetPixels(colors);
			texture.Apply();
			return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
		}

		public static Vector3 GetScaleForPixelSize(Sprite sprite, Vector2 targetPixelSize, Sprite fallbackSprite = null)
		{
			if (targetPixelSize.x <= 0f || targetPixelSize.y <= 0f)
			{
				return Vector3.one;
			}
			Sprite effectiveSprite = ((sprite != null) ? sprite : fallbackSprite);
			Vector2 targetWorldSize = targetPixelSize / 100f;
			if (effectiveSprite == null)
			{
				return new Vector3(targetWorldSize.x, targetWorldSize.y, 1f);
			}
			Vector2 spriteWorldSize = effectiveSprite.bounds.size;
			float scaleX = ((spriteWorldSize.x > Mathf.Epsilon) ? (targetWorldSize.x / spriteWorldSize.x) : targetWorldSize.x);
			float scaleY = ((spriteWorldSize.y > Mathf.Epsilon) ? (targetWorldSize.y / spriteWorldSize.y) : targetWorldSize.y);
			return new Vector3(scaleX, scaleY, 1f);
		}

		public static void ApplyPixelSize(Transform targetTransform, Sprite sprite, Vector2 targetPixelSize, Sprite fallbackSprite = null)
		{
			if (!(targetTransform == null))
			{
				targetTransform.localScale = GetScaleForPixelSize(sprite, targetPixelSize, fallbackSprite);
			}
		}
	}
}
