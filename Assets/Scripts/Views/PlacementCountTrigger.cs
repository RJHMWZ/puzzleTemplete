using UnityEngine;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// 消除计数触发器 - 当棋盘消除指定次数后，玩家下一次点击时触发显示Canvas
    /// 独立脚本，不影响其他代码
    /// </summary>
    public class PlacementCountTrigger : MonoBehaviour
    {
        [Header("触发设置")]
        [Tooltip("触发显示的消除次数（第N次消除后，下一次点击时触发）")]
        [SerializeField] private int triggerAfterClearCount = 3;
        
        [Header("Canvas设置")]
        [Tooltip("要显示的Canvas")]
        [SerializeField] private Canvas targetCanvas;
        
        [Tooltip("是否只触发一次")]
        [SerializeField] private bool triggerOnce = true;
        
        // 内部状态
        private int clearCount;
        private bool waitingForClick;
        private bool hasTriggered;
        private IEventBus eventBus;

        private void Start()
        {
            // 初始隐藏Canvas
            if (targetCanvas != null)
            {
                targetCanvas.gameObject.SetActive(false);
            }
            
            // 获取事件总线
            if (SceneInitializer.Instance != null)
            {
                eventBus = SceneInitializer.Instance.EventBus;
            }
            
            if (eventBus != null)
            {
                eventBus.Subscribe<LinesClearedEvent>(OnLinesCleared);
            }
        }

        private void OnDestroy()
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<LinesClearedEvent>(OnLinesCleared);
            }
        }

        private void Update()
        {
            if (!waitingForClick) return;
            if (triggerOnce && hasTriggered) return;
            
            // 检测点击
            if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
            {
                ShowCanvas();
                waitingForClick = false;
                hasTriggered = true;
            }
        }

        private void OnLinesCleared(LinesClearedEvent evt)
        {
            if (triggerOnce && hasTriggered) return;
            
            clearCount++;
            
            // 当完成指定次数消除后，等待下一次点击
            if (clearCount == triggerAfterClearCount)
            {
                waitingForClick = true;
            }
        }

        private void ShowCanvas()
        {
            if (targetCanvas != null)
            {
                targetCanvas.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// 隐藏Canvas（可由按钮调用）
        /// </summary>
        public void HideCanvas()
        {
            if (targetCanvas != null)
            {
                targetCanvas.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 重置计数器
        /// </summary>
        public void ResetCount()
        {
            clearCount = 0;
            waitingForClick = false;
            hasTriggered = false;
        }
    }
}
