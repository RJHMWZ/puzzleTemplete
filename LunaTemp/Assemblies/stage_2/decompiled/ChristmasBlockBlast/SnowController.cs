using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
	public sealed class SnowController : MonoBehaviour
	{
		private sealed class Flake
		{
			public RectTransform Rect;

			public float BaseX;

			public float Y;

			public float Speed;

			public float SwayAmplitude;

			public float SwayFrequency;

			public float Phase;

			public float Rotation;

			public bool Temporary;
		}

		private readonly List<Flake> active = new List<Flake>();

		private readonly Queue<Flake> pool = new Queue<Flake>();

		private RectTransform layer;

		private RectTransform design;

		private Sprite sprite;

		private Vector2 size;

		public void Initialize(RectTransform parent, Sprite snowflake)
		{
			if (design == parent && (bool)layer)
			{
				return;
			}
			design = parent;
			sprite = snowflake;
			layer = parent.Find("SnowLayer") as RectTransform;
			if (!layer)
			{
				layer = GameUIController.Box("SnowLayer", parent, Vector2.zero, parent.rect.size);
			}
			foreach (RectTransform child in layer)
			{
				pool.Enqueue(new Flake
				{
					Rect = child
				});
			}
			Resize();
		}

		private Flake Obtain(bool temporary, bool above)
		{
			Flake flake;
			if (pool.Count > 0)
			{
				flake = pool.Dequeue();
			}
			else
			{
				RectTransform rect = GameUIController.Box("Snowflake", layer, Vector2.zero, new Vector2(8f, 8f));
				rect.pivot = new Vector2(0.5f, 0.5f);
				Image image = rect.gameObject.AddComponent<Image>();
				image.sprite = sprite;
				image.raycastTarget = false;
				flake = new Flake
				{
					Rect = rect
				};
			}
			Reset(flake, temporary, above);
			active.Add(flake);
			return flake;
		}

		private void Reset(Flake f, bool temporary, bool above)
		{
			float s = 8f + 12f * UnityEngine.Random.value;
			f.Rect.gameObject.SetActive(true);
			f.Rect.sizeDelta = new Vector2(s, s);
			f.Rect.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.45f + 0.45f * UnityEngine.Random.value);
			f.Rect.localEulerAngles = new Vector3(0f, 0f, 360f * UnityEngine.Random.value);
			f.Temporary = temporary;
			f.BaseX = UnityEngine.Random.value * size.x;
			f.Y = (temporary ? (0f - s - UnityEngine.Random.value * size.y * 0.15f) : (above ? (0f - s) : (UnityEngine.Random.value * size.y)));
			f.Speed = (temporary ? (200f + 180f * UnityEngine.Random.value) : (40f + 70f * UnityEngine.Random.value));
			f.SwayAmplitude = 8f + 18f * UnityEngine.Random.value;
			f.SwayFrequency = 0.6f + UnityEngine.Random.value;
			f.Phase = UnityEngine.Random.value * 3.14159265f * 2f;
			f.Rotation = -30f + 60f * UnityEngine.Random.value;
		}

		private void Recycle(int index)
		{
			Flake f = active[index];
			active.RemoveAt(index);
			f.Rect.gameObject.SetActive(false);
			pool.Enqueue(f);
		}

		private void Resize()
		{
			size = design.rect.size;
			layer.sizeDelta = size;
			int count = Mathf.Clamp(Mathf.RoundToInt(size.x * size.y * 40f / 921600f), 18, 72);
			int regular;
			for (regular = active.FindAll((Flake f) => !f.Temporary).Count; regular < count; regular++)
			{
				Obtain(false, false);
			}
			int i = active.Count - 1;
			while (i >= 0 && regular > count)
			{
				if (!active[i].Temporary)
				{
					Recycle(i);
					regular--;
				}
				i--;
			}
			foreach (Flake f2 in active)
			{
				if (f2.BaseX > size.x)
				{
					f2.BaseX = UnityEngine.Random.value * size.x;
				}
			}
		}

		public void Burst(int lines)
		{
			int count = Mathf.Min(Mathf.RoundToInt((float)(5 * lines) * ((lines >= 3) ? 1.5f : 1f)), 200 - active.FindAll((Flake f) => f.Temporary).Count);
			for (int i = 0; i < count; i++)
			{
				Obtain(true, true);
			}
		}

		private void Update()
		{
			if (!design)
			{
				return;
			}
			if (size != design.rect.size)
			{
				Resize();
			}
			float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
			for (int i = active.Count - 1; i >= 0; i--)
			{
				Flake f = active[i];
				f.Y += f.Speed * delta;
				f.Phase += f.SwayFrequency * delta;
				f.Rect.anchoredPosition = new Vector2(f.BaseX + Mathf.Sin(f.Phase) * f.SwayAmplitude, 0f - f.Y);
				f.Rect.Rotate(0f, 0f, f.Rotation * delta);
				if (!(f.Y - f.Rect.rect.height / 2f <= size.y))
				{
					if (f.Temporary)
					{
						Recycle(i);
					}
					else
					{
						Reset(f, false, true);
					}
				}
			}
		}
	}
}
