using System;
using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
    [Serializable]
    public class MechanicLevelConfig
    {
        public int version = 1;
        public MechanicTargetConfig target = new MechanicTargetConfig();
        public List<List<List<int>>> board = MechanicBoardFactory.CreateEmptyBoard();
        public int stepCount = 30;
        public List<MechanicCurtainConfig> curtains = new List<MechanicCurtainConfig>();
        public List<MechanicBlockGroupScatterConfig> blockGroupScatters = new List<MechanicBlockGroupScatterConfig>();
        public List<List<List<int>>> blockQueue = new List<List<List<int>>>();
    }

    [Serializable]
    public class MechanicTargetConfig
    {
        public string mode = "collect";
        public List<int> values = new List<int>();
    }

    [Serializable]
    public class MechanicCurtainConfig
    {
        public int x;
        public int y;
        public int type = MechanicBlockTypes.Curtain;
        public int variant;
        public int color;
        public int requiredClearCount;
    }

    [Serializable]
    public class MechanicBlockGroupScatterConfig
    {
        public int x;
        public int y;
        // JSON board coordinates; 0 chooses any Normal colour at scatter time.
        public List<int> variants = new List<int> { 0, 0, 0, 0 };
    }
}
