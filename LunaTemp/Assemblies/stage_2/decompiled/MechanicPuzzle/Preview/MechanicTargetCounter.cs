using System.Collections.Generic;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public class MechanicTargetCounter
	{
		private readonly Dictionary<string, int> remaining = new Dictionary<string, int>();

		public IReadOnlyDictionary<string, int> Remaining => remaining;

		public MechanicTargetCounter(MechanicTargetConfig target)
		{
			if (target?.values != null)
			{
				for (int i = 0; i + 2 < target.values.Count; i += 3)
				{
					int type = target.values[i];
					int variant = NormalizeTargetVariant(type, target.values[i + 1]);
					int count = target.values[i + 2];
					remaining[Key(type, variant)] = count;
				}
			}
		}

		public void Collect(int type, int variant, int count = 1)
		{
			variant = NormalizeTargetVariant(type, variant);
			string exactKey = Key(type, variant);
			if (remaining.ContainsKey(exactKey))
			{
				remaining[exactKey] = Mathf.Max(0, remaining[exactKey] - count);
				return;
			}
			string wildcardKey = Key(type, 0);
			if (remaining.ContainsKey(wildcardKey))
			{
				remaining[wildcardKey] = Mathf.Max(0, remaining[wildcardKey] - count);
			}
		}

		public bool IsComplete()
		{
			foreach (KeyValuePair<string, int> item in remaining)
			{
				if (item.Value > 0)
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
			return (type == 9) ? 1 : variant;
		}
	}
}
