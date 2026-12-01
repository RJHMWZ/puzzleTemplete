using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "PlacementBonusLineMatchRule", menuName = "BlockPuzzle/Rules/PlacementBonusLineMatchRule")]
	public class PlacementBonusLineMatchRuleConfig : ScriptableObject, IMatchRule
	{
		[Header("基础设置")]
		[Tooltip("检查行")]
		public bool CheckRows = true;

		[Tooltip("检查列")]
		public bool CheckColumns = true;

		[Header("分数计算")]
		[Tooltip("初始分数")]
		public int InitialScore = 75;

		[Tooltip("放置成功奖励分数")]
		public int PlacementSuccessBonus = 20;

		[Tooltip("每消除一个方块的分数")]
		public int ScorePerBlockCleared = 5;

		[Tooltip("放置失败扣除分数")]
		public int PlacementFailurePenalty = 3;

		[Header("连消奖励（同时消除多行/列）")]
		[Tooltip("是否启用连消奖励")]
		public bool EnableMultiLineBonus = true;

		[Tooltip("连消奖励模式")]
		public MultiLineBonusMode BonusMode = MultiLineBonusMode.Multiplier;

		[Tooltip("倍率模式：每多消一行增加的倍率")]
		[Range(0f, 2f)]
		public float MultiplierPerLine = 0.5f;

		private PlacementBonusLineMatchRule runtimeRule;

		private IEventBus subscribedEventBus;

		private ScoreManager subscribedScoreManager;

		private PlacementBonusLineMatchRule GetRule()
		{
			if (runtimeRule == null)
			{
				runtimeRule = new PlacementBonusLineMatchRule
				{
					CheckRows = CheckRows,
					CheckColumns = CheckColumns,
					ScorePerBlockCleared = ScorePerBlockCleared,
					EnableMultiLineBonus = EnableMultiLineBonus,
					BonusMode = BonusMode,
					MultiplierPerLine = MultiplierPerLine
				};
			}
			return runtimeRule;
		}

		public List<MatchResult> FindMatches(Chessboard chessboard)
		{
			PlacementBonusLineMatchRule rule = GetRule();
			rule.CheckRows = CheckRows;
			rule.CheckColumns = CheckColumns;
			rule.ScorePerBlockCleared = ScorePerBlockCleared;
			rule.EnableMultiLineBonus = EnableMultiLineBonus;
			rule.BonusMode = BonusMode;
			rule.MultiplierPerLine = MultiplierPerLine;
			return rule.FindMatches(chessboard);
		}

		public void InitializeScoring(IEventBus eventBus, ScoreManager scoreManager)
		{
			if (eventBus != null && scoreManager != null && (subscribedEventBus != eventBus || subscribedScoreManager != scoreManager))
			{
				CleanupScoring();
				subscribedEventBus = eventBus;
				subscribedScoreManager = scoreManager;
				eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
				eventBus.Subscribe<ShapeDropCancelledEvent>(OnPlacementFailed);
				scoreManager.Submit(InitialScore, ScoreSource.Bonus, false);
				Debug.Log($"[PlacementBonusLineMatchRule] 初始化完成，初始分数: {InitialScore}");
			}
		}

		private void OnShapePlaced(ShapePlacedEvent e)
		{
			if (subscribedScoreManager != null)
			{
				subscribedScoreManager.Submit(PlacementSuccessBonus, ScoreSource.Bonus, false);
				Debug.Log($"[PlacementBonusLineMatchRule] 放置成功 +{PlacementSuccessBonus}");
			}
		}

		private void OnPlacementFailed(ShapeDropCancelledEvent e)
		{
			if (subscribedScoreManager != null && (e.Reason == "PlacementFailed" || e.Reason == "InvalidPosition"))
			{
				subscribedScoreManager.Deduct(PlacementFailurePenalty, ScoreSource.Bonus);
				Debug.Log($"[PlacementBonusLineMatchRule] 放置失败 -{PlacementFailurePenalty}");
			}
		}

		public void CleanupScoring()
		{
			if (subscribedEventBus != null)
			{
				subscribedEventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
				subscribedEventBus.Unsubscribe<ShapeDropCancelledEvent>(OnPlacementFailed);
			}
			subscribedEventBus = null;
			subscribedScoreManager = null;
		}

		private void OnValidate()
		{
			runtimeRule = null;
		}

		private void OnDisable()
		{
			CleanupScoring();
		}
	}
}
