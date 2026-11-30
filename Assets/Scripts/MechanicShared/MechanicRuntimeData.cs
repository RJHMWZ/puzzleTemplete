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
