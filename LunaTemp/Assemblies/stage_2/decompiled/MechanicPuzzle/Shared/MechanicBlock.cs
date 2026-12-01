namespace MechanicPuzzle.Shared
{
	public class MechanicBlock
	{
		public int type;

		public int variant;

		public int hp;

		public int state;

		public int visualVariant;

		public int direction;

		public int color;

		public bool isOverlay;

		public string projectBlockTypeId;

		public int[] blockGroupVariants;

		public int runtimeId;

		public MechanicBlock Clone()
		{
			return (MechanicBlock)MemberwiseClone();
		}
	}
}
