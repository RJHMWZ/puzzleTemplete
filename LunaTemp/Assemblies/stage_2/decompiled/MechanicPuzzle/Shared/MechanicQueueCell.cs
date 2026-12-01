namespace MechanicPuzzle.Shared
{
	public struct MechanicQueueCell
	{
		public int x;

		public int y;

		public int colorVariant;

		public MechanicQueueCell(int x, int y, int colorVariant)
		{
			this.x = x;
			this.y = y;
			this.colorVariant = colorVariant;
		}
	}
}
