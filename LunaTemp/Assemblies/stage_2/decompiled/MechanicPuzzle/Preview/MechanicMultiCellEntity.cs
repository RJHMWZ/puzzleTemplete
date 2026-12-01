using MechanicPuzzle.Shared;

namespace MechanicPuzzle.Preview
{
	public class MechanicMultiCellEntity
	{
		public int id;

		public MechanicBlock block;

		public int anchorX;

		public int anchorY;

		public int width;

		public int height;

		public bool isOverlay;

		public bool[,] cupHolderCups;

		public bool[,] targetBoxItems;

		public int Type => (block != null) ? block.type : 0;

		public int Variant => (block != null) ? block.variant : 0;
	}
}
