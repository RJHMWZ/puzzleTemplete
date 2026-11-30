using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public enum MechanicAnimationAction
    {
        Idle,
        Hit,
        Die,
        DieNoDestroy,
        StateChanged,
        Click,
        Fly,
        Land,
        Relocate,
        PreviewTip,
        Cut
    }

    public struct MechanicAnimationRequest
    {
        public int type;
        public int variant;
        public int fromVariant;
        public int toVariant;
        public int hp;
        public int toHp;
        public int state;
        public int toState;
        public int x;
        public int y;
        public int targetX;
        public int targetY;
        public int ownerId;
        public int color;
        public int fromDirection;
        public int toDirection;
        public int width;
        public int height;
        public bool removeAfterAnimation;
        public bool isSubItem;
        public bool hasWavePosition;
        public MechanicAnimationAction action;
        public Vector2Int position;
        public Vector2Int wavePosition;
    }
}
