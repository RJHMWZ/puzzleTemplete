using System.Collections.Generic;
using BlockPuzzle.Core;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ExternalShapeRoundQueue
	{
		private readonly List<ExternalRuntimeShapeDefinition[]> rounds;

		private int roundIndex;

		private int slotIndex;

		private int pendingInRound;

		public bool IsActive => rounds != null && rounds.Count > 0;

		public bool IsExhausted => !IsActive || (roundIndex >= rounds.Count && pendingInRound == 0);

		public int CurrentRound => roundIndex + 1;

		public int PendingInRound => pendingInRound;

		public ExternalShapeRoundQueue(List<ExternalRuntimeShapeDefinition[]> rounds)
		{
			this.rounds = rounds ?? new List<ExternalRuntimeShapeDefinition[]>();
		}

		public bool TryTakeNextSlot(out Shape shape)
		{
			shape = null;
			if (!IsActive || roundIndex >= rounds.Count)
			{
				return false;
			}
			if (slotIndex >= 3)
			{
				if (pendingInRound > 0)
				{
					return false;
				}
				roundIndex++;
				slotIndex = 0;
				SkipEmptyRounds();
				if (roundIndex >= rounds.Count)
				{
					return false;
				}
			}
			ExternalRuntimeShapeDefinition definition = rounds[roundIndex][slotIndex++];
			if (definition == null)
			{
				pendingInRound++;
				return true;
			}
			shape = definition.CreateShape();
			if (shape != null)
			{
				pendingInRound++;
			}
			return true;
		}

		public void OnShapePlaced()
		{
			if (pendingInRound > 0)
			{
				pendingInRound--;
			}
		}

		public void RevertLastShape()
		{
			if (pendingInRound > 0)
			{
				pendingInRound--;
			}
		}

		private void SkipEmptyRounds()
		{
			while (roundIndex < rounds.Count)
			{
				bool hasShape = false;
				for (int i = 0; i < 3; i++)
				{
					hasShape |= rounds[roundIndex][i] != null;
				}
				if (hasShape)
				{
					break;
				}
				Debug.LogWarning($"[ExternalPreview] Skipping empty output round {roundIndex + 1}.");
				roundIndex++;
			}
		}
	}
}
