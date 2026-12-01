namespace MechanicPuzzle.Shared
{
	public class MechanicCell
	{
		public int x;

		public int y;

		public MechanicBlock baseBlock;

		public MechanicBlock overlayBlock;

		public int multiCellOwnerId;

		public bool isMultiCellAnchor;

		public int crystalPathOwnerId;

		public int crystalPathIndex;

		public int pipePathOwnerId;

		public int pipePathIndex;

		public int curtainOwnerId;

		public bool HasBase => baseBlock != null;

		public bool HasOverlay => overlayBlock != null;

		public bool HasMultiCell => multiCellOwnerId > 0;

		public bool HasCrystalPath => crystalPathOwnerId > 0;

		public bool HasPipePath => pipePathOwnerId > 0;

		public bool HasCurtain => curtainOwnerId > 0;
	}
}
