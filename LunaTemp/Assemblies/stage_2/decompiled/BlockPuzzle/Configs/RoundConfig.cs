using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class RoundConfig
	{
		[Tooltip("轮次编号：0=随机池，1/2/3...=第N轮")]
		public int RoundNumber;

		[Tooltip("该轮次的形状出现规则")]
		public SpawnRule[] SpawnRules;

		public int TotalWeight
		{
			get
			{
				if (SpawnRules == null)
				{
					return 0;
				}
				int total = 0;
				SpawnRule[] spawnRules = SpawnRules;
				foreach (SpawnRule rule in spawnRules)
				{
					total += Mathf.Max(1, rule.Weight);
				}
				return total;
			}
		}
	}
}
