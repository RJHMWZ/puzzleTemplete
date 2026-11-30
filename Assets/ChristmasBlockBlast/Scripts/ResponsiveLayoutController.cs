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
        private void LateUpdate()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var viewport = View.ViewportSize;
            if (size == lastSize && lastSafe == Screen.safeArea && viewport == lastViewport) return;
            lastSize = size; lastSafe = Screen.safeArea; lastViewport = viewport;
            View.ApplyLayout(lastSafe, true);
        }
    }
}
