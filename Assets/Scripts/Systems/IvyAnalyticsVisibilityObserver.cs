using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// Reports the rendered Unity UI state of tail cards. The browser bridge
    /// combines this with document/ad visibility before reporting EndcardShown.
    /// </summary>
    public sealed class IvyAnalyticsVisibilityObserver : MonoBehaviour
    {
        private const float VisibleAlpha = 0.001f;
        private static readonly HashSet<IvyAnalyticsVisibilityObserver> VisibleObservers =
            new HashSet<IvyAnalyticsVisibilityObserver>();
        private static readonly IvyEndcardTracker Tracker = new IvyEndcardTracker();

        private readonly Vector3[] corners = new Vector3[4];
        private Graphic[] graphics;
        private Coroutine observation;
        private bool isVisible;
        private IvyPlayableAnalytics analytics;

        public static void Observe(GameObject target)
        {
            ObserveForSession(target, null);
        }

        // Allows isolated gameplay scenes to reuse the same rendered-visibility
        // checks without requiring the legacy SceneInitializer singleton.
        public static void ObserveForSession(GameObject target, IvyPlayableAnalytics analytics)
        {
            if (target == null) return;

            IvyAnalyticsVisibilityObserver observer = target.GetComponent<IvyAnalyticsVisibilityObserver>();
            if (observer == null)
            {
                observer = target.AddComponent<IvyAnalyticsVisibilityObserver>();
            }

            observer.analytics = analytics;
            observer.graphics = target.GetComponentsInChildren<Graphic>(true);
            observer.enabled = true;
        }

        private void OnEnable()
        {
            graphics = GetComponentsInChildren<Graphic>(true);
            observation = StartCoroutine(ObserveAfterActivation());
        }

        private IEnumerator ObserveAfterActivation()
        {
            // An activated hierarchy has not necessarily passed layout/rendering
            // yet. Never report the activation call itself as a visible card.
            yield return null;

            while (isActiveAndEnabled)
            {
                SetVisible(HasVisibleGraphic());
                yield return null;
            }
        }

        private bool HasVisibleGraphic()
        {
            if (!gameObject.activeInHierarchy || graphics == null) return false;

            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic != null && IsGraphicVisible(graphic)) return true;
            }

            return false;
        }

        private bool IsGraphicVisible(Graphic graphic)
        {
            if (!graphic.isActiveAndEnabled || graphic.color.a <= VisibleAlpha
                || graphic.canvasRenderer.cull || graphic.canvasRenderer.GetAlpha() <= VisibleAlpha) return false;

            Canvas canvas = graphic.canvas;
            if (canvas == null || !canvas.isActiveAndEnabled) return false;

            float alpha = graphic.color.a;
            bool inheritParentGroups = true;
            Transform ancestor = graphic.transform;
            while (ancestor != null)
            {
                Canvas ancestorCanvas = ancestor.GetComponent<Canvas>();
                if (ancestorCanvas != null && !ancestorCanvas.isActiveAndEnabled) return false;

                if (inheritParentGroups)
                {
                    foreach (CanvasGroup group in ancestor.GetComponents<CanvasGroup>())
                    {
                        if (!group.enabled) continue;
                        alpha *= group.alpha;
                        if (group.ignoreParentGroups) inheritParentGroups = false;
                    }
                    if (alpha <= VisibleAlpha) return false;
                }

                ancestor = ancestor.parent;
            }

            Canvas root = canvas.rootCanvas;
            Camera camera = null;
            Rect viewport = new Rect(0f, 0f, Screen.width, Screen.height);
            if (root.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                camera = root.worldCamera;
                // Luna's Camera stub exposes enabled but not the inherited
                // isActiveAndEnabled convenience property.
                if (camera == null || !camera.enabled || !camera.gameObject.activeInHierarchy) return false;
                if ((camera.cullingMask & (1 << graphic.gameObject.layer)) == 0) return false;
                viewport = camera.pixelRect;
            }

            // Luna's GetWorldCorners can lose its matrix when reading a UI transform.
            RectTransform rectTransform = graphic.rectTransform;
            rectTransform.GetLocalCorners(corners);
            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 worldCorner = rectTransform.TransformPoint(corners[i]);
                if (camera != null && camera.WorldToScreenPoint(worldCorner).z <= 0f) return false;
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, worldCorner);
                minX = Mathf.Min(minX, point.x);
                minY = Mathf.Min(minY, point.y);
                maxX = Mathf.Max(maxX, point.x);
                maxY = Mathf.Max(maxY, point.y);
            }

            Rect graphicRect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            Rect screen = new Rect(0f, 0f, Screen.width, Screen.height);
            return graphicRect.width > 0f && graphicRect.height > 0f
                && graphicRect.Overlaps(viewport) && graphicRect.Overlaps(screen);
        }

        private void SetVisible(bool visible)
        {
            if (analytics != null)
            {
                isVisible = visible;
                analytics.EndcardVisibilityChanged(visible);
                return;
            }
            if (isVisible != visible)
            {
                isVisible = visible;
                if (visible) VisibleObservers.Add(this);
                else VisibleObservers.Remove(this);
            }

            Tracker.ReportWhenVisible(SceneInitializer.Instance, VisibleObservers.Count > 0);
        }

        private void OnDisable()
        {
            if (observation != null)
            {
                StopCoroutine(observation);
                observation = null;
            }

            SetVisible(false);
        }

        private void OnDestroy()
        {
            SetVisible(false);
        }
    }

    // Several panels can form one endcard. Publish only changes in their
    // combined visibility, including a new scene that becomes ready later.
    internal sealed class IvyEndcardTracker
    {
        private SceneInitializer publishedTo;
        private bool publishedVisibility;

        public static void WatchEndcard(GameObject immediatePanel, Canvas delayedCanvas)
        {
            IvyAnalyticsVisibilityObserver.Observe(immediatePanel);
            if (delayedCanvas != null) IvyAnalyticsVisibilityObserver.Observe(delayedCanvas.gameObject);
        }

        public void ReportWhenVisible(SceneInitializer initializer, bool anyVisible)
        {
            if (initializer == null) return;
            if (publishedTo != initializer)
            {
                publishedTo = initializer;
                publishedVisibility = false;
            }
            if (publishedVisibility == anyVisible) return;
            publishedVisibility = anyVisible;
            if (anyVisible) IvyPlayableAnalytics.IvyEndcardShown(initializer.Analytics);
            else initializer.Analytics.EndcardVisibilityChanged(false);
        }
    }
}
