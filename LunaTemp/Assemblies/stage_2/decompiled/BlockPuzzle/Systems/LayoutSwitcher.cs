using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class LayoutSwitcher : MonoBehaviour
	{
		[SerializeField]
		[Tooltip("防抖时间（秒），避免频繁切换")]
		private float debounceTime = 0.02f;

		private OrientationDetector orientationDetector;

		private IEventBus eventBus;

		private LevelConfig levelConfig;

		private float lastSwitchTime;

		private ScreenOrientationType pendingOrientation;

		private bool hasPendingSwitch;

		public ScreenOrientationType CurrentLayoutOrientation { get; private set; }

		public float DebounceTime
		{
			get
			{
				return debounceTime;
			}
			set
			{
				debounceTime = value;
			}
		}

		public void Initialize(OrientationDetector detector, IEventBus bus, LevelConfig config)
		{
			orientationDetector = detector;
			eventBus = bus;
			levelConfig = config;
			if (detector != null)
			{
				CurrentLayoutOrientation = detector.CurrentOrientation;
				detector.OnOrientationChanged += OnOrientationChanged;
			}
			hasPendingSwitch = false;
		}

		private void OnOrientationChanged(ScreenOrientationType newOrientation)
		{
			if (newOrientation != CurrentLayoutOrientation)
			{
				pendingOrientation = newOrientation;
				hasPendingSwitch = true;
				lastSwitchTime = Time.time;
				if (debounceTime <= 0.01f)
				{
					hasPendingSwitch = false;
					ExecuteLayoutSwitch(newOrientation);
				}
			}
		}

		public void ExecuteLayoutSwitch(ScreenOrientationType targetOrientation)
		{
			if (targetOrientation != CurrentLayoutOrientation)
			{
				ScreenOrientationType oldOrientation = CurrentLayoutOrientation;
				CurrentLayoutOrientation = targetOrientation;
				eventBus?.Publish(new LayoutOrientationChangedEvent(targetOrientation, oldOrientation, levelConfig));
			}
		}

		private void Update()
		{
			if (hasPendingSwitch && Time.time - lastSwitchTime >= debounceTime)
			{
				hasPendingSwitch = false;
				ExecuteLayoutSwitch(pendingOrientation);
			}
		}

		private void OnDestroy()
		{
			if (orientationDetector != null)
			{
				orientationDetector.OnOrientationChanged -= OnOrientationChanged;
			}
		}
	}
}
