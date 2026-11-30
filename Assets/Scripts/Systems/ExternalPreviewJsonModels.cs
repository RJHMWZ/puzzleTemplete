using System;
using System.Collections.Generic;

namespace BlockPuzzle.Systems
{
    [Serializable]
    public class ExternalBoardEnvelope
    {
        public int version;
        public ExternalBoard board;
    }

    [Serializable]
    public class ExternalRoundsEnvelope
    {
        public int version;
        public List<ExternalRound> rounds = new List<ExternalRound>();
    }

    [Serializable]
    public class ExternalBoard
    {
        public int rows;
        public int cols;
        public List<ExternalBlock> blocks = new List<ExternalBlock>();
    }

    [Serializable]
    public class ExternalRound
    {
        public List<ExternalGroup> groups = new List<ExternalGroup>();
    }

    [Serializable]
    public class ExternalGroup
    {
        public int rows = 5;
        public int cols = 5;
        public bool isCheckDie = true;
        public List<ExternalBlock> blocks = new List<ExternalBlock>();
    }

    /// <summary>
    /// 外部关卡中的收集目标。JSON 只保存稳定的业务类型 ID 和数量，
    /// 不携带 Unity 资源路径或 GUID。
    /// </summary>
    [Serializable]
    public class ExternalCollectionGoal
    {
        public string blockTypeId;
        public int requiredCount;
    }

    /// <summary>
    /// 与现有 board/rounds 共用的外部关卡信封。
    /// collectionGoals 缺失时表示沿用打包 LevelConfig 的目标；显式传空数组可清空目标。
    /// </summary>
    [Serializable]
    public class ExternalCollectionGoalsEnvelope
    {
        public List<ExternalCollectionGoal> collectionGoals;
    }

    [Serializable]
    public class ExternalBlock
    {
        public int row;
        public int col;
        public string kind = "Normal";
        public int colorIndex;
        public string resourceId;
        public string clearEffectId;
        public string clearEffectColor;
        public string blockTipsColor;
    }
}
