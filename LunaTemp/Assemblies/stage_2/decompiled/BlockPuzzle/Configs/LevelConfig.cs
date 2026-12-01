using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "Level", menuName = "BlockPuzzle/Level")]
	public class LevelConfig : ScriptableObject
	{
		public string LevelId;

		public string LevelName;

		[Header("特殊关卡 JSON")]
		[HideInInspector]
		[TextArea(8, 40)]
		[Tooltip("可粘贴/导出的完整特殊关卡 JSON。编辑器只修改已知字段，并保留 rounds、isCheckDie 及未知字段。")]
		public string SpecialMechanicJson;

		[HideInInspector]
		public bool EnableSpecialMechanics;

		[Header("方块类型集合")]
		public BlockTypeCollection BlockTypeCollection;

		[NonSerialized]
		public string[] RuntimeRandomBlockTypeIds;

		[Header("棋盘配置")]
		public GridConfigEntry[] GridConfigs;

		[Header("形状模板库")]
		public ShapeLibrary ShapeLibrary;

		[Header("形状变体库")]
		[Tooltip("定义形状+颜色的组合，可被轮次配置复用")]
		public ShapeVariant[] ShapeVariants;

		[Header("轮次配置")]
		[Tooltip("RoundNumber=0为随机池，RoundNumber>0为指定轮次")]
		public RoundConfig[] Rounds;

		[Header("布局切换")]
		[Tooltip("启用后，全消时切换到下一个棋盘布局")]
		public bool EnableLayoutProgression = false;

		[Header("形状获取模式")]
		[Tooltip("流式：放一个取一个，不足时从随机池补充\n批次：每次取固定数量，当前批次全部放置后再取下一批")]
		public ShapeFetchMode ShapeFetchMode = ShapeFetchMode.Stream;

		[Tooltip("批次模式下，是否在指定轮次不足时从随机池补充（仅批次模式有效）")]
		public bool FillBatchFromRandomPool = false;

		[Header("游戏失败检测")]
		[Tooltip("是否启用游戏失败检测（检测无方块可放置）。多Grid交互等特殊玩法可关闭")]
		public bool EnableGameOverCheck = true;

		[Header("步数限制")]
		[Tooltip("是否启用步数限制玩法")]
		public bool EnableStepLimit = false;

		[Tooltip("关卡步数限制（仅当启用步数限制时有效）")]
		public int StepLimit = 0;

		[Header("试玩提前结束")]
		[Tooltip("是否在达到独立试玩步数后提前进入尾卡；不会改变关卡总步数显示")]
		public bool EnableEarlyEndStepLimit = false;

		[Tooltip("成功放置多少步后提前进入尾卡（仅当启用试玩提前结束时有效）")]
		public int EarlyEndStepLimit = 0;

		[Header("收集目标")]
		[Tooltip("收集目标列表，全部完成即通关。为空则无通关条件")]
		public CollectionGoal[] CollectionGoals;

		[Header("主题配置")]
		[Tooltip("主题色配置，为空则不启用主题色切换")]
		public ThemeConfig ThemeConfig;

		private Dictionary<string, ShapeVariant> _variantCache;

		private Dictionary<int, RoundConfig> _roundCache;

		public int MaxRoundNumber
		{
			get
			{
				if (Rounds == null)
				{
					return 0;
				}
				int max = 0;
				RoundConfig[] rounds = Rounds;
				foreach (RoundConfig round in rounds)
				{
					if (round != null && round.RoundNumber > max)
					{
						max = round.RoundNumber;
					}
				}
				return max;
			}
		}

		public bool HasCollectionGoals => CollectionGoals != null && CollectionGoals.Length != 0;

		public void BuildCache()
		{
			_variantCache = new Dictionary<string, ShapeVariant>();
			if (ShapeVariants != null)
			{
				ShapeVariant[] shapeVariants = ShapeVariants;
				foreach (ShapeVariant variant in shapeVariants)
				{
					if (variant != null && !string.IsNullOrEmpty(variant.VariantId))
					{
						_variantCache[variant.VariantId] = variant;
					}
				}
			}
			_roundCache = new Dictionary<int, RoundConfig>();
			if (Rounds == null)
			{
				return;
			}
			RoundConfig[] rounds = Rounds;
			foreach (RoundConfig round in rounds)
			{
				if (round != null)
				{
					_roundCache[round.RoundNumber] = round;
				}
			}
		}

		public ShapeVariant GetVariant(string variantId)
		{
			if (string.IsNullOrEmpty(variantId))
			{
				return null;
			}
			if (_variantCache != null && _variantCache.TryGetValue(variantId, out var cached))
			{
				return cached;
			}
			if (ShapeVariants != null)
			{
				ShapeVariant[] shapeVariants = ShapeVariants;
				foreach (ShapeVariant variant in shapeVariants)
				{
					if (variant != null && variant.VariantId == variantId)
					{
						return variant;
					}
				}
			}
			return null;
		}

		public RoundConfig GetRoundConfig(int roundNumber)
		{
			if (_roundCache != null && _roundCache.TryGetValue(roundNumber, out var cached))
			{
				return cached;
			}
			if (Rounds != null)
			{
				RoundConfig[] rounds = Rounds;
				foreach (RoundConfig round in rounds)
				{
					if (round != null && round.RoundNumber == roundNumber)
					{
						return round;
					}
				}
			}
			return null;
		}

		public RoundConfig GetRandomPoolConfig()
		{
			return GetRoundConfig(0);
		}

		public bool HasRoundShapes(int roundNumber)
		{
			RoundConfig round = GetRoundConfig(roundNumber);
			return round != null && round.SpawnRules != null && round.SpawnRules.Length != 0;
		}

		public string[] GetAllVariantIds()
		{
			if (ShapeVariants == null)
			{
				return new string[0];
			}
			List<string> ids = new List<string>();
			ShapeVariant[] shapeVariants = ShapeVariants;
			foreach (ShapeVariant v in shapeVariants)
			{
				if (v != null && !string.IsNullOrEmpty(v.VariantId))
				{
					ids.Add(v.VariantId);
				}
			}
			return ids.ToArray();
		}

		public List<string> GetAllSlotIds()
		{
			List<string> result = new List<string>();
			HashSet<string> seen = new HashSet<string>();
			if (GridConfigs != null)
			{
				GridConfigEntry[] gridConfigs = GridConfigs;
				foreach (GridConfigEntry grid in gridConfigs)
				{
					if (!string.IsNullOrEmpty(grid.SlotId) && seen.Add(grid.SlotId))
					{
						result.Add(grid.SlotId);
					}
				}
			}
			return result;
		}

		public GridConfigEntry GetGridForSlot(string slotId, int layoutIndex)
		{
			if (GridConfigs == null)
			{
				return null;
			}
			GridConfigEntry[] gridConfigs = GridConfigs;
			foreach (GridConfigEntry grid in gridConfigs)
			{
				if (grid.SlotId == slotId && grid.LayoutIndex == layoutIndex)
				{
					return grid;
				}
			}
			return null;
		}

		public GridConfigEntry GetInitialGridForSlot(string slotId)
		{
			return GetGridForSlot(slotId, 0);
		}

		public List<GridConfigEntry> GetAllInitialGrids()
		{
			List<GridConfigEntry> result = new List<GridConfigEntry>();
			List<string> slotIds = GetAllSlotIds();
			foreach (string slotId in slotIds)
			{
				GridConfigEntry grid = GetInitialGridForSlot(slotId);
				if (grid != null)
				{
					result.Add(grid);
				}
			}
			return result;
		}

		public int GetMaxLayoutIndexForSlot(string slotId)
		{
			if (GridConfigs == null)
			{
				return 0;
			}
			int max = 0;
			GridConfigEntry[] gridConfigs = GridConfigs;
			foreach (GridConfigEntry grid in gridConfigs)
			{
				if (grid.SlotId == slotId && grid.LayoutIndex > max)
				{
					max = grid.LayoutIndex;
				}
			}
			return max;
		}

		public List<GridConfigEntry> GetAllLayoutsForSlot(string slotId)
		{
			List<GridConfigEntry> result = new List<GridConfigEntry>();
			if (GridConfigs == null)
			{
				return result;
			}
			GridConfigEntry[] gridConfigs = GridConfigs;
			foreach (GridConfigEntry grid in gridConfigs)
			{
				if (grid.SlotId == slotId)
				{
					result.Add(grid);
				}
			}
			result.Sort((GridConfigEntry a, GridConfigEntry b) => a.LayoutIndex.CompareTo(b.LayoutIndex));
			return result;
		}
	}
}
