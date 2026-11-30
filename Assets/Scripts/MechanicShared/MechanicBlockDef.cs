namespace MechanicPuzzle.Shared
{
    public class MechanicBlockDef
    {
        public int type;
        public int variant;
        public string name;
        public string spriteKey;
        public bool isOverlay;
        public bool blocksBase;
        public bool isMultiCellVisual;
        public int width = 1;
        public int height = 1;
        public int defaultHp = 1;
        public int direction;
    }
}
