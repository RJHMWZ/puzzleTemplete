using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class InputHandler : MonoBehaviour
	{
		public delegate void PointerDownHandler(Vector3 worldPosition);

		public delegate void PointerUpHandler(Vector3 worldPosition);

		public delegate void PointerDragHandler(Vector3 worldPosition, Vector3 delta);

		public delegate void PointerClickHandler(Vector3 worldPosition);

		public delegate void DoubleTapHandler(Vector3 worldPosition);

		[Header("设置")]
		[SerializeField]
		private float dragThreshold = 5f;

		[SerializeField]
		private float rotateDoubleTapTime = 0.3f;

		[SerializeField]
		private Camera gameCamera;

		private bool isPointerDown;

		private bool isDragging;

		private Vector3 pointerDownPosition;

		private Vector3 lastPointerPosition;

		private float lastTapTime;

		private IEventBus eventBus;

		public bool IsDragging => isDragging;

		public bool IsPointerDown => isPointerDown;

		public event PointerDownHandler OnPointerDown;

		public event PointerUpHandler OnPointerUp;

		public event PointerDragHandler OnPointerDrag;

		public event PointerClickHandler OnPointerClick;

		public event DoubleTapHandler OnDoubleTap;

		private void Awake()
		{
			if (gameCamera == null)
			{
				gameCamera = Camera.main;
			}
		}

		public void Initialize(IEventBus eventBus)
		{
			this.eventBus = eventBus;
		}

		private void Update()
		{
			HandleInput();
		}

		private void HandleInput()
		{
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
			}
			else if (Input.GetMouseButtonDown(0))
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

		private void HandlePointerDown(Vector3 screenPosition)
		{
			isPointerDown = true;
			isDragging = false;
			pointerDownPosition = screenPosition;
			lastPointerPosition = screenPosition;
			Vector3 worldPos = ScreenToWorldPosition(screenPosition);
			this.OnPointerDown?.Invoke(worldPos);
		}

		private void HandlePointerMove(Vector3 screenPosition)
		{
			Vector3 delta = screenPosition - lastPointerPosition;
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
				this.OnPointerDrag?.Invoke(worldPos, worldDelta);
			}
			lastPointerPosition = screenPosition;
		}

		private void HandlePointerUp(Vector3 screenPosition)
		{
			Vector3 worldPos = ScreenToWorldPosition(screenPosition);
			if (!isDragging)
			{
				float timeSinceLastTap = Time.time - lastTapTime;
				if (timeSinceLastTap < rotateDoubleTapTime)
				{
					this.OnDoubleTap?.Invoke(worldPos);
				}
				else
				{
					this.OnPointerClick?.Invoke(worldPos);
				}
				lastTapTime = Time.time;
			}
			this.OnPointerUp?.Invoke(worldPos);
			isPointerDown = false;
			isDragging = false;
		}

		public Vector3 ScreenToWorldPosition(Vector3 screenPosition)
		{
			if (gameCamera == null)
			{
				return Vector3.zero;
			}
			screenPosition.z = Mathf.Abs(gameCamera.transform.position.z);
			return gameCamera.ScreenToWorldPoint(screenPosition);
		}

		private Vector3 ScreenToWorldDelta(Vector3 screenDelta)
		{
			if (gameCamera == null)
			{
				return Vector3.zero;
			}
			Vector3 p1 = gameCamera.ScreenToWorldPoint(new Vector3(0f, 0f, Mathf.Abs(gameCamera.transform.position.z)));
			Vector3 p2 = gameCamera.ScreenToWorldPoint(new Vector3(screenDelta.x, screenDelta.y, Mathf.Abs(gameCamera.transform.position.z)));
			return p2 - p1;
		}

		public Vector3 GetCurrentPointerWorldPosition()
		{
			return ScreenToWorldPosition(Input.mousePosition);
		}

		public void SetCamera(Camera camera)
		{
			gameCamera = camera;
		}
	}
}
