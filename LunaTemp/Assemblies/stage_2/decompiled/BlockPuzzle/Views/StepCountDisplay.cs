using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using TMPro;
using UnityEngine;

namespace BlockPuzzle.Views
{
	[RequireComponent(typeof(TextMeshProUGUI))]
	public class StepCountDisplay : MonoBehaviour
	{
		private TextMeshProUGUI stepText;

		private IEventBus eventBus;

		[Tooltip("显示的格式，{0}表示当前步数，{1}表示最大步数，{2}表示剩余步数")]
		[SerializeField]
		private string format = "Steps: {0} / {1}";

		private void Awake()
		{
			stepText = GetComponent<TextMeshProUGUI>();
		}

		private void Start()
		{
			if (SceneInitializer.Instance != null)
			{
				Initialize(SceneInitializer.Instance.EventBus);
			}
		}

		public void Initialize(IEventBus eventBus)
		{
			this.eventBus = eventBus;
			if (this.eventBus != null)
			{
				this.eventBus.Subscribe<StepCountChangedEvent>(OnStepCountChanged);
				this.eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
			}
			if (SceneInitializer.Instance != null && SceneInitializer.Instance.Session != null)
			{
				GameSession session = SceneInitializer.Instance.Session;
				if (session.LevelConfig != null && session.LevelConfig.EnableStepLimit)
				{
					UpdateText(session.CurrentSteps, session.LevelConfig.StepLimit);
				}
				else
				{
					base.gameObject.SetActive(false);
				}
			}
		}

		private void OnDestroy()
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<StepCountChangedEvent>(OnStepCountChanged);
				eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
			}
		}

		private void OnStepCountChanged(StepCountChangedEvent evt)
		{
			UpdateText(evt.CurrentSteps, evt.MaxSteps);
		}

		private void OnGameStateChanged(GameStateChangedEvent evt)
		{
			if (evt.NewState != 0 || !(SceneInitializer.Instance != null) || SceneInitializer.Instance.Session == null)
			{
				return;
			}
			GameSession session = SceneInitializer.Instance.Session;
			if (session.LevelConfig != null)
			{
				base.gameObject.SetActive(session.LevelConfig.EnableStepLimit);
				if (session.LevelConfig.EnableStepLimit)
				{
					UpdateText(session.CurrentSteps, session.LevelConfig.StepLimit);
				}
			}
		}

		private void UpdateText(int currentSteps, int maxSteps)
		{
			if (stepText != null)
			{
				int remainingSteps = Mathf.Max(0, maxSteps - currentSteps);
				stepText.text = string.Format(format, currentSteps, maxSteps, remainingSteps);
			}
		}
	}
}
