using System.Collections.Generic;
using MechanicPuzzle.Shared;

namespace MechanicPuzzle.Preview
{
    public class MechanicTargetCounter
    {
        private readonly Dictionary<string, int> remaining = new Dictionary<string, int>();

        public IReadOnlyDictionary<string, int> Remaining => remaining;

        public MechanicTargetCounter(MechanicTargetConfig target)
        {
            if (target?.values == null)
            {
                return;
            }

            for (int i = 0; i + 2 < target.values.Count; i += 3)
            {
                int type = target.values[i];
                int variant = NormalizeTargetVariant(type, target.values[i + 1]);
                int count = target.values[i + 2];
                remaining[Key(type, variant)] = count;
            }
        }

        public void Collect(int type, int variant, int count = 1)
        {
            variant = NormalizeTargetVariant(type, variant);
            string exactKey = Key(type, variant);
            if (remaining.ContainsKey(exactKey))
            {
                remaining[exactKey] = UnityEngine.Mathf.Max(0, remaining[exactKey] - count);
                return;
            }

            string wildcardKey = Key(type, 0);
            if (remaining.ContainsKey(wildcardKey))
            {
                remaining[wildcardKey] = UnityEngine.Mathf.Max(0, remaining[wildcardKey] - count);
            }
        }

        public bool IsComplete()
        {
            foreach (var pair in remaining)
            {
                if (pair.Value > 0)
                {
                    return false;
                }
            }

            return remaining.Count > 0;
        }

        public static string Key(int type, int variant)
        {
            return type + ":" + variant;
        }

        private static int NormalizeTargetVariant(int type, int variant)
        {
            // The client uses one BirdNest collection bucket (9_1) for both
            // nest stages and the already-hatched one-cell cat (9_5).
            return type == MechanicBlockTypes.BirdNest ? 1 : variant;
        }
    }
}
