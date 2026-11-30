using System.Collections;
using UnityEngine;
using BlockPuzzle.Views;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 通用 Canvas 激活反馈播放器
    /// 监听指定事件后激活 Panel 和 Canvas
    /// </summary>
    public class CanvasActivateFeedbackPlayer : FeedbackPlayer
    {
        [Header("UI 引用")]
        [Tooltip("事件触发时立即显示的 Panel")]
        [SerializeField] private GameObject immediatePanel;
        
        [Tooltip("延迟后显示的 Canvas")]
        [SerializeField] private Canvas delayedCanvas;
        
        [Header("延迟设置")]
        [Tooltip("显示 Canvas 前的等待时间（秒）")]
        [SerializeField] private float canvasDelay = 1.5f;
        
        private Coroutine activeCoroutine;

        /// <summary>
        /// Raised after the configured immediate-panel sequence has finished
        /// waiting, immediately before the delayed Canvas is activated.
        /// </summary>
        public event System.Action SequenceCompleted;

        public float SequenceDelay => Mathf.Max(0f, canvasDelay);
        
        private void Awake()
        {
            EnsureDelayedCanvasIsTopmost();

            if (immediatePanel != null)
                immediatePanel.SetActive(false);
            
            if (delayedCanvas != null)
                delayedCanvas.gameObject.SetActive(false);

            IvyEndcardTracker.WatchEndcard(immediatePanel, delayedCanvas);
        }
        
        public override void Play(FeedbackContext context)
        {
            if (context == null || context.EventType != triggerEvent) return;
            
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
            
            activeCoroutine = StartCoroutine(ShowSequence());
        }
        
        private IEnumerator ShowSequence()
        {
            IvyEndcardTracker.WatchEndcard(immediatePanel, delayedCanvas);
            if (immediatePanel != null)
                immediatePanel.SetActive(true);
            
            yield return new WaitForSeconds(canvasDelay);

            // Let ChallengeLevel run its transition before the terminal Canvas
            // is activated. Ordinary scenes keep the same Canvas activation.
            SequenceCompleted?.Invoke();
            
            if (delayedCanvas != null)
            {
                EnsureDelayedCanvasIsTopmost();
                delayedCanvas.gameObject.SetActive(true);
            }
            
            activeCoroutine = null;
        }
        
        public void Reset()
        {
            if (activeCoroutine != null)
            {
                StopCoroutine(activeCoroutine);
                activeCoroutine = null;
            }
            
            if (immediatePanel != null)
                immediatePanel.SetActive(false);
            
            if (delayedCanvas != null)
                delayedCanvas.gameObject.SetActive(false);
        }
        
        private void OnDestroy()
        {
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
        }

        private void EnsureDelayedCanvasIsTopmost()
        {
            if (delayedCanvas == null)
            {
                return;
            }

            delayedCanvas.overrideSorting = true;
            delayedCanvas.sortingOrder = GameplaySortingOrders.EndCard;
        }
    }
}
