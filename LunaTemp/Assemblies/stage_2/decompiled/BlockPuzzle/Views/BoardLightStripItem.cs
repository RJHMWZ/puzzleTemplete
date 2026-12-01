using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Views
{
	public class BoardLightStripItem : MonoBehaviour
	{
		private SpriteRenderer offRenderer;

		private SpriteRenderer onRenderer;

		public void Initialize(GameObject onPrefab, GameObject offPrefab, int sortingOrder, float worldSize, float onScale, float offScale)
		{
			CreateRendererPair(onPrefab, offPrefab, sortingOrder, worldSize, onScale, offScale);
			SetOnAlpha(0f);
		}

		public void SetWorldPosition(Vector3 worldPosition)
		{
			base.transform.position = worldPosition;
		}

		public void SetOnAlpha(float alpha)
		{
			if (!(onRenderer == null))
			{
				Color color = onRenderer.color;
				color.a = Mathf.Clamp01(alpha);
				onRenderer.color = color;
			}
		}

		public float GetOnAlpha()
		{
			return (onRenderer != null) ? onRenderer.color.a : 0f;
		}

		private void CreateRendererPair(GameObject onPrefab, GameObject offPrefab, int sortingOrder, float worldSize, float onScale, float offScale)
		{
			Sprite onSprite = ExtractSprite(onPrefab);
			Sprite offSprite = ExtractSprite(offPrefab);
			Color onColor = ExtractColor(onPrefab, Color.white);
			Color offColor = ExtractColor(offPrefab, new Color(1f, 1f, 1f, 0.35f));
			if (offSprite == null)
			{
				offSprite = onSprite ?? CreateFallbackSprite();
			}
			if (onSprite == null)
			{
				onSprite = offSprite ?? CreateFallbackSprite();
			}
			offRenderer = CreateRenderer("OffState", offSprite, offColor, sortingOrder, worldSize, offScale);
			onRenderer = CreateRenderer("OnState", onSprite, onColor, sortingOrder + 1, worldSize, onScale);
		}

		private SpriteRenderer CreateRenderer(string rendererName, Sprite sprite, Color color, int sortingOrder, float worldSize, float rendererScale)
		{
			GameObject rendererObject = new GameObject(rendererName);
			rendererObject.transform.SetParent(base.transform, false);
			rendererObject.transform.localPosition = Vector3.zero;
			SpriteRenderer renderer = rendererObject.AddComponent<SpriteRenderer>();
			renderer.sprite = sprite ?? CreateFallbackSprite();
			renderer.color = color;
			renderer.sortingOrder = sortingOrder;
			renderer.maskInteraction = SpriteMaskInteraction.None;
			float resolvedWorldSize = Mathf.Max(0.05f, worldSize);
			float maxDimension = Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y);
			float scale = ((maxDimension > 0f) ? (resolvedWorldSize / maxDimension) : 1f);
			rendererObject.transform.localScale = Vector3.one * scale * Mathf.Max(0.01f, rendererScale);
			return renderer;
		}

		private Sprite ExtractSprite(GameObject prefab)
		{
			if (prefab == null)
			{
				return null;
			}
			SpriteRenderer spriteRenderer = prefab.GetComponentInChildren<SpriteRenderer>(true);
			if (spriteRenderer != null && spriteRenderer.sprite != null)
			{
				return spriteRenderer.sprite;
			}
			Image image = prefab.GetComponentInChildren<Image>(true);
			if (image != null && image.sprite != null)
			{
				return image.sprite;
			}
			return null;
		}

		private Color ExtractColor(GameObject prefab, Color fallbackColor)
		{
			if (prefab == null)
			{
				return fallbackColor;
			}
			SpriteRenderer spriteRenderer = prefab.GetComponentInChildren<SpriteRenderer>(true);
			if (spriteRenderer != null)
			{
				return spriteRenderer.color;
			}
			Image image = prefab.GetComponentInChildren<Image>(true);
			if (image != null)
			{
				return image.color;
			}
			return fallbackColor;
		}

		private Sprite CreateFallbackSprite()
		{
			Rect rect = new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height);
			return Sprite.Create(Texture2D.whiteTexture, rect, new Vector2(0.5f, 0.5f), 100f);
		}
	}
}
