using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Spine.Unity;

namespace ChristmasBlockBlast
{
    public sealed class VFXController : MonoBehaviour
    {
        public ChristmasAssetCatalog Art;
        private readonly Sprite[] comboDigits = new Sprite[10];
        public SkeletonGraphic Spine(RectTransform parent, string asset, string animation, Vector2 position, float scale = .75f)
        {
            var data = Art.Skeleton(asset);
            if (!data) { Debug.LogError("Missing original Spine asset: " + asset); return null; }
            var graphic = SkeletonGraphic.NewSkeletonGraphicGameObject(data, parent, Art.SpineMaterial);
            graphic.name = "OriginalSpine_" + animation;
            graphic.raycastTarget = false;
            graphic.rectTransform.anchorMin = graphic.rectTransform.anchorMax = new Vector2(0, 1);
            graphic.rectTransform.anchoredPosition = new Vector2(position.x, -position.y);
            graphic.transform.localScale = Vector3.one * scale;
            graphic.Initialize(false);
            var animationData = graphic.Skeleton.Data.FindAnimation(animation);
            if (animationData == null) { Debug.LogError("Missing original animation: " + animation); Destroy(graphic.gameObject); return null; }
            graphic.AnimationState.SetAnimation(0, animation, false);
            Destroy(graphic.gameObject, animationData.Duration + .2f);
            return graphic;
        }
        public void PlayCombo(RectTransform parent, int level)
        {
            Spine(parent, "gameplay_combo", "in", new Vector2(330, 499), 1);
            var root = GameUIController.Box("ComboArtwork", parent, new Vector2(7, 363), new Vector2(651, 272));
            var word = GameUIController.Box("ComboWord", root, new Vector2(327, 136), new Vector2(392, 125));
            word.pivot = new Vector2(.63015625f, .5f);
            var image = word.gameObject.AddComponent<Image>(); image.sprite = Art.Sprite("combo_txt_material_4054"); image.raycastTarget = false;
            var number = GameUIController.Box("ComboNumber", root, new Vector2(440, 42), new Vector2(242, 188));
            string text = level.ToString();
            for (int i = 0; i < text.Length; i++)
            {
                int digit = text[i] - '0';
                if (!comboDigits[digit])
                {
                    var texture = Art.Sprite("combo_fnt_material_4054").texture;
                    comboDigits[digit] = Sprite.Create(texture, new Rect(digit * 150, 0, 150, 150), new Vector2(.5f, .5f), 100);
                    comboDigits[digit].name = "ComboDigit_" + digit;
                }
                var rect = GameUIController.Box("ComboDigit_" + digit, number, new Vector2(i * 104, 0), new Vector2(188, 188));
                var glyph = rect.gameObject.AddComponent<Image>(); glyph.sprite = comboDigits[digit]; glyph.raycastTarget = false;
            }
            StartCoroutine(AnimateCombo(root, word, number));
        }
        private IEnumerator AnimateCombo(RectTransform root, RectTransform word, RectTransform number)
        {
            word.localScale = number.localScale = Vector3.zero;
            for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
            {
                if (!root) yield break;
                float p = t / .3f - 1, scale = 1 + 2.70158f * p * p * p + 1.70158f * p * p;
                word.localScale = number.localScale = Vector3.one * scale; yield return null;
            }
            if (!root) yield break;
            word.localScale = number.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(.55f);
            for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
            {
                if (!root) yield break;
                float scale = .5f + .5f * Mathf.Cos(t / .3f * Mathf.PI);
                word.localScale = number.localScale = Vector3.one * scale; yield return null;
            }
            if (root) Destroy(root.gameObject);
        }
        public IEnumerator Bounce(Transform target, float magnitude = 1.13f, float duration = .32f, System.Func<Vector3> desiredBase = null)
        {
            if (!target) yield break;
            Vector3 basis = target.localScale;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                if (!target) yield break;
                target.localScale = (desiredBase == null ? basis : desiredBase()) * (1 + (magnitude - 1) * Mathf.Sin(Mathf.PI * time / duration));
                yield return null;
            }
            if (target) target.localScale = desiredBase == null ? basis : desiredBase();
        }
        private void OnDestroy() { foreach (var digit in comboDigits) if (digit) Destroy(digit); }
    }
}
