using UnityEngine;

namespace ChristmasBlockBlast
{
	public sealed class ResponsiveLayoutController : MonoBehaviour
	{
		public GameUIController View;

		private Vector2Int lastSize;

		private Rect lastSafe;

		private Vector2 lastViewport;

		private Rect lastRender;

		private bool applying;

		private void OnEnable()
		{
			Canvas.willRenderCanvases += Refresh;
		}

		private void OnDisable()
		{
			Canvas.willRenderCanvases -= Refresh;
		}

		private void LateUpdate()
		{
			Refresh();
		}

		private void Refresh()
		{
			if (applying || !View || !View.Root)
			{
				return;
			}
			Vector2Int size = new Vector2Int(Screen.width, Screen.height);
			Vector2 viewport = View.ViewportSize;
			Rect render = View.Root.GetComponentInParent<Canvas>().pixelRect;
			if (viewport.x <= 0f || viewport.y <= 0f || (size == lastSize && lastSafe == Screen.safeArea && viewport == lastViewport && render == lastRender))
			{
				return;
			}
			lastSize = size;
			lastSafe = Screen.safeArea;
			lastViewport = viewport;
			lastRender = render;
			applying = true;
			try
			{
				View.ApplyLayout(lastSafe, true);
			}
			finally
			{
				applying = false;
			}
		}
	}
}
