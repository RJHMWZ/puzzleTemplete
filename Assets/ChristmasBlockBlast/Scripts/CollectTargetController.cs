using System;

namespace ChristmasBlockBlast
{
    public sealed class CollectTargetController
    {
        public readonly int[] ItemIds = new int[2];
        public readonly int[] Remaining = new int[2];
        public bool Complete => Remaining[0] == 0 && Remaining[1] == 0;
        public CollectTargetController(int firstItem, int secondItem, int firstCount, int secondCount)
        {
            if (firstItem < 0 || firstItem > 7 || secondItem < 0 || secondItem > 7 || firstItem == secondItem)
                throw new ArgumentException("Two distinct item identities in [0,7] required");
            ItemIds[0] = firstItem; ItemIds[1] = secondItem;
            Remaining[0] = Math.Max(1, firstCount); Remaining[1] = Math.Max(1, secondCount);
        }
        // Called once per unique cleared cell, never on placement or animation completion.
        public int Collect(int item)
        {
            for (int slot = 0; slot < 2; slot++)
                if (ItemIds[slot] == item && Remaining[slot] > 0) { Remaining[slot]--; return slot; }
            return -1;
        }
    }

    public sealed class ComboController
    {
        public const double Duration = 10;
        public int Count { get; private set; }
        public double ExpiresAt { get; private set; }
        public int Level => Math.Max(0, Count - 2);
        public void Tick(double now) { if (Count > 0 && now >= ExpiresAt) Reset(); }
        public int Clear(double now)
        {
            Tick(now); Count++; ExpiresAt = now + Duration;
            return Level * 100;
        }
        public void Reset() { Count = 0; ExpiresAt = 0; }
    }
}
