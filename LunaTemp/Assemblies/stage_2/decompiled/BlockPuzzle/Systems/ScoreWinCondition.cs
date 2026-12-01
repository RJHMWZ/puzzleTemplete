using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ScoreWinCondition : MonoBehaviour
	{
		[Header("胜利条件")]
		[Tooltip("目标分数")]
		[SerializeField]
		private int targetScore = 100;

		[Header("设置")]
		[Tooltip("是否只触发一次")]
		[SerializeField]
		private bool triggerOnce = true;

		private IEventBus eventBus;

		private GameSession gameSession;

		private bool hasTriggered;

		public int TargetScore => targetScore;

		private void Start()
		{
			if (SceneInitializer.Instance != null)
			{
				Bind(SceneInitializer.Instance.Session, SceneInitializer.Instance.EventBus);
			}
		}

		private void OnScoreChanged(ScoreChangedEvent e)
		{
			if (base.isActiveAndEnabled && e != null && (!triggerOnce || !hasTriggered) && gameSession != null && gameSession.State == GameState.Playing && e.CurrentScore >= targetScore)
			{
				hasTriggered = true;
				TriggerWin();
			}
		}

		private void TriggerWin()
		{
			if (gameSession != null)
			{
				gameSession.GameWin();
			}
		}

		public void SetTargetScore(int score)
		{
			targetScore = score;
		}

		public void Bind(GameSession session, IEventBus bus)
		{
			if (gameSession != session || eventBus != bus)
			{
				if (eventBus != null)
				{
					eventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
				}
				gameSession = session;
				eventBus = bus;
				if (eventBus != null)
				{
					eventBus.Subscribe<ScoreChangedEvent>(OnScoreChanged);
				}
			}
		}

		public void Reset()
		{
			hasTriggered = false;
		}

		private void OnDestroy()
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
			}
		}
	}
}
