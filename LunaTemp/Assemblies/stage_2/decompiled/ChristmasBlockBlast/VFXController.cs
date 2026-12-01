using System;
using System.Collections;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
	public sealed class VFXController : MonoBehaviour
	{
		public ChristmasAssetCatalog Art;

		private readonly Sprite[] comboDigits = new Sprite[10];

		public SkeletonGraphic Spine(RectTransform parent, string asset, string animation, Vector2 position, float scale = 0.75f)
		{
			SkeletonDataAsset data = Art.Skeleton(asset);
			if (!data)
			{
				Debug.LogError("Missing original Spine asset: " + asset);
				return null;
			}
			SkeletonGraphic graphic = SkeletonGraphic.NewSkeletonGraphicGameObject(data, parent, Art.SpineMaterial);
			graphic.gameObject.name = "OriginalSpine_" + animation;
			graphic.raycastTarget = false;
			Vector2 vector3 = (graphic.rectTransform.anchorMin = (graphic.rectTransform.anchorMax = new Vector2(0f, 1f)));
			graphic.rectTransform.anchoredPosition = new Vector2(position.x, 0f - position.y);
			graphic.transform.localScale = Vector3.one * scale;
			graphic.Initialize(false);
			global::Spine.Animation animationData = graphic.Skeleton.Data.FindAnimation(animation);
			if (animationData == null)
			{
				Debug.LogError("Missing original animation: " + animation);
				UnityEngine.Object.Destroy(graphic.gameObject);
				return null;
			}
			graphic.AnimationState.SetAnimation(0, animation, false);
			UnityEngine.Object.Destroy(graphic.gameObject, animationData.Duration + 0.2f);
			return graphic;
		}

		public void PlayCombo(RectTransform parent, int level)
		{
			Spine(parent, "gameplay_combo", "in", new Vector2(330f, 499f), 1f);
			RectTransform root = GameUIController.Box("ComboArtwork", parent, new Vector2(7f, 363f), new Vector2(651f, 272f));
			UnityEngine.Object.Destroy(root.gameObject, 1.35f);
			RectTransform word = GameUIController.Box("ComboWord", root, new Vector2(327f, 136f), new Vector2(392f, 125f));
			word.pivot = new Vector2(0.6301563f, 0.5f);
			Image image = word.gameObject.AddComponent<Image>();
			image.sprite = Art.Sprite("combo_txt_material_4054");
			image.raycastTarget = false;
			RectTransform number = GameUIController.Box("ComboNumber", root, new Vector2(440f, 42f), new Vector2(242f, 188f));
			string text = level.ToString();
			for (int i = 0; i < text.Length; i++)
			{
				int digit = text[i] - 48;
				if (!comboDigits[digit])
				{
					Texture2D texture = Art.Sprite("combo_fnt_material_4054").texture;
					comboDigits[digit] = Sprite.Create(texture, new Rect(digit * 150, 0f, 150f, 150f), new Vector2(0.5f, 0.5f), 100f);
				}
				RectTransform rect = GameUIController.Box("ComboDigit_" + digit, number, new Vector2(i * 104, 0f), new Vector2(188f, 188f));
				Image glyph = rect.gameObject.AddComponent<Image>();
				glyph.sprite = comboDigits[digit];
				glyph.raycastTarget = false;
			}
			StartCoroutine(AnimateCombo(root, word, number));
		}

		private IEnumerator AnimateCombo(RectTransform root, RectTransform word, RectTransform number)
		{
			Vector3 vector2 = (word.localScale = (number.localScale = Vector3.zero));
			for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
			{
				if (!root)
				{
					yield break;
				}
				float p = t / 0.3f - 1f;
				float scale = 1f + 2.70158f * p * p * p + 1.70158f * p * p;
				vector2 = (word.localScale = (number.localScale = Vector3.one * scale));
				yield return null;
			}
			if (!root)
			{
				yield break;
			}
			vector2 = (word.localScale = (number.localScale = Vector3.one));
			yield return new WaitForSecondsRealtime(0.55f);
			for (float t2 = 0f; t2 < 0.3f; t2 += Time.unscaledDeltaTime)
			{
				if (!root)
				{
					yield break;
				}
				float scale2 = 0.5f + 0.5f * Mathf.Cos(t2 / 0.3f * 3.14159265f);
				vector2 = (word.localScale = (number.localScale = Vector3.one * scale2));
				yield return null;
			}
			if ((bool)root)
			{
				UnityEngine.Object.Destroy(root.gameObject);
			}
		}

		public IEnumerator Bounce(Transform target, float magnitude = 1.13f, float duration = 0.32f, Func<Vector3> desiredBase = null)
		{
			if (!target)
			{
				yield break;
			}
			Vector3 basis = target.localScale;
			for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
			{
				if (!target)
				{
					yield break;
				}
				target.localScale = (desiredBase?.Invoke() ?? basis) * (1f + (magnitude - 1f) * Mathf.Sin(3.14159265f * time / duration));
				yield return null;
			}
			if ((bool)target)
			{
				target.localScale = desiredBase?.Invoke() ?? basis;
			}
		}

		private void OnDestroy()
		{
			Sprite[] array = comboDigits;
			foreach (Sprite digit in array)
			{
				if ((bool)digit)
				{
					UnityEngine.Object.Destroy(digit);
				}
			}
		}
	}
}
