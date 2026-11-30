using System;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    [Serializable]
    public class MechanicTargetBinding
    {
        public int type;
        public int variant;
        public string blockTypeId;
        public Sprite goalIconSprite;
        public Sprite flyIconSprite;

        public bool Matches(int targetType, int targetVariant)
        {
            return type == targetType && variant == targetVariant;
        }
    }
}
