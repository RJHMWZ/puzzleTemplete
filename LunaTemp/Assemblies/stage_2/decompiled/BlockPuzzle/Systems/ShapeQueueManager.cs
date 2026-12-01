using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ShapeQueueManager
	{
		private LevelConfig levelConfig;

		private int currentRound = 1;

		private Queue<SpawnRule> currentRoundQueue = new Queue<SpawnRule>();

		private System.Random random = new System.Random();

		private List<ShapeVariant> currentBatch = new List<ShapeVariant>();

		private int batchSize = 3;

		private int pendingInBatch = 0;

		public int CurrentRound => currentRound;

		public int RemainingInCurrentRound => currentRoundQueue.Count;

		public int PendingInBatch => pendingInBatch;

		public bool IsInRandomMode => currentRound > levelConfig.MaxRoundNumber;

		public bool IsBatchMode => levelConfig.ShapeFetchMode == ShapeFetchMode.Batch;

		public int BatchSize => batchSize;

		public ShapeQueueManager(LevelConfig config)
		{
			levelConfig = config;
			config.BuildCache();
			LoadRound(1);
		}

		public void SetBatchSize(int size)
		{
			batchSize = Mathf.Max(1, size);
		}

		public void Reset()
		{
			currentRound = 1;
			currentRoundQueue.Clear();
			currentBatch.Clear();
			pendingInBatch = 0;
			LoadRound(1);
		}

		public void OnShapePlaced()
		{
			if (pendingInBatch > 0)
			{
				pendingInBatch--;
			}
		}

		public void RevertLastShape()
		{
			if (pendingInBatch > 0)
			{
				pendingInBatch--;
			}
		}

		public bool TryGetNextShape(out ShapeVariant variant)
		{
			variant = null;
			if (IsBatchMode)
			{
				return TryGetNextShapeBatchMode(out variant);
			}
			return TryGetNextShapeStreamMode(out variant);
		}

		private bool TryGetNextShapeStreamMode(out ShapeVariant variant)
		{
			variant = null;
			if (currentRoundQueue.Count > 0)
			{
				SpawnRule rule = currentRoundQueue.Dequeue();
				variant = levelConfig.GetVariant(rule.VariantId);
				if (variant != null)
				{
					pendingInBatch++;
				}
				return variant != null;
			}
			while (currentRound < levelConfig.MaxRoundNumber)
			{
				currentRound++;
				LoadRound(currentRound);
				if (currentRoundQueue.Count > 0)
				{
					SpawnRule rule2 = currentRoundQueue.Dequeue();
					variant = levelConfig.GetVariant(rule2.VariantId);
					if (variant != null)
					{
						pendingInBatch++;
					}
					return variant != null;
				}
			}
			variant = GetRandomFromPool();
			if (variant != null)
			{
				pendingInBatch++;
			}
			return variant != null;
		}

		private bool TryGetNextShapeBatchMode(out ShapeVariant variant)
		{
			variant = null;
			if (currentBatch.Count > 0)
			{
				variant = currentBatch[0];
				currentBatch.RemoveAt(0);
				pendingInBatch++;
				return true;
			}
			if (pendingInBatch > 0)
			{
				return false;
			}
			LoadNextBatch();
			if (currentBatch.Count > 0)
			{
				variant = currentBatch[0];
				currentBatch.RemoveAt(0);
				pendingInBatch++;
				return true;
			}
			return false;
		}

		private void LoadNextBatch()
		{
			currentBatch.Clear();
			int needed = batchSize;
			while (needed > 0 && currentRound <= levelConfig.MaxRoundNumber)
			{
				while (needed > 0 && currentRoundQueue.Count > 0)
				{
					SpawnRule rule = currentRoundQueue.Dequeue();
					ShapeVariant variant2 = levelConfig.GetVariant(rule.VariantId);
					if (variant2 != null)
					{
						currentBatch.Add(variant2);
						needed--;
					}
				}
				if (needed > 0 && currentRoundQueue.Count == 0)
				{
					if (!levelConfig.FillBatchFromRandomPool && currentBatch.Count > 0)
					{
						break;
					}
					currentRound++;
					if (currentRound <= levelConfig.MaxRoundNumber)
					{
						LoadRound(currentRound);
					}
				}
			}
			if (currentRound > levelConfig.MaxRoundNumber)
			{
				while (needed > 0)
				{
					ShapeVariant variant = GetRandomFromPool();
					if (variant != null)
					{
						currentBatch.Add(variant);
						needed--;
						continue;
					}
					break;
				}
			}
			Debug.Log($"[ShapeQueue] 加载批次，数量: {currentBatch.Count}, 轮次: {currentRound}");
		}

		public List<ShapeVariant> GetShapes(int count)
		{
			List<ShapeVariant> result = new List<ShapeVariant>();
			for (int i = 0; i < count; i++)
			{
				if (!TryGetNextShape(out var variant))
				{
					break;
				}
				result.Add(variant);
			}
			return result;
		}

		private void LoadRound(int round)
		{
			currentRoundQueue.Clear();
			RoundConfig roundConfig = levelConfig.GetRoundConfig(round);
			if (roundConfig?.SpawnRules != null)
			{
				SpawnRule[] spawnRules = roundConfig.SpawnRules;
				foreach (SpawnRule rule in spawnRules)
				{
					currentRoundQueue.Enqueue(rule);
				}
				Debug.Log($"[ShapeQueue] 加载轮次 {round}，形状数量: {roundConfig.SpawnRules.Length}");
			}
		}

		private ShapeVariant GetRandomFromPool()
		{
			RoundConfig poolConfig = levelConfig.GetRandomPoolConfig();
			if (poolConfig?.SpawnRules == null || poolConfig.SpawnRules.Length == 0)
			{
				return null;
			}
			int totalWeight = poolConfig.TotalWeight;
			int randomValue = random.Next(totalWeight);
			int currentWeight = 0;
			SpawnRule[] spawnRules = poolConfig.SpawnRules;
			foreach (SpawnRule rule in spawnRules)
			{
				currentWeight += Mathf.Max(1, rule.Weight);
				if (randomValue < currentWeight)
				{
					return levelConfig.GetVariant(rule.VariantId);
				}
			}
			return levelConfig.GetVariant(poolConfig.SpawnRules[0].VariantId);
		}

		public bool TryGetRandomShape(out ShapeVariant variant)
		{
			variant = GetRandomFromPool();
			return variant != null;
		}

		public string GetDebugInfo()
		{
			string mode = (IsBatchMode ? "批次模式" : "流式模式");
			string roundInfo = (IsInRandomMode ? "随机模式" : $"轮次 {currentRound}");
			return $"[ShapeQueue] {mode}, {roundInfo}, 队列: {RemainingInCurrentRound}, 批次待放置: {pendingInBatch}";
		}
	}
}
