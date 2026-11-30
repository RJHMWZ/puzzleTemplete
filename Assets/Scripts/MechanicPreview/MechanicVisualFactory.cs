using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public static class MechanicVisualFactory
    {
        private static Sprite fallbackSprite;

        public static Sprite GetSprite(MechanicBlock block)
        {
            return GetSprite(null, block, MechanicVisualPurpose.Board);
        }

        public static Sprite GetSprite(MechanicVisualRegistry registry, MechanicBlock block, MechanicVisualPurpose purpose = MechanicVisualPurpose.Board)
        {
            if (block == null)
            {
                return null;
            }

            Sprite boundSprite = MechanicVisualResolver.GetSprite(registry, block, purpose);
            if (boundSprite != null)
            {
                return boundSprite;
            }

            var def = MechanicBlockDefs.Get(block.type, block.variant);
            if (!string.IsNullOrEmpty(def.spriteKey))
            {
                var sprite = Resources.Load<Sprite>(def.spriteKey);
                if (sprite != null)
                {
                    return sprite;
                }
            }

            return GetFallbackSprite();
        }

        public static Color GetTint(MechanicBlock block)
        {
            if (block == null)
            {
                return Color.white;
            }

            switch (block.type)
            {
                case MechanicBlockTypes.Curtain:
                    return Color.white;
                    //return Color.Lerp(Color.white, VariantColor(block.color), 0.55f);
                case MechanicBlockTypes.Ice:
                    return new Color(0.65f, 0.9f, 1f, 0.82f);
                case MechanicBlockTypes.Gopher:
                    return new Color(0.75f, 0.55f, 0.35f, 0.9f);
                default:
                    return Color.white;
            }
        }

        public static Color VariantColor(int variant)
        {
            switch (variant)
            {
                case 1: return new Color(0.95f, 0.18f, 0.22f);
                case 2: return new Color(1f, 0.8f, 0.18f);
                case 3: return new Color(0.2f, 0.45f, 1f);
                case 4: return new Color(0.24f, 0.78f, 0.32f);
                case 5: return new Color(1f, 0.52f, 0.18f);
                case 6: return new Color(0.62f, 0.28f, 0.95f);
                case 7: return new Color(0.3f, 0.86f, 1f);
                default: return Color.white;
            }
        }

        public static Sprite GetFallbackSprite()
        {
            if (fallbackSprite != null)
            {
                return fallbackSprite;
            }

            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            fallbackSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return fallbackSprite;
        }
    }
}
