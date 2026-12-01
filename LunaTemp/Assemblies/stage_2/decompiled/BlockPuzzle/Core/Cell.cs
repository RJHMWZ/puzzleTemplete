namespace BlockPuzzle.Core
{
	public class Cell
	{
		public CellState State { get; set; }

		public Block? CurrentBlock { get; set; }

		public int ShapeId { get; set; }

		public bool IsEmpty => (!CurrentBlock.HasValue || !CurrentBlock.Value.IsValid) && State == CellState.Available;

		public bool CanPlaceBlock => State == CellState.Available && (!CurrentBlock.HasValue || !CurrentBlock.Value.IsValid);

		public Cell()
		{
			State = CellState.Available;
			CurrentBlock = null;
			ShapeId = 0;
		}

		public void Clear()
		{
			CurrentBlock = null;
			ShapeId = 0;
		}
	}
}
