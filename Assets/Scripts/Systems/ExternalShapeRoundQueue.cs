using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;

namespace BlockPuzzle.Systems
{
    public class ExternalRuntimeShapeDefinition
    {
        public BlockTypeData[] BlockTypes;
        public Vector2Int[] Offsets;

        public Shape CreateShape()
        {
            if (BlockTypes == null || Offsets == null || BlockTypes.Length == 0 || BlockTypes.Length != Offsets.Length)
                return null;

            var blocks = new Block[BlockTypes.Length];
            for (int i = 0; i < blocks.Length; i++) blocks[i] = new Block(BlockTypes[i]);
            return new Shape(blocks, (Vector2Int[])Offsets.Clone());
        }
    }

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
            if (!IsActive || roundIndex >= rounds.Count) return false;

            // A round cannot advance until every non-empty issued shape has been used.
            if (slotIndex >= 3)
            {
                if (pendingInRound > 0) return false;
                roundIndex++;
                slotIndex = 0;
                SkipEmptyRounds();
                if (roundIndex >= rounds.Count) return false;
            }

            var definition = rounds[roundIndex][slotIndex++];
            if (definition == null)
            {
                // Empty JSON groups are filled from the template random pool by the caller,
                // and still count as part of the current three-slot round.
                pendingInRound++;
                return true;
            }

            shape = definition.CreateShape();
            if (shape != null) pendingInRound++;
            return true;
        }

        public void OnShapePlaced()
        {
            if (pendingInRound > 0) pendingInRound--;
        }

        public void RevertLastShape()
        {
            if (pendingInRound > 0) pendingInRound--;
        }

        private void SkipEmptyRounds()
        {
            while (roundIndex < rounds.Count)
            {
                bool hasShape = false;
                for (int i = 0; i < 3; i++) hasShape |= rounds[roundIndex][i] != null;
                if (hasShape) return;
                Debug.LogWarning($"[ExternalPreview] Skipping empty output round {roundIndex + 1}.");
                roundIndex++;
            }
        }
    }
}
