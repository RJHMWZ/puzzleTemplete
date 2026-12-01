using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class BlockDestroyedEvent : IEvent
	{
		public Block Block { get; set; }

		public Chessboard Chessboard { get; set; }

		public Vector2Int Position { get; set; }

		public BlockDestroyedEvent(Block block, Chessboard chessboard, Vector2Int position)
		{
			Block = block;
			Chessboard = chessboard;
			Position = position;
		}
	}
}
