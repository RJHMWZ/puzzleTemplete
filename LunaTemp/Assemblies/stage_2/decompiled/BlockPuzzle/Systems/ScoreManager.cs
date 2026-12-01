using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlockPuzzle.Systems
{
	public class ScoreManager
	{
		private readonly IEventBus eventBus;

		private readonly GameStatistics statistics;

		private int comboCount;

		private int consecutiveSingleLineCount;

		private float comboMultiplier = 1f;

		private float globalMultiplier = 1f;

		private ComboRuleType comboRuleType;

		private bool isStrictContinuous = true;

		public bool IsCombo
		{
			get
			{
				if (comboRuleType == ComboRuleType.ContinuousSingleLine)
				{
					return comboCount >= 1;
				}
				return comboCount >= 2;
			}
		}

		public int ComboCount => comboCount;

		public float ComboMultiplier => comboMultiplier;

		public float GlobalMultiplier
		{
			get
			{
				return globalMultiplier;
			}
			set
			{
				globalMultiplier = Mathf.Max(0f, value);
			}
		}

		public ScoreManager(IEventBus eventBus, GameStatistics statistics)
		{
			this.eventBus = eventBus;
			this.statistics = statistics;
			string comboConfigPath = ((SceneManager.GetActiveScene().name == "1014") ? "Config/Effect/ChallengeComboConfig" : "Config/Effect/ComboConfig");
			ComboConfig comboConfig = Resources.Load<ComboConfig>(comboConfigPath);
			if (comboConfig != null)
			{
				comboRuleType = comboConfig.RuleType;
				isStrictContinuous = comboConfig.StrictContinuous;
			}
			else
			{
				comboRuleType = ComboRuleType.TotalContinuousLine;
				isStrictContinuous = true;
			}
		}

		public int Submit(int baseScore, ScoreSource source, bool applyCombo = true, Vector3? position = null)
		{
			if (baseScore == 0)
			{
				return 0;
			}
			if (baseScore < 0)
			{
				return Deduct(-baseScore, source, position);
			}
			float multiplier = globalMultiplier;
			if (applyCombo)
			{
				multiplier *= comboMultiplier;
			}
			int finalScore = Mathf.RoundToInt((float)baseScore * multiplier);
			int oldScore = statistics.TotalScore;
			statistics.AddScore(finalScore);
			eventBus?.Publish(new ScoreChangedEvent
			{
				CurrentScore = statistics.TotalScore,
				PreviousScore = oldScore,
				Delta = finalScore,
				BaseScore = baseScore,
				Multiplier = multiplier,
				Source = source,
				Position = (position ?? Vector3.zero)
			});
			return finalScore;
		}

		public int Deduct(int amount, ScoreSource source, Vector3? position = null)
		{
			if (amount <= 0)
			{
				return 0;
			}
			int oldScore = statistics.TotalScore;
			statistics.AddScore(-amount);
			eventBus?.Publish(new ScoreChangedEvent
			{
				CurrentScore = statistics.TotalScore,
				PreviousScore = oldScore,
				Delta = -amount,
				BaseScore = -amount,
				Multiplier = 1f,
				Source = source,
				Position = (position ?? Vector3.zero)
			});
			return -amount;
		}

		public void RecordClear(int lineCount = 1)
		{
			bool comboTriggered = false;
			if (comboRuleType == ComboRuleType.ContinuousSingleLine)
			{
				if (lineCount != 1)
				{
					Debug.Log($"[ComboSystem] 多行消除(lineCount: {lineCount})中断了连续单行连击，重置Combo。");
					ResetCombo();
					return;
				}
				consecutiveSingleLineCount++;
				if (consecutiveSingleLineCount >= 2)
				{
					comboCount = consecutiveSingleLineCount - 1;
					comboTriggered = true;
				}
			}
			else
			{
				comboCount += lineCount;
				if (comboCount >= 2)
				{
					comboTriggered = true;
				}
			}
			statistics.IncrementCombo();
			comboMultiplier = ((comboCount > 0) ? Mathf.Min(1f + (float)(comboCount - 1) * 0.1f, 3f) : 1f);
			Debug.Log($"[ComboSystem] RecordClear() -> lineCount: {lineCount}, RuleType: {comboRuleType}, currentComboCount: {comboCount}, consecutiveSingleLineCount: {consecutiveSingleLineCount}, triggered: {comboTriggered}");
			if (comboTriggered)
			{
				eventBus?.Publish(new ComboChangedEvent
				{
					ComboCount = comboCount,
					Multiplier = comboMultiplier
				});
			}
		}

		public void RecordEmptyPlacement()
		{
			if (isStrictContinuous)
			{
				Debug.Log("[ComboSystem] 严格连续模式：本次放置未触发消除，重置 Combo。");
				ResetCombo();
			}
			else
			{
				Debug.Log("[ComboSystem] 非严格连续模式：本次放置未触发消除，Combo 保持。");
			}
		}

		public void ResetCombo()
		{
			if (comboCount > 0 || consecutiveSingleLineCount > 0)
			{
				Debug.Log($"[ComboSystem] ResetCombo() -> 连击中断。之前的 ComboCount: {comboCount}, ConsecutiveSingleLineCount: {consecutiveSingleLineCount}");
				comboCount = 0;
				consecutiveSingleLineCount = 0;
				comboMultiplier = 1f;
				statistics.ResetCombo();
				eventBus?.Publish(new ComboChangedEvent
				{
					ComboCount = 0,
					Multiplier = 1f
				});
			}
		}

		public void Reset()
		{
			comboCount = 0;
			consecutiveSingleLineCount = 0;
			comboMultiplier = 1f;
			globalMultiplier = 1f;
		}
	}
}
