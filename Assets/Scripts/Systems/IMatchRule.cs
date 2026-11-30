using System.Collections.Generic;
using BlockPuzzle.Core;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 消除规则接口
    /// 定义方块匹配和消除逻辑的规则
    /// </summary>
    public interface IMatchRule
    {
        /// <summary>
        /// 在棋盘中查找所有匹配
        /// </summary>
        /// <param name="chessboard">要检查的棋盘</param>
        /// <returns>所有匹配结果的列表</returns>
        List<MatchResult> FindMatches(Chessboard chessboard);
    }
}
