using UnityEngine;

namespace ChristmasBlockBlast
{
    // Values/formulas from Laya Stage fixedauto, he.layoutPortrait/Landscape and
    // Widget.resetLayoutX/Y in the extracted reference. No gameplay data lives here.
    public readonly struct ReferenceLayout
    {
        public readonly Vector2 StageSize, RootSize;
        public readonly float StageScale, GameplayScale, TotalScale;
        public readonly bool Landscape;
        public const float LandscapeWidth = 353 + 120 + 660 + 120 + 198;
        public const float LeftCenter = 353 / 2f - LandscapeWidth / 2f + 24;
        public const float TrayCenter = LandscapeWidth / 2f - 198 / 2f - 100;
        public const float ScoreAnchorY = .6512141280353201f;
        public float TimerCenterY => 36 - (ScoreAnchorY - .5f) * 453 * .77f;
        public float HighestCenterY => TimerCenterY - (102 * .5f * .5f + 40 + 453 * .77f * .5f);
        public float ScoreCenterY => Mathf.Min(TimerCenterY + (102 * .5f * .5f + 40 + 453 * .77f * .5f), 330 - 453 * .77f * .5f);
        public float WarehouseCenterY => Mathf.Min(ScoreCenterY + 65, 330 - 296 * .7f * .5f);

        public ReferenceLayout(Vector2 available)
        {
            available = Vector2.Max(available, Vector2.one);
            StageScale = Mathf.Min(available.x / 720, available.y / 1280);
            StageSize = available / StageScale;
            Landscape = available.x >= available.y;
            GameplayScale = Landscape ? Mathf.Min((StageSize.y - 160) / 660, StageSize.x / LandscapeWidth) : 1;
            RootSize = StageSize / GameplayScale;
            TotalScale = StageScale * GameplayScale;
        }
        public static bool ValidSafeArea(Vector2 screen, Rect renderPixels, Rect safe)
        {
            const float tolerance = 1;
            return screen.x > 0 && screen.y > 0 && safe.width > 0 && safe.height > 0
                && Mathf.Abs(screen.x - renderPixels.width) <= tolerance && Mathf.Abs(screen.y - renderPixels.height) <= tolerance
                && safe.xMin >= -tolerance && safe.yMin >= -tolerance
                && safe.xMax <= screen.x + tolerance && safe.yMax <= screen.y + tolerance;
        }
        public static Rect CanvasSafeArea(Vector2 canvasUnits, Rect renderPixels, Vector2 screen, Rect reported)
        {
            if (!ValidSafeArea(screen, renderPixels, reported)) return new Rect(Vector2.zero, canvasUnits);
            return new Rect(reported.x / screen.x * canvasUnits.x, reported.y / screen.y * canvasUnits.y,
                reported.width / screen.x * canvasUnits.x, reported.height / screen.y * canvasUnits.y);
        }
        public static void CenterNode(RectTransform node, Vector2 parentSize, Vector2 size, Vector2 scale,
            Vector2 sourceAnchor, Vector2 centerOffset)
        {
            node.anchorMin = node.anchorMax = new Vector2(0, 1);
            node.pivot = new Vector2(sourceAnchor.x, 1 - sourceAnchor.y);
            node.sizeDelta = size; node.localScale = new Vector3(scale.x, scale.y, 1);
            float x = parentSize.x / 2 + centerOffset.x + (sourceAnchor.x - .5f) * size.x * scale.x;
            float y = parentSize.y / 2 + centerOffset.y + (sourceAnchor.y - .5f) * size.y * scale.y;
            node.anchoredPosition = new Vector2(Mathf.Floor(x + .5f), -Mathf.Floor(y + .5f));
        }
    }
}
