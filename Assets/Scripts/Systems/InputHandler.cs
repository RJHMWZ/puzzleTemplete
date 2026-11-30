using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// InputHandler - 输入处理器
    /// 使用旧版 Input 类处理输入（Playworks兼容）
    /// 实现点击和拖动检测
    /// </summary>
    public class InputHandler : MonoBehaviour
    {
        [Header("设置")]
        [SerializeField] private float dragThreshold = 5f;
        [SerializeField] private float rotateDoubleTapTime = 0.3f;
        [SerializeField] private Camera gameCamera;

        // 输入状态
        private bool isPointerDown;
        private bool isDragging;
        private Vector3 pointerDownPosition;
        private Vector3 lastPointerPosition;
        private float lastTapTime;

        // 事件总线
        private IEventBus eventBus;

        // 委托定义
        public delegate void PointerDownHandler(Vector3 worldPosition);
        public delegate void PointerUpHandler(Vector3 worldPosition);
        public delegate void PointerDragHandler(Vector3 worldPosition, Vector3 delta);
        public delegate void PointerClickHandler(Vector3 worldPosition);
        public delegate void DoubleTapHandler(Vector3 worldPosition);

        // 事件
        public event PointerDownHandler OnPointerDown;
        public event PointerUpHandler OnPointerUp;
        public event PointerDragHandler OnPointerDrag;
        public event PointerClickHandler OnPointerClick;
        public event DoubleTapHandler OnDoubleTap;

        /// <summary>
        /// 是否正在拖动
        /// </summary>
        public bool IsDragging => isDragging;

        /// <summary>
        /// 是否按下
        /// </summary>
        public bool IsPointerDown => isPointerDown;

        private void Awake()
        {
            if (gameCamera == null)
            {
                gameCamera = Camera.main;
            }
        }

        /// <summary>
        /// 初始化输入处理器
        /// </summary>
        public void Initialize(IEventBus eventBus)
        {
            this.eventBus = eventBus;
        }

        private void Update()
        {
            HandleInput();
        }

        /// <summary>
        /// 处理输入
        /// </summary>
        private void HandleInput()
        {
            // 优先处理触摸输入（移动设备）
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        HandlePointerDown(touch.position);
                        break;
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        if (isPointerDown)
                        {
                            HandlePointerMove(touch.position);
                        }
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        if (isPointerDown)
                        {
                            HandlePointerUp(touch.position);
                        }
                        break;
                }
                return;  // 如果有触摸输入，不处理鼠标输入
            }

            // 使用旧版Input类处理鼠标输入
            if (Input.GetMouseButtonDown(0))
            {
                HandlePointerDown(Input.mousePosition);
            }
            else if (Input.GetMouseButton(0) && isPointerDown)
            {
                HandlePointerMove(Input.mousePosition);
            }
            else if (Input.GetMouseButtonUp(0) && isPointerDown)
            {
                HandlePointerUp(Input.mousePosition);
            }
        }

        /// <summary>
        /// 处理按下
        /// </summary>
        private void HandlePointerDown(Vector3 screenPosition)
        {
            isPointerDown = true;
            isDragging = false;
            pointerDownPosition = screenPosition;
            lastPointerPosition = screenPosition;

            Vector3 worldPos = ScreenToWorldPosition(screenPosition);
            OnPointerDown?.Invoke(worldPos);
        }

        /// <summary>
        /// 处理移动
        /// </summary>
        private void HandlePointerMove(Vector3 screenPosition)
        {
            Vector3 delta = screenPosition - lastPointerPosition;
            
            // 检测是否开始拖动
            if (!isDragging)
            {
                float distance = Vector3.Distance(screenPosition, pointerDownPosition);
                if (distance > dragThreshold)
                {
                    isDragging = true;
                }
            }

            if (isDragging)
            {
                Vector3 worldPos = ScreenToWorldPosition(screenPosition);
                Vector3 worldDelta = ScreenToWorldDelta(delta);
                OnPointerDrag?.Invoke(worldPos, worldDelta);
            }

            lastPointerPosition = screenPosition;
        }

        /// <summary>
        /// 处理抬起
        /// </summary>
        private void HandlePointerUp(Vector3 screenPosition)
        {
            Vector3 worldPos = ScreenToWorldPosition(screenPosition);

            if (!isDragging)
            {
                // 检测双击
                float timeSinceLastTap = Time.time - lastTapTime;
                if (timeSinceLastTap < rotateDoubleTapTime)
                {
                    OnDoubleTap?.Invoke(worldPos);
                }
                else
                {
                    OnPointerClick?.Invoke(worldPos);
                }
                lastTapTime = Time.time;
            }

            OnPointerUp?.Invoke(worldPos);

            isPointerDown = false;
            isDragging = false;
        }

        /// <summary>
        /// 屏幕坐标转世界坐标
        /// </summary>
        public Vector3 ScreenToWorldPosition(Vector3 screenPosition)
        {
            if (gameCamera == null)
            {
                return Vector3.zero;
            }

            screenPosition.z = Mathf.Abs(gameCamera.transform.position.z);
            return gameCamera.ScreenToWorldPoint(screenPosition);
        }

        /// <summary>
        /// 屏幕增量转世界增量
        /// </summary>
        private Vector3 ScreenToWorldDelta(Vector3 screenDelta)
        {
            if (gameCamera == null)
            {
                return Vector3.zero;
            }

            // 计算世界空间中的增量
            Vector3 p1 = gameCamera.ScreenToWorldPoint(new Vector3(0, 0, Mathf.Abs(gameCamera.transform.position.z)));
            Vector3 p2 = gameCamera.ScreenToWorldPoint(new Vector3(screenDelta.x, screenDelta.y, Mathf.Abs(gameCamera.transform.position.z)));
            return p2 - p1;
        }

        /// <summary>
        /// 获取当前指针世界位置
        /// </summary>
        public Vector3 GetCurrentPointerWorldPosition()
        {
            return ScreenToWorldPosition(Input.mousePosition);
        }

        /// <summary>
        /// 设置相机
        /// </summary>
        public void SetCamera(Camera camera)
        {
            gameCamera = camera;
        }
    }
}
