using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class BlockClearVisualReachedEvent : IEvent
	{
		public Block Block { get; }

		public Chessboard Chessboard { get; }

		public Vector2Int Position { get; }

		public bool SnapshotClaimed { get; set; }

		public BlockClearVisualReachedEvent(Block block, Chessboard chessboard, Vector2Int position)
		{
			Block = block;
			Chessboard = chessboard;
			Position = position;
		}
	}
}
