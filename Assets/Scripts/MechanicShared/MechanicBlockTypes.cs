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
            return type == Crystal || type == CrystalBlue;
        }

        public static bool IsSupported(int type)
        {
            switch (type)
            {
                case Normal:
                case Gem:
                case FruitBasket:
                case MailBox:
                case GiftBox:
                case TargetBox:
                case JewelryBox:
                case CupHolder:
                case BirdNest:
                case Pointer:
                case Rabbit:
                case Penguin:
                case Pipe:
                case Crystal:
                case BlockGroup:
                case Curtain:
                case Gopher:
                case Ice:
                case CrystalBlue:
                    return true;
                default:
                    return false;
            }
        }
    }
}
