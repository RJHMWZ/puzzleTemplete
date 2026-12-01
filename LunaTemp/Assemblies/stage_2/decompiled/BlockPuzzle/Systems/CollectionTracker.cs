using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class CollectionTracker
	{
		private Dictionary<string, int> targets;

		private Dictionary<string, int> progress;

		private IEventBus eventBus;

		private bool isInitialized;

		public int GoalCount => targets.Count;

		public bool IsInitialized => isInitialized;

		public CollectionTracker()
		{
			targets = new Dictionary<string, int>();
			progress = new Dictionary<string, int>();
			isInitialized = false;
		}

		public void Initialize(CollectionGoal[] goals, IEventBus eventBus)
		{
			this.eventBus = eventBus;
			targets.Clear();
			progress.Clear();
			if (goals != null)
			{
				foreach (CollectionGoal goal in goals)
				{
					if (goal != null && !string.IsNullOrEmpty(goal.BlockTypeId))
					{
						int requiredCount = goal.RequiredCount;
						if (requiredCount <= 0)
						{
							requiredCount = 1;
						}
						targets[goal.BlockTypeId] = requiredCount;
						progress[goal.BlockTypeId] = 0;
					}
				}
			}
			isInitialized = true;
		}

		public void Reset()
		{
			List<string> keys = new List<string>(progress.Keys);
			foreach (string key in keys)
			{
				progress[key] = 0;
			}
		}

		public void OnBlockDestroyed(BlockDestroyedEvent evt)
		{
			if (isInitialized && evt?.Block.Type != null)
			{
				string blockTypeId = evt.Block.Type.TypeId;
				Collect(blockTypeId);
			}
		}

		public bool Collect(string blockTypeId, int count = 1)
		{
			if (!isInitialized)
			{
				return false;
			}
			if (string.IsNullOrEmpty(blockTypeId))
			{
				return false;
			}
			if (!targets.ContainsKey(blockTypeId))
			{
				return false;
			}
			progress[blockTypeId] = Mathf.Min(targets[blockTypeId], progress[blockTypeId] + Mathf.Max(1, count));
			if (eventBus != null)
			{
				int currentCount = progress[blockTypeId];
				int requiredCount = targets[blockTypeId];
				eventBus.Publish(new CollectionProgressChangedEvent
				{
					BlockTypeId = blockTypeId,
					CurrentCount = currentCount,
					RequiredCount = requiredCount,
					IsGoalCompleted = (currentCount >= requiredCount),
					IsAllGoalsCompleted = IsAllCompleted()
				});
			}
			return true;
		}

		public bool IsAllCompleted()
		{
			if (!isInitialized)
			{
				return false;
			}
			if (targets.Count == 0)
			{
				return false;
			}
			foreach (KeyValuePair<string, int> kvp in targets)
			{
				string blockTypeId = kvp.Key;
				int requiredCount = kvp.Value;
				if (!progress.TryGetValue(blockTypeId, out var currentCount))
				{
					return false;
				}
				if (currentCount < requiredCount)
				{
					return false;
				}
			}
			return true;
		}

		public (int current, int required) GetProgress(string blockTypeId)
		{
			if (string.IsNullOrEmpty(blockTypeId))
			{
				return (0, 0);
			}
			int c;
			int current = (progress.TryGetValue(blockTypeId, out c) ? c : 0);
			int r;
			int required = (targets.TryGetValue(blockTypeId, out r) ? r : 0);
			return (current, required);
		}

		public IEnumerable<(string typeId, int current, int required)> GetAllProgress()
		{
			foreach (KeyValuePair<string, int> kvp in targets)
			{
				string typeId = kvp.Key;
				int required = kvp.Value;
				int c;
				int current = (progress.TryGetValue(typeId, out c) ? c : 0);
				yield return (typeId, current, required);
			}
		}
	}
}
