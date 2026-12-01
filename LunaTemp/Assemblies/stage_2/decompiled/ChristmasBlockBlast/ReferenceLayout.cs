using System.Runtime.CompilerServices;
using UnityEngine;

namespace ChristmasBlockBlast
{
	[IsReadOnly]
	public struct ReferenceLayout
	{
		public readonly Vector2 StageSize;

		public readonly Vector2 RootSize;

		public readonly float StageScale;

		public readonly float GameplayScale;

		public readonly float TotalScale;

		public readonly bool Landscape;

		public const float LandscapeWidth = 1451f;

		public const float LeftCenter = -525f;

		public const float TrayCenter = 526.5f;

		public const float ScoreAnchorY = 0.6512141f;

		public float TimerCenterY => -16.744999f;

		public float HighestCenterY => TimerCenterY - 239.905f;

		public float ScoreCenterY => Mathf.Min(TimerCenterY + 239.905f, 155.595f);

		public float WarehouseCenterY => Mathf.Min(ScoreCenterY + 65f, 226.4f);

		public ReferenceLayout(Vector2 available)
		{
			available = Vector2.Max(available, Vector2.one);
			StageScale = Mathf.Min(available.x / 720f, available.y / 1280f);
			StageSize = available / StageScale;
			Landscape = available.x >= available.y;
			GameplayScale = (Landscape ? Mathf.Min((StageSize.y - 160f) / 660f, StageSize.x / 1451f) : 1f);
			RootSize = StageSize / GameplayScale;
			TotalScale = StageScale * GameplayScale;
		}

		public static bool ValidSafeArea(Vector2 screen, Rect renderPixels, Rect safe)
		{
			return screen.x > 0f && screen.y > 0f && safe.width > 0f && safe.height > 0f && Mathf.Abs(screen.x - renderPixels.width) <= 1f && Mathf.Abs(screen.y - renderPixels.height) <= 1f && safe.xMin >= -1f && safe.yMin >= -1f && safe.xMax <= screen.x + 1f && safe.yMax <= screen.y + 1f;
		}

		public static Rect CanvasSafeArea(Vector2 canvasUnits, Rect renderPixels, Vector2 screen, Rect reported)
		{
			if (!ValidSafeArea(screen, renderPixels, reported))
			{
				return new Rect(Vector2.zero, canvasUnits);
			}
			return new Rect(reported.x / screen.x * canvasUnits.x, reported.y / screen.y * canvasUnits.y, reported.width / screen.x * canvasUnits.x, reported.height / screen.y * canvasUnits.y);
		}

		public static void CenterNode(RectTransform node, Vector2 parentSize, Vector2 size, Vector2 scale, Vector2 sourceAnchor, Vector2 centerOffset)
		{
			Vector2 vector3 = (node.anchorMin = (node.anchorMax = new Vector2(0f, 1f)));
			node.pivot = new Vector2(sourceAnchor.x, 1f - sourceAnchor.y);
			node.sizeDelta = size;
			node.localScale = new Vector3(scale.x, scale.y, 1f);
			float x = parentSize.x / 2f + centerOffset.x + (sourceAnchor.x - 0.5f) * size.x * scale.x;
			float y = parentSize.y / 2f + centerOffset.y + (sourceAnchor.y - 0.5f) * size.y * scale.y;
			node.anchoredPosition = new Vector2(Mathf.Floor(x + 0.5f), 0f - Mathf.Floor(y + 0.5f));
		}
	}
}
