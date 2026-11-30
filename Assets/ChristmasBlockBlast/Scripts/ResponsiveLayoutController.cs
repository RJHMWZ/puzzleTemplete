using UnityEngine;

namespace ChristmasBlockBlast
{
    // Uniformly scales the original coordinate space inside the safe area.
    // Only presentation transforms change on orientation changes; model stays alive.
    public sealed class ResponsiveLayoutController : MonoBehaviour
    {
        public GameUIController View;
        private Vector2Int lastSize;
        private Rect lastSafe;
        private Vector2 lastViewport;
        private Rect lastRender;
        private bool applying;
        private void OnEnable() { Canvas.willRenderCanvases += Refresh; }
        private void OnDisable() { Canvas.willRenderCanvases -= Refresh; }
        private void LateUpdate()
        {
            Refresh();
        }
        private void Refresh()
        {
            if (applying || !View || !View.Root) return;
            var size = new Vector2Int(Screen.width, Screen.height);
            var viewport = View.ViewportSize;
            var render = View.Root.GetComponentInParent<Canvas>().pixelRect;
            if (viewport.x <= 0 || viewport.y <= 0) return;
            if (size == lastSize && lastSafe == Screen.safeArea && viewport == lastViewport && render == lastRender) return;
            lastSize = size; lastSafe = Screen.safeArea; lastViewport = viewport; lastRender = render;
            applying = true;
            try { View.ApplyLayout(lastSafe, true); }
            finally { applying = false; }
        }
    }
}
