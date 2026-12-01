using System;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class OrientationDetector : MonoBehaviour
	{
		private int lastScreenWidth;

		private int lastScreenHeight;

		private bool isInitialized;

		public ScreenOrientationType CurrentOrientation { get; private set; }

		public event Action<ScreenOrientationType> OnOrientationChanged;

		public static ScreenOrientationType DetectOrientation(int width, int height)
		{
			return (width <= height) ? ScreenOrientationType.Portrait : ScreenOrientationType.Landscape;
		}

		public void Initialize()
		{
			lastScreenWidth = Screen.width;
			lastScreenHeight = Screen.height;
			CurrentOrientation = DetectOrientation(lastScreenWidth, lastScreenHeight);
			isInitialized = true;
		}

		public void CheckForOrientationChange()
		{
			if (!isInitialized)
			{
				return;
			}
			int currentWidth = Screen.width;
			int currentHeight = Screen.height;
			if (currentWidth != lastScreenWidth || currentHeight != lastScreenHeight)
			{
				lastScreenWidth = currentWidth;
				lastScreenHeight = currentHeight;
				ScreenOrientationType newOrientation = DetectOrientation(currentWidth, currentHeight);
				if (newOrientation != CurrentOrientation)
				{
					CurrentOrientation = newOrientation;
					this.OnOrientationChanged?.Invoke(newOrientation);
				}
			}
		}
	}
}
