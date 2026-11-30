using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 收集追踪器 - 负责追踪收集型方块的收集进度
    /// </summary>
    public class CollectionTracker
    {
        // 目标配置: BlockTypeId -> RequiredCount
        private Dictionary<string, int> targets;
        
        // 当前进度: BlockTypeId -> CollectedCount
        private Dictionary<string, int> progress;
        
        private IEventBus eventBus;
        private bool isInitialized;
        
        public CollectionTracker()
        {
            targets = new Dictionary<string, int>();
            progress = new Dictionary<string, int>();
            isInitialized = false;
        }
        
        /// <summary>
        /// 初始化收集追踪器
        /// </summary>
        /// <param name="goals">收集目标数组</param>
        /// <param name="eventBus">事件总线</param>
        public void Initialize(CollectionGoal[] goals, IEventBus eventBus)
        {
            this.eventBus = eventBus;
            targets.Clear();
            progress.Clear();
            
            if (goals != null)
            {
                foreach (var goal in goals)
                {
                    if (goal == null) continue;
                    
                    if (string.IsNullOrEmpty(goal.BlockTypeId))
                        continue;
                    
                    int requiredCount = goal.RequiredCount;
                    if (requiredCount <= 0)
                        requiredCount = 1;
                    
                    targets[goal.BlockTypeId] = requiredCount;
                    progress[goal.BlockTypeId] = 0;
                }
            }
            
            isInitialized = true;
        }
        
        /// <summary>
        /// 重置收集进度
        /// </summary>
        public void Reset()
        {
            var keys = new List<string>(progress.Keys);
            foreach (var key in keys)
            {
                progress[key] = 0;
            }
        }
        
        /// <summary>
        /// 处理方块销毁事件
        /// </summary>
        /// <param name="evt">方块销毁事件</param>
        public void OnBlockDestroyed(BlockDestroyedEvent evt)
        {
            if (!isInitialized) return;
            if (evt?.Block.Type == null) return;
            
            string blockTypeId = evt.Block.Type.TypeId;
            Collect(blockTypeId);
        }

        /// <summary>
        /// 由机制运行时直接登记收集（例如对象先从棋盘移除再飞向目标）。
        /// </summary>
        public bool Collect(string blockTypeId, int count = 1)
        {
            if (!isInitialized) return false;
            if (string.IsNullOrEmpty(blockTypeId)) return false;
            if (!targets.ContainsKey(blockTypeId)) return false;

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
                    IsGoalCompleted = currentCount >= requiredCount,
                    IsAllGoalsCompleted = IsAllCompleted()
                });
            }

            return true;
        }
        
        /// <summary>
        /// 检查是否所有目标都已完成
        /// </summary>
        /// <returns>所有目标完成返回true，否则返回false</returns>
        public bool IsAllCompleted()
        {
            if (!isInitialized) return false;
            if (targets.Count == 0) return false;
            
            foreach (var kvp in targets)
            {
                string blockTypeId = kvp.Key;
                int requiredCount = kvp.Value;
                
                if (!progress.TryGetValue(blockTypeId, out int currentCount))
                    return false;
                
                if (currentCount < requiredCount)
                    return false;
            }
            
            return true;
        }
        
        /// <summary>
        /// 获取指定方块类型的收集进度
        /// </summary>
        /// <param name="blockTypeId">方块类型ID</param>
        /// <returns>当前数量和目标数量的元组</returns>
        public (int current, int required) GetProgress(string blockTypeId)
        {
            if (string.IsNullOrEmpty(blockTypeId)) return (0, 0);
            
            int current = progress.TryGetValue(blockTypeId, out int c) ? c : 0;
            int required = targets.TryGetValue(blockTypeId, out int r) ? r : 0;
            
            return (current, required);
        }
        
        /// <summary>
        /// 获取所有目标的收集进度
        /// </summary>
        /// <returns>所有目标的进度枚举</returns>
        public IEnumerable<(string typeId, int current, int required)> GetAllProgress()
        {
            foreach (var kvp in targets)
            {
                string typeId = kvp.Key;
                int required = kvp.Value;
                int current = progress.TryGetValue(typeId, out int c) ? c : 0;
                
                yield return (typeId, current, required);
            }
        }
        
        /// <summary>
        /// 获取目标数量
        /// </summary>
        public int GoalCount => targets.Count;
        
        /// <summary>
        /// 是否已初始化
        /// </summary>
        public bool IsInitialized => isInitialized;
    }
}
