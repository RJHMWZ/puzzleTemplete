using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 消除执行器
    /// 负责查找匹配并执行消除操作
    /// </summary>
    public class MatchExecutor
    {
        public delegate bool BlockClearInterceptor(Chessboard chessboard, Vector2Int position, Block block);
        public static BlockClearInterceptor BeforeBlockClear;

        private IEventBus eventBus;
        private List<IMatchRule> defaultRules;
        
        // 缓存的列表，避免每次调用都分配内存
        private readonly List<IMatchRule> cachedRules = new List<IMatchRule>(8);
        private readonly HashSet<Vector2Int> cachedPositionsToClean = new HashSet<Vector2Int>();
        private readonly List<int> cachedClearedRows = new List<int>(10);
        private readonly List<int> cachedClearedColumns = new List<int>(10);

        public MatchExecutor(IEventBus eventBus)
        {
            this.eventBus = eventBus;
            this.defaultRules = new List<IMatchRule>();
        }

        public void AddDefaultRule(IMatchRule rule)
        {
            if (rule != null && !defaultRules.Contains(rule))
            {
                defaultRules.Add(rule);
            }
        }

        public void ClearDefaultRules()
        {
            defaultRules.Clear();
        }

        /// <summary>
        /// 在棋盘中查找所有匹配
        /// </summary>
        public List<MatchResult> FindMatches(Chessboard chessboard)
        {
            var allMatches = new List<MatchResult>();

            if (chessboard == null)
            {
                return allMatches;
            }

            var rules = GetRulesForChessboard(chessboard);

            foreach (var rule in rules)
            {
                if (rule != null)
                {
                    var matches = rule.FindMatches(chessboard);
                    if (matches != null)
                    {
                        allMatches.AddRange(matches);
                    }
                }
            }

            return allMatches;
        }

        /// <summary>
        /// 执行消除操作
        /// </summary>
        /// <returns>消除获得的总分数</returns>
        public int ExecuteMatches(Chessboard chessboard, List<MatchResult> matches, string sourceShapeMainBlockTypeId = null)
        {
            if (chessboard == null || matches == null || matches.Count == 0)
            {
                return 0;
            }

            int totalBlocksCleared = 0;
            int totalScore = 0;

            // 使用缓存的集合，避免每次都分配内存
            cachedPositionsToClean.Clear();
            cachedClearedRows.Clear();
            cachedClearedColumns.Clear();

            foreach (var match in matches)
            {
                if (match == null)
                {
                    continue;
                }

                // 触发匹配发现事件
                eventBus?.Publish(new MatchFoundEvent(match, chessboard));

                totalScore += match.Score;
                
                // 解析 MatchType 以提取行/列信息
                if (!string.IsNullOrEmpty(match.MatchType))
                {
                    if (match.MatchType.StartsWith("Row_"))
                    {
                        if (int.TryParse(match.MatchType.Substring(4), out int rowIndex))
                        {
                            if (!cachedClearedRows.Contains(rowIndex))
                            {
                                cachedClearedRows.Add(rowIndex);
                            }
                        }
                    }
                    else if (match.MatchType.StartsWith("Column_"))
                    {
                        if (int.TryParse(match.MatchType.Substring(7), out int colIndex))
                        {
                            if (!cachedClearedColumns.Contains(colIndex))
                            {
                                cachedClearedColumns.Add(colIndex);
                            }
                        }
                    }
                }

                // 使用迭代器避免数组复制
                foreach (var pos in match.GetPositions())
                {
                    cachedPositionsToClean.Add(pos);
                }
            }

            // 执行清除
            foreach (var pos in cachedPositionsToClean)
            {
                if (!chessboard.IsValidPosition(pos))
                {
                    continue;
                }

                Cell cell = chessboard.Cells[pos.x, pos.y];
                var block = cell.CurrentBlock;

                if (block.HasValue && block.Value.IsValid)
                {
                    if (BeforeBlockClear != null && BeforeBlockClear(chessboard, pos, block.Value))
                    {
                        continue;
                    }

                    // 触发方块销毁事件
                    eventBus?.Publish(new BlockDestroyedEvent(block.Value, chessboard, pos));

                    // 清除格子
                    chessboard.ClearCell(pos);
                    totalBlocksCleared++;
                }
            }

            // 触发消除完成事件（包含行列信息）
            if (totalBlocksCleared > 0)
            {
                // 发布通用消除事件（任何规则触发消除都会发布）
                var clearedPositionsList = new List<Vector2Int>(cachedPositionsToClean);
                eventBus?.Publish(new MatchClearedEvent(matches.Count, totalBlocksCleared, totalScore, chessboard, clearedPositionsList, sourceShapeMainBlockTypeId));
                
                // 发布行列消除事件（保持向后兼容）
                eventBus?.Publish(new LinesClearedEvent(
                    matches.Count,
                    totalBlocksCleared,
                    totalScore,
                    chessboard,
                    cachedClearedRows,
                    cachedClearedColumns,
                    Vector2Int.zero,
                    false,
                    clearedPositionsList,
                    sourceShapeMainBlockTypeId));
            }

            // 归还 MatchResult 到对象池
            MatchResult.ReturnAll(matches);

            return totalScore;
        }
        
        /// <summary>
        /// 计算消除位置的中心点
        /// </summary>
        private Vector3 CalculateCenterPosition(HashSet<Vector2Int> positions, Chessboard chessboard)
        {
            if (positions == null || positions.Count == 0)
            {
                return Vector3.zero;
            }
            
            float sumX = 0, sumY = 0;
            foreach (var pos in positions)
            {
                sumX += pos.x;
                sumY += pos.y;
            }
            
            float avgX = sumX / positions.Count;
            float avgY = sumY / positions.Count;
            
            // 转换为世界坐标（简单估算，实际位置由 EffectManager 处理）
            float cellSize = chessboard?.ActualCellSize ?? 50f;
            float spacing = chessboard?.Config?.CellSpacing ?? 2f;
            
            return new Vector3(
                avgX * (cellSize + spacing) / 100f,
                avgY * (cellSize + spacing) / 100f,
                0
            );
        }
        
        /// <summary>
        /// 查找并执行消除
        /// </summary>
        public bool FindAndExecuteMatches(Chessboard chessboard, string sourceShapeMainBlockTypeId = null)
        {
            var matches = FindMatches(chessboard);
            if (matches.Count > 0)
            {
                ExecuteMatches(chessboard, matches, sourceShapeMainBlockTypeId);
                return true;
            }
            return false;
        }

        private List<IMatchRule> GetRulesForChessboard(Chessboard chessboard)
        {
            cachedRules.Clear();

            if (chessboard.Config != null && chessboard.Config.MatchRuleConfigs != null)
            {
                foreach (var ruleConfig in chessboard.Config.MatchRuleConfigs)
                {
                    if (ruleConfig is IMatchRule matchRule)
                    {
                        cachedRules.Add(matchRule);
                    }
                }
            }

            if (cachedRules.Count == 0)
            {
                cachedRules.AddRange(defaultRules);
            }

            return cachedRules;
        }
    }
}
