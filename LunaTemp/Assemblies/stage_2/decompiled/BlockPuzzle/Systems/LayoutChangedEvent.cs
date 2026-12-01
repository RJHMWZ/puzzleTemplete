using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class LayoutChangedEvent : IEvent
	{
		public Chessboard Chessboard { get; set; }

		public int ChessboardIndex { get; set; }

		public string SlotId { get; set; }

		public int NewLayoutIndex { get; set; }

		public GridConfigEntry NewGridEntry { get; set; }

		public LayoutChangedEvent(Chessboard chessboard, int chessboardIndex, string slotId, int newLayoutIndex, GridConfigEntry newGridEntry)
		{
			Chessboard = chessboard;
			ChessboardIndex = chessboardIndex;
			SlotId = slotId;
			NewLayoutIndex = newLayoutIndex;
			NewGridEntry = newGridEntry;
		}
	}
}
