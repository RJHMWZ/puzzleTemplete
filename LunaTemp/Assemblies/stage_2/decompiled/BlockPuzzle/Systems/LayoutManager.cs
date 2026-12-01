using System;
using System.Collections.Generic;
using System.Text;
using BlockPuzzle.Configs;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class LayoutManager
	{
		private LevelConfig levelConfig;

		private Dictionary<string, int> slotLayoutIndices = new Dictionary<string, int>();

		public event Action<string, GridConfigEntry> OnSlotLayoutChanged;

		public LayoutManager(LevelConfig config)
		{
			levelConfig = config;
			Reset();
		}

		public void Reset()
		{
			slotLayoutIndices.Clear();
			List<string> slotIds = levelConfig.GetAllSlotIds();
			foreach (string slotId in slotIds)
			{
				slotLayoutIndices[slotId] = 0;
			}
			Debug.Log($"[LayoutManager] 重置完成，共 {slotIds.Count} 个槽位");
		}

		public int GetCurrentLayoutIndex(string slotId)
		{
			int index;
			return slotLayoutIndices.TryGetValue(slotId, out index) ? index : 0;
		}

		public GridConfigEntry GetCurrentGridForSlot(string slotId)
		{
			int layoutIndex = GetCurrentLayoutIndex(slotId);
			return levelConfig.GetGridForSlot(slotId, layoutIndex);
		}

		public Dictionary<string, GridConfigEntry> GetAllCurrentGrids()
		{
			Dictionary<string, GridConfigEntry> result = new Dictionary<string, GridConfigEntry>();
			foreach (KeyValuePair<string, int> kvp in slotLayoutIndices)
			{
				GridConfigEntry grid = levelConfig.GetGridForSlot(kvp.Key, kvp.Value);
				if (grid != null)
				{
					result[kvp.Key] = grid;
				}
			}
			return result;
		}

		public GridConfigEntry OnSlotCleared(string slotId)
		{
			if (!slotLayoutIndices.ContainsKey(slotId))
			{
				Debug.LogWarning("[LayoutManager] 未知的槽位: " + slotId);
				return null;
			}
			int currentIndex = slotLayoutIndices[slotId];
			int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(slotId);
			if (currentIndex >= maxIndex)
			{
				Debug.Log($"[LayoutManager] 槽位 {slotId} 没有更多布局，保持当前布局 {currentIndex}");
				return GetCurrentGridForSlot(slotId);
			}
			int newIndex = currentIndex + 1;
			slotLayoutIndices[slotId] = newIndex;
			GridConfigEntry newGrid = levelConfig.GetGridForSlot(slotId, newIndex);
			Debug.Log($"[LayoutManager] 槽位 {slotId} 切换到布局 {newIndex}" + ((newGrid != null) ? ("，棋盘: " + newGrid.GridName) : "，无棋盘"));
			this.OnSlotLayoutChanged?.Invoke(slotId, newGrid);
			return newGrid;
		}

		public bool HasNextLayout(string slotId)
		{
			if (!slotLayoutIndices.TryGetValue(slotId, out var currentIndex))
			{
				return false;
			}
			int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(slotId);
			return currentIndex < maxIndex;
		}

		public void SetSlotLayoutIndex(string slotId, int layoutIndex)
		{
			if (!slotLayoutIndices.ContainsKey(slotId))
			{
				Debug.LogWarning("[LayoutManager] 未知的槽位: " + slotId);
				return;
			}
			int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(slotId);
			layoutIndex = Mathf.Clamp(layoutIndex, 0, maxIndex);
			slotLayoutIndices[slotId] = layoutIndex;
			GridConfigEntry newGrid = levelConfig.GetGridForSlot(slotId, layoutIndex);
			this.OnSlotLayoutChanged?.Invoke(slotId, newGrid);
		}

		public string GetDebugInfo()
		{
			StringBuilder sb = new StringBuilder();
			sb.AppendLine("[LayoutManager] 槽位状态:");
			foreach (KeyValuePair<string, int> kvp in slotLayoutIndices)
			{
				int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(kvp.Key);
				string gridName = GetCurrentGridForSlot(kvp.Key)?.GridName ?? "无";
				sb.AppendLine($"  {kvp.Key}: 布局 {kvp.Value}/{maxIndex}, 棋盘: {gridName}");
			}
			return sb.ToString();
		}
	}
}
