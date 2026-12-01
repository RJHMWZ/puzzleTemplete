using BlockPuzzle.Infrastructure;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ScoreChangedEvent : IEvent
	{
		public int CurrentScore;

		public int PreviousScore;

		public int Delta;

		public int BaseScore;

		public float Multiplier;

		public ScoreSource Source;

		public Vector3 Position;
	}
}
