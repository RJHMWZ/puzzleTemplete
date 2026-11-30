using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 布局管理器 - 管理每个棋盘槽位的独立布局切换
    /// 
    /// 使用方式：
    /// 1. 初始化时传入 LevelConfig
    /// 2. 游戏开始时调用 GetAllCurrentGrids() 获取所有槽位的初始布局
    /// 3. 某个槽位全消时调用 OnSlotCleared(slotId) 切换该槽位到下一个布局
    /// </summary>
    public class LayoutManager
    {
        private LevelConfig levelConfig;
        
        // 每个槽位当前的布局序号
        private Dictionary<string, int> slotLayoutIndices = new Dictionary<string, int>();
        
        /// <summary>
        /// 槽位布局切换事件
        /// 参数：slotId, 新的GridConfigEntry（可能为null表示没有更多布局）
        /// </summary>
        public event System.Action<string, GridConfigEntry> OnSlotLayoutChanged;

        public LayoutManager(LevelConfig config)
        {
            levelConfig = config;
            Reset();
        }

        /// <summary>
        /// 重置所有槽位到初始布局
        /// </summary>
        public void Reset()
        {
            slotLayoutIndices.Clear();
            
            var slotIds = levelConfig.GetAllSlotIds();
            foreach (var slotId in slotIds)
            {
                slotLayoutIndices[slotId] = 0;
            }
            
            Debug.Log($"[LayoutManager] 重置完成，共 {slotIds.Count} 个槽位");
        }

        /// <summary>
        /// 获取指定槽位当前的布局序号
        /// </summary>
        public int GetCurrentLayoutIndex(string slotId)
        {
            return slotLayoutIndices.TryGetValue(slotId, out int index) ? index : 0;
        }

        /// <summary>
        /// 获取指定槽位当前的棋盘配置
        /// </summary>
        public GridConfigEntry GetCurrentGridForSlot(string slotId)
        {
            int layoutIndex = GetCurrentLayoutIndex(slotId);
            return levelConfig.GetGridForSlot(slotId, layoutIndex);
        }

        /// <summary>
        /// 获取所有槽位当前的棋盘配置
        /// </summary>
        public Dictionary<string, GridConfigEntry> GetAllCurrentGrids()
        {
            var result = new Dictionary<string, GridConfigEntry>();
            
            foreach (var kvp in slotLayoutIndices)
            {
                var grid = levelConfig.GetGridForSlot(kvp.Key, kvp.Value);
                if (grid != null)
                {
                    result[kvp.Key] = grid;
                }
            }
            
            return result;
        }

        /// <summary>
        /// 指定槽位全消时调用，切换到下一个布局
        /// </summary>
        /// <param name="slotId">槽位ID</param>
        /// <returns>新的棋盘配置（null表示没有更多布局）</returns>
        public GridConfigEntry OnSlotCleared(string slotId)
        {
            if (!slotLayoutIndices.ContainsKey(slotId))
            {
                Debug.LogWarning($"[LayoutManager] 未知的槽位: {slotId}");
                return null;
            }
            
            int currentIndex = slotLayoutIndices[slotId];
            int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(slotId);
            
            if (currentIndex >= maxIndex)
            {
                Debug.Log($"[LayoutManager] 槽位 {slotId} 没有更多布局，保持当前布局 {currentIndex}");
                return GetCurrentGridForSlot(slotId);
            }
            
            // 切换到下一个布局
            int newIndex = currentIndex + 1;
            slotLayoutIndices[slotId] = newIndex;
            
            var newGrid = levelConfig.GetGridForSlot(slotId, newIndex);
            
            Debug.Log($"[LayoutManager] 槽位 {slotId} 切换到布局 {newIndex}" + 
                      (newGrid != null ? $"，棋盘: {newGrid.GridName}" : "，无棋盘"));
            
            OnSlotLayoutChanged?.Invoke(slotId, newGrid);
            
            return newGrid;
        }

        /// <summary>
        /// 检查指定槽位是否还有下一个布局
        /// </summary>
        public bool HasNextLayout(string slotId)
        {
            if (!slotLayoutIndices.TryGetValue(slotId, out int currentIndex))
                return false;
            
            int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(slotId);
            return currentIndex < maxIndex;
        }

        /// <summary>
        /// 强制设置指定槽位的布局序号
        /// </summary>
        public void SetSlotLayoutIndex(string slotId, int layoutIndex)
        {
            if (!slotLayoutIndices.ContainsKey(slotId))
            {
                Debug.LogWarning($"[LayoutManager] 未知的槽位: {slotId}");
                return;
            }
            
            int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(slotId);
            layoutIndex = Mathf.Clamp(layoutIndex, 0, maxIndex);
            
            slotLayoutIndices[slotId] = layoutIndex;
            
            var newGrid = levelConfig.GetGridForSlot(slotId, layoutIndex);
            OnSlotLayoutChanged?.Invoke(slotId, newGrid);
        }

        /// <summary>
        /// 获取调试信息
        /// </summary>
        public string GetDebugInfo()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("[LayoutManager] 槽位状态:");
            
            foreach (var kvp in slotLayoutIndices)
            {
                int maxIndex = levelConfig.GetMaxLayoutIndexForSlot(kvp.Key);
                var grid = GetCurrentGridForSlot(kvp.Key);
                string gridName = grid?.GridName ?? "无";
                sb.AppendLine($"  {kvp.Key}: 布局 {kvp.Value}/{maxIndex}, 棋盘: {gridName}");
            }
            
            return sb.ToString();
        }
    }
}
