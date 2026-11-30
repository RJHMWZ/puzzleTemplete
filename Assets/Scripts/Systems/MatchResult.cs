using System;
using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 匹配结果
    /// 使用对象池减少 GC 压力
    /// </summary>
    public class MatchResult
    {
        // 对象池
        private static readonly Stack<MatchResult> pool = new Stack<MatchResult>(16);
        private static readonly object poolLock = new object();

        /// <summary>
        /// 产生此匹配的规则
        /// </summary>
        public IMatchRule Rule { get; set; }

        /// <summary>
        /// 匹配的所有格子位置（使用数组避免 List 扩容）
        /// </summary>
        public Vector2Int[] MatchedPositions { get; private set; }

        /// <summary>
        /// 实际匹配数量
        /// </summary>
        public int PositionCount { get; private set; }

        /// <summary>
        /// 此匹配的分数
        /// </summary>
        public int Score { get; set; }

        /// <summary>
        /// 匹配类型描述
        /// </summary>
        public string MatchType { get; set; }

        /// <summary>
        /// 获取匹配的方块数量
        /// </summary>
        public int Count => PositionCount;

        // 预分配的数组大小（足够容纳一行或一列）
        private const int DEFAULT_CAPACITY = 16;

        private MatchResult()
        {
            MatchedPositions = new Vector2Int[DEFAULT_CAPACITY];
            PositionCount = 0;
            Score = 0;
            MatchType = string.Empty;
        }

        /// <summary>
        /// 从对象池获取实例
        /// </summary>
        public static MatchResult Get()
        {
            lock (poolLock)
            {
                if (pool.Count > 0)
                {
                    var result = pool.Pop();
                    result.Reset();
                    return result;
                }
            }
            return new MatchResult();
        }

        /// <summary>
        /// 从对象池获取并初始化
        /// </summary>
        public static MatchResult Get(IMatchRule rule, int score = 0, string matchType = "")
        {
            var result = Get();
            result.Rule = rule;
            result.Score = score;
            result.MatchType = matchType;
            return result;
        }

        /// <summary>
        /// 归还到对象池
        /// </summary>
        public void Return()
        {
            lock (poolLock)
            {
                if (pool.Count < Constants.MATCH_RESULT_POOL_SIZE) // 使用常量限制池大小
                {
                    pool.Push(this);
                }
            }
        }

        /// <summary>
        /// 批量归还
        /// </summary>
        public static void ReturnAll(List<MatchResult> results)
        {
            if (results == null) return;
            foreach (var result in results)
            {
                result?.Return();
            }
            results.Clear();
        }

        /// <summary>
        /// 添加匹配位置
        /// </summary>
        public void AddPosition(Vector2Int pos)
        {
            if (PositionCount >= MatchedPositions.Length)
            {
                // 扩容（很少发生）
                var newArray = new Vector2Int[MatchedPositions.Length * 2];
                Array.Copy(MatchedPositions, newArray, PositionCount);
                MatchedPositions = newArray;
            }
            MatchedPositions[PositionCount++] = pos;
        }

        /// <summary>
        /// 添加一行的所有位置
        /// </summary>
        public void AddRow(int y, int width)
        {
            EnsureCapacity(width);
            for (int x = 0; x < width; x++)
            {
                MatchedPositions[PositionCount++] = new Vector2Int(x, y);
            }
        }

        /// <summary>
        /// 添加一列的所有位置
        /// </summary>
        public void AddColumn(int x, int height)
        {
            EnsureCapacity(height);
            for (int y = 0; y < height; y++)
            {
                MatchedPositions[PositionCount++] = new Vector2Int(x, y);
            }
        }

        /// <summary>
        /// 确保容量足够
        /// </summary>
        private void EnsureCapacity(int additionalCount)
        {
            int required = PositionCount + additionalCount;
            if (required > MatchedPositions.Length)
            {
                int newSize = Math.Max(MatchedPositions.Length * 2, required);
                var newArray = new Vector2Int[newSize];
                Array.Copy(MatchedPositions, newArray, PositionCount);
                MatchedPositions = newArray;
            }
        }

        /// <summary>
        /// 重置状态
        /// </summary>
        private void Reset()
        {
            Rule = null;
            PositionCount = 0;
            Score = 0;
            MatchType = string.Empty;
        }

        /// <summary>
        /// 获取位置迭代器（避免数组复制）
        /// </summary>
        public PositionEnumerator GetPositions() => new PositionEnumerator(this);

        public struct PositionEnumerator
        {
            private readonly MatchResult result;
            private int index;

            public PositionEnumerator(MatchResult result)
            {
                this.result = result;
                this.index = -1;
            }

            public Vector2Int Current => result.MatchedPositions[index];
            public bool MoveNext() => ++index < result.PositionCount;
            public PositionEnumerator GetEnumerator() => this;
        }
    }
}
