using UnityEngine;

namespace BlockPuzzle.Systems
{
	internal sealed class IvyEndcardTracker
	{
		private SceneInitializer publishedTo;

		private bool publishedVisibility;

		public static void WatchEndcard(GameObject immediatePanel, Canvas delayedCanvas)
		{
			IvyAnalyticsVisibilityObserver.Observe(immediatePanel);
			if (delayedCanvas != null)
			{
				IvyAnalyticsVisibilityObserver.Observe(delayedCanvas.gameObject);
			}
		}

		public void ReportWhenVisible(SceneInitializer initializer, bool anyVisible)
		{
			if (initializer == null)
			{
				return;
			}
			if (publishedTo != initializer)
			{
				publishedTo = initializer;
				publishedVisibility = false;
			}
			if (publishedVisibility != anyVisible)
			{
				publishedVisibility = anyVisible;
				if (anyVisible)
				{
					IvyPlayableAnalytics.IvyEndcardShown(initializer.Analytics);
				}
				else
				{
					initializer.Analytics.EndcardVisibilityChanged(false);
				}
			}
		}
	}
}
