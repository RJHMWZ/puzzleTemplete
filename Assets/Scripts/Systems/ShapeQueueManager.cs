using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 形状队列管理器 - 管理形状生成队列
    /// 
    /// 两种模式：
    /// 1. 流式模式（Stream）：放一个取一个，指定轮次不足时从随机池补充
    /// 2. 批次模式（Batch）：每次取固定数量，当前批次全部放置后再取下一批
    /// </summary>
    public class ShapeQueueManager
    {
        private LevelConfig levelConfig;
        private int currentRound = 1;
        private Queue<SpawnRule> currentRoundQueue = new Queue<SpawnRule>();
        private System.Random random = new System.Random();
        
        // 批次模式：当前批次的形状
        private List<ShapeVariant> currentBatch = new List<ShapeVariant>();
        private int batchSize = 3; // 默认批次大小，由外部设置
        private int pendingInBatch = 0; // 当前批次中待放置的数量
        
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

        /// <summary>
        /// 设置批次大小（通常等于自动填充Grid的数量）
        /// </summary>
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

        /// <summary>
        /// 通知一个形状已被放置
        /// </summary>
        public void OnShapePlaced()
        {
            if (pendingInBatch > 0)
                pendingInBatch--;
        }

        /// <summary>
        /// 撤销上一次获取的形状（用于生成的形状无法放置时被丢弃）
        /// </summary>
        public void RevertLastShape()
        {
            if (pendingInBatch > 0)
                pendingInBatch--;
        }

        /// <summary>
        /// 尝试获取下一个形状
        /// </summary>
        public bool TryGetNextShape(out ShapeVariant variant)
        {
            variant = null;
            
            if (IsBatchMode)
                return TryGetNextShapeBatchMode(out variant);
            else
                return TryGetNextShapeStreamMode(out variant);
        }
        
        /// <summary>
        /// 流式模式：放一个取一个
        /// </summary>
        private bool TryGetNextShapeStreamMode(out ShapeVariant variant)
        {
            variant = null;
            
            // 1. 当前轮次队列有形状，直接取
            if (currentRoundQueue.Count > 0)
            {
                var rule = currentRoundQueue.Dequeue();
                variant = levelConfig.GetVariant(rule.VariantId);
                if (variant != null) pendingInBatch++;
                return variant != null;
            }
            
            // 2. 尝试加载下一轮
            while (currentRound < levelConfig.MaxRoundNumber)
            {
                currentRound++;
                LoadRound(currentRound);
                
                if (currentRoundQueue.Count > 0)
                {
                    var rule = currentRoundQueue.Dequeue();
                    variant = levelConfig.GetVariant(rule.VariantId);
                    if (variant != null) pendingInBatch++;
                    return variant != null;
                }
            }
            
            // 3. 所有轮次用完，从随机池获取
            variant = GetRandomFromPool();
            if (variant != null) pendingInBatch++;
            return variant != null;
        }
        
        /// <summary>
        /// 批次模式：每次取固定数量，当前批次全部放置后再取下一批
        /// </summary>
        private bool TryGetNextShapeBatchMode(out ShapeVariant variant)
        {
            variant = null;
            
            // 1. 当前批次还有形状，直接取
            if (currentBatch.Count > 0)
            {
                variant = currentBatch[0];
                currentBatch.RemoveAt(0);
                pendingInBatch++;
                return true;
            }
            
            // 2. 批次空了，检查是否还有待放置的
            if (pendingInBatch > 0)
            {
                // 等待当前批次全部放置完
                return false;
            }
            
            // 3. 加载下一批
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
        
        /// <summary>
        /// 加载下一批形状
        /// </summary>
        private void LoadNextBatch()
        {
            currentBatch.Clear();
            int needed = batchSize;
            
            // 从指定轮次获取
            while (needed > 0 && currentRound <= levelConfig.MaxRoundNumber)
            {
                // 当前轮次队列有形状
                while (needed > 0 && currentRoundQueue.Count > 0)
                {
                    var rule = currentRoundQueue.Dequeue();
                    var variant = levelConfig.GetVariant(rule.VariantId);
                    if (variant != null)
                    {
                        currentBatch.Add(variant);
                        needed--;
                    }
                }
                
                // 当前轮次用完，尝试下一轮
                if (needed > 0 && currentRoundQueue.Count == 0)
                {
                    // 如果不允许从随机池补充，且还在指定轮次内，就停止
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
            
            // 进入随机模式后，从随机池补充
            if (currentRound > levelConfig.MaxRoundNumber)
            {
                while (needed > 0)
                {
                    var variant = GetRandomFromPool();
                    if (variant != null)
                    {
                        currentBatch.Add(variant);
                        needed--;
                    }
                    else
                    {
                        break; // 随机池也空了
                    }
                }
            }
            
            Debug.Log($"[ShapeQueue] 加载批次，数量: {currentBatch.Count}, 轮次: {currentRound}");
        }

        /// <summary>
        /// 批量获取形状
        /// </summary>
        public List<ShapeVariant> GetShapes(int count)
        {
            var result = new List<ShapeVariant>();
            for (int i = 0; i < count; i++)
            {
                if (TryGetNextShape(out var variant))
                    result.Add(variant);
                else
                    break;
            }
            return result;
        }

        private void LoadRound(int round)
        {
            currentRoundQueue.Clear();
            
            var roundConfig = levelConfig.GetRoundConfig(round);
            if (roundConfig?.SpawnRules == null) return;
            
            foreach (var rule in roundConfig.SpawnRules)
                currentRoundQueue.Enqueue(rule);
            
            Debug.Log($"[ShapeQueue] 加载轮次 {round}，形状数量: {roundConfig.SpawnRules.Length}");
        }

        private ShapeVariant GetRandomFromPool()
        {
            var poolConfig = levelConfig.GetRandomPoolConfig();
            if (poolConfig?.SpawnRules == null || poolConfig.SpawnRules.Length == 0)
                return null;
            
            int totalWeight = poolConfig.TotalWeight;
            int randomValue = random.Next(totalWeight);
            int currentWeight = 0;
            
            foreach (var rule in poolConfig.SpawnRules)
            {
                currentWeight += Mathf.Max(1, rule.Weight);
                if (randomValue < currentWeight)
                    return levelConfig.GetVariant(rule.VariantId);
            }
            
            return levelConfig.GetVariant(poolConfig.SpawnRules[0].VariantId);
        }

        /// <summary>
        /// 外部轮次耗尽后直接从模板随机池获取，不再重放模板指定轮次。
        /// </summary>
        public bool TryGetRandomShape(out ShapeVariant variant)
        {
            variant = GetRandomFromPool();
            return variant != null;
        }

        public string GetDebugInfo()
        {
            string mode = IsBatchMode ? "批次模式" : "流式模式";
            string roundInfo = IsInRandomMode ? "随机模式" : $"轮次 {currentRound}";
            return $"[ShapeQueue] {mode}, {roundInfo}, 队列: {RemainingInCurrentRound}, 批次待放置: {pendingInBatch}";
        }
    }
}
