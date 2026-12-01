using MechanicPuzzle.Shared;

namespace MechanicPuzzle.Preview
{
	public struct MechanicTriggerContext
	{
		public MechanicBoardRuntime board;

		public MechanicCell cell;

		public MechanicBlock block;

		public bool isOverlay;

		public int damage;
	}
}
