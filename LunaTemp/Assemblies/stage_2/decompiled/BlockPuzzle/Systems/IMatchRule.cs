using System.Collections.Generic;
using BlockPuzzle.Core;

namespace BlockPuzzle.Systems
{
	public interface IMatchRule
	{
		List<MatchResult> FindMatches(Chessboard chessboard);
	}
}
