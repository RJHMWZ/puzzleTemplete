namespace MechanicPuzzle.Shared
{
	public static class MechanicBlockTypes
	{
		public const int Normal = 1;

		public const int Gem = 2;

		public const int FruitBasket = 3;

		public const int MailBox = 4;

		public const int GiftBox = 5;

		public const int TargetBox = 6;

		public const int JewelryBox = 7;

		public const int CupHolder = 8;

		public const int BirdNest = 9;

		public const int Pointer = 10;

		public const int Rabbit = 11;

		public const int Penguin = 12;

		public const int Pipe = 13;

		public const int Crystal = 14;

		public const int BlockGroup = 15;

		public const int Curtain = 20;

		public const int Gopher = 21;

		public const int Ice = 22;

		public const int CrystalBlue = 23;

		public static bool IsCrystal(int type)
		{
			return type == 14 || type == 23;
		}

		public static bool IsSupported(int type)
		{
			if ((uint)(type - 1) <= 14u || (uint)(type - 20) <= 3u)
			{
				return true;
			}
			return false;
		}
	}
}
