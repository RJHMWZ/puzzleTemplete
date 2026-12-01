using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ComboEvent : IEvent
	{
		public int ComboCount { get; set; }

		public int Score { get; set; }

		public Vector3 Position { get; set; }

		public Chessboard Chessboard { get; set; }

		public ComboEvent(int comboCount, int score, Vector3 position, Chessboard chessboard = null)
		{
			ComboCount = comboCount;
			Score = score;
			Position = position;
			Chessboard = chessboard;
		}
	}
}
