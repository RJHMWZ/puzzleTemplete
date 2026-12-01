using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class MatchFoundEvent : IEvent
	{
		public MatchResult Match { get; set; }

		public Chessboard Chessboard { get; set; }

		public MatchFoundEvent(MatchResult match, Chessboard chessboard)
		{
			Match = match;
			Chessboard = chessboard;
		}
	}
}
