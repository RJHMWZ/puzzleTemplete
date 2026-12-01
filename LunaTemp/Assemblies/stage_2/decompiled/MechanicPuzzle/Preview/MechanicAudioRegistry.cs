using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	[CreateAssetMenu(fileName = "MechanicAudioRegistry", menuName = "Mechanic/Audio Registry")]
	public class MechanicAudioRegistry : ScriptableObject
	{
		public List<MechanicAudioBinding> bindings = new List<MechanicAudioBinding>();

		public MechanicAudioBinding Resolve(MechanicAnimationRequest request, string animationName)
		{
			MechanicAudioBinding bestMatch = null;
			int bestScore = -1;
			if (bindings == null)
			{
				return null;
			}
			for (int i = 0; i < bindings.Count; i++)
			{
				MechanicAudioBinding binding = bindings[i];
				if (binding != null && binding.enabled && binding.TryGetMatchScore(request, animationName, out var score) && score > bestScore)
				{
					bestMatch = binding;
					bestScore = score;
				}
			}
			return bestMatch;
		}
	}
}
