using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
    // Values and lifecycle ported from reference we (SnowLayer).
    public sealed class SnowController : MonoBehaviour
    {
        private sealed class Flake
        {
            public RectTransform Rect;
            public float BaseX, Y, Speed, SwayAmplitude, SwayFrequency, Phase, Rotation;
            public bool Temporary;
        }
        private readonly List<Flake> active = new List<Flake>();
        private readonly Queue<Flake> pool = new Queue<Flake>();
        private RectTransform layer, design;
        private Sprite sprite;
        private Vector2 size;
        public void Initialize(RectTransform parent, Sprite snowflake)
        {
            if (design == parent && layer) return;
            design = parent; sprite = snowflake;
            layer = parent.Find("SnowLayer") as RectTransform;
            if (!layer) layer = GameUIController.Box("SnowLayer", parent, Vector2.zero, parent.rect.size);
            foreach (RectTransform child in layer)
                pool.Enqueue(new Flake { Rect = child });
            Resize();
        }
        private Flake Obtain(bool temporary, bool above)
        {
            Flake flake;
            if (pool.Count > 0) flake = pool.Dequeue();
            else
            {
                var rect = GameUIController.Box("Snowflake", layer, Vector2.zero, new Vector2(8, 8)); rect.pivot = new Vector2(.5f, .5f);
                var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
                flake = new Flake { Rect = rect };
            }
            Reset(flake, temporary, above); active.Add(flake); return flake;
        }
        private void Reset(Flake f, bool temporary, bool above)
        {
            float s = 8 + 12 * Random.value;
            f.Rect.gameObject.SetActive(true); f.Rect.sizeDelta = new Vector2(s, s);
            f.Rect.GetComponent<Image>().color = new Color(1, 1, 1, .45f + .45f * Random.value);
            f.Rect.localEulerAngles = new Vector3(0, 0, 360 * Random.value);
            f.Temporary = temporary; f.BaseX = Random.value * size.x;
            f.Y = temporary ? -s - Random.value * size.y * .15f : above ? -s : Random.value * size.y;
            f.Speed = temporary ? 200 + 180 * Random.value : 40 + 70 * Random.value;
            f.SwayAmplitude = 8 + 18 * Random.value; f.SwayFrequency = .6f + Random.value;
            f.Phase = Random.value * Mathf.PI * 2; f.Rotation = -30 + 60 * Random.value;
        }
        private void Recycle(int index)
        {
            var f = active[index]; active.RemoveAt(index); f.Rect.gameObject.SetActive(false); pool.Enqueue(f);
        }
        private void Resize()
        {
            size = design.rect.size; layer.sizeDelta = size;
            int count = Mathf.Clamp(Mathf.RoundToInt(size.x * size.y * 40 / 921600), 18, 72);
            int regular = active.FindAll(f => !f.Temporary).Count;
            while (regular < count) { Obtain(false, false); regular++; }
            for (int i = active.Count - 1; i >= 0 && regular > count; i--) if (!active[i].Temporary) { Recycle(i); regular--; }
            foreach (var f in active) if (f.BaseX > size.x) f.BaseX = Random.value * size.x;
        }
        public void Burst(int lines)
        {
            int count = Mathf.Min(Mathf.RoundToInt(5 * lines * (lines >= 3 ? 1.5f : 1)), 200 - active.FindAll(f => f.Temporary).Count);
            for (int i = 0; i < count; i++) Obtain(true, true);
        }
        private void Update()
        {
            if (!design) return;
            if (size != design.rect.size) Resize();
            float delta = Mathf.Min(Time.unscaledDeltaTime, .05f);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var f = active[i]; f.Y += f.Speed * delta; f.Phase += f.SwayFrequency * delta;
                f.Rect.anchoredPosition = new Vector2(f.BaseX + Mathf.Sin(f.Phase) * f.SwayAmplitude, -f.Y);
                f.Rect.Rotate(0, 0, f.Rotation * delta);
                if (f.Y - f.Rect.rect.height / 2 <= size.y) continue;
                if (f.Temporary) Recycle(i); else Reset(f, false, true);
            }
        }
    }
}
