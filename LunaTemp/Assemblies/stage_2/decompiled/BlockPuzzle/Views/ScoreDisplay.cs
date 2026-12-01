using System.Collections;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using Manager;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Views
{
	public class ScoreDisplay : MonoBehaviour
	{
		[Header("UI 引用")]
		[SerializeField]
		private Text scoreText;

		[Header("动画设置")]
		[SerializeField]
		private float rollDuration = 0.5f;

		[SerializeField]
		private AnimationCurve rollCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

		[Header("格式设置")]
		[SerializeField]
		private string scoreFormat = "{0}";

		[SerializeField]
		private bool useThousandsSeparator = true;

		private IEventBus eventBus;

		private int displayedScore;

		private int targetScore;

		private Coroutine rollCoroutine;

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
			eventBus?.Subscribe<ScoreChangedEvent>(OnScoreChanged);
			UpdateText(targetScore = (displayedScore = ((ConfigManager.Instance.Score != 0f) ? ((int)ConfigManager.Instance.Score) : 0)));
		}

		public void SetScore(int score)
		{
			StopRolling();
			displayedScore = score;
			targetScore = score;
			UpdateText(score);
		}

		private void OnScoreChanged(ScoreChangedEvent e)
		{
			targetScore = e.CurrentScore;
			StartRolling();
		}

		private void StartRolling()
		{
			if (rollCoroutine != null)
			{
				StopCoroutine(rollCoroutine);
			}
			rollCoroutine = StartCoroutine(RollScoreCoroutine());
		}

		private void StopRolling()
		{
			if (rollCoroutine != null)
			{
				StopCoroutine(rollCoroutine);
				rollCoroutine = null;
			}
		}

		private IEnumerator RollScoreCoroutine()
		{
			int startScore = displayedScore;
			int endScore = targetScore;
			float elapsed = 0f;
			while (elapsed < rollDuration)
			{
				elapsed += Time.deltaTime;
				float t = Mathf.Clamp01(elapsed / rollDuration);
				float curveValue = rollCurve.Evaluate(t);
				displayedScore = Mathf.RoundToInt(Mathf.Lerp(startScore, endScore, curveValue));
				UpdateText(displayedScore);
				yield return null;
			}
			displayedScore = endScore;
			UpdateText(displayedScore);
			rollCoroutine = null;
		}

		private void UpdateText(int score)
		{
			if (!(scoreText == null))
			{
				string scoreStr = (useThousandsSeparator ? score.ToString("N0") : score.ToString());
				scoreText.text = string.Format(scoreFormat, scoreStr);
			}
		}

		private void OnDestroy()
		{
			StopRolling();
			if (eventBus != null)
			{
				eventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
			}
		}
	}
}
