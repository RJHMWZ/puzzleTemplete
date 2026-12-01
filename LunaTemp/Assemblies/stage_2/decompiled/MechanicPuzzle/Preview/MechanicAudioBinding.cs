using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	[Serializable]
	public class MechanicAudioBinding
	{
		public bool enabled = true;

		public int type;

		[Tooltip("-1 表示匹配该机制的全部 variant")]
		public int variant = -1;

		public MechanicAnimationAction action;

		[Tooltip("-1 表示不限制动画开始前的 HP")]
		public int fromHp = -1;

		[Tooltip("-1 表示不限制动画结束后的 HP")]
		public int toHp = -1;

		[Tooltip("留空表示不限制实际播放的动画名")]
		public string animationName;

		public List<MechanicAudioCue> cues = new List<MechanicAudioCue>();

		public bool TryGetMatchScore(MechanicAnimationRequest request, string actualAnimationName, out int score)
		{
			score = 0;
			if (request.type != type || request.action != action)
			{
				return false;
			}
			if (variant >= 0)
			{
				int requestVariant = ((request.fromVariant > 0) ? request.fromVariant : request.variant);
				if (requestVariant != variant)
				{
					return false;
				}
				score += 8;
			}
			if (fromHp >= 0)
			{
				if (request.hp != fromHp)
				{
					return false;
				}
				score += 4;
			}
			if (toHp >= 0)
			{
				if (request.toHp != toHp)
				{
					return false;
				}
				score += 4;
			}
			if (!string.IsNullOrEmpty(animationName))
			{
				if (!string.Equals(animationName, actualAnimationName, StringComparison.Ordinal))
				{
					return false;
				}
				score += 16;
			}
			return true;
		}
	}
}
