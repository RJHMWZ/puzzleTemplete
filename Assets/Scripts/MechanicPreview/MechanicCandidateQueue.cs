using System.Collections.Generic;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public class MechanicCandidateQueue
    {
        private readonly List<List<List<int>>> source;
        private readonly List<MechanicQueueCell>[] slots = new List<MechanicQueueCell>[3];
        private readonly int[] slotColorVariants = new int[3];
        private int nextQueueIndex;

        public IReadOnlyList<MechanicQueueCell> GetSlot(int index)
        {
            return IsValidSlot(index) ? slots[index] : null;
        }

        /// <summary>
        /// Gets the single Normal color assigned to the current candidate in
        /// a slot. Legacy blockQueue matrices describe shape occupancy; the
        /// original client chooses one random color per shape. Keeping that
        /// choice on the queue makes every consumer render the same candidate
        /// instead of generating a new color on each query.
        /// </summary>
        public int GetSlotColorVariant(int index)
        {
            return IsValidSlot(index) ? slotColorVariants[index] : 0;
        }

        public void AdvanceSlot(int slotIndex)
        {
            RefillSlot(slotIndex);
        }

        public MechanicCandidateQueue(List<List<List<int>>> source)
        {
            this.source = source ?? new List<List<List<int>>>();
            InitSlots();
        }

        public void RefillSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex))
            {
                return;
            }

            if (nextQueueIndex >= source.Count)
            {
                slots[slotIndex] = null;
                slotColorVariants[slotIndex] = 0;
                return;
            }

            List<List<int>> matrix = source[nextQueueIndex++];
            slots[slotIndex] = Normalize(matrix);
            slotColorVariants[slotIndex] = slots[slotIndex] != null && slots[slotIndex].Count > 0
                ? ResolveSlotColorVariant(matrix)
                : 0;

            // Keep the normalized queue data itself in sync with the slot
            // colour. The legacy matrix values are only occupancy markers;
            // leaving their historical 1..7 values in the cells lets any
            // consumer that bypasses CreateShapeFromQueueSlot re-introduce a
            // mixed-colour candidate. Rewriting the non-zero markers preserves
            // the footprint while making the green/orange decision authoritative.
            if (slotColorVariants[slotIndex] != 0 && slots[slotIndex] != null)
            {
                for (int i = 0; i < slots[slotIndex].Count; i++)
                {
                    MechanicQueueCell cell = slots[slotIndex][i];
                    cell.colorVariant = slotColorVariants[slotIndex];
                    slots[slotIndex][i] = cell;
                }
            }
        }

        private void InitSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                RefillSlot(i);
            }
        }

        private static bool IsValidSlot(int index)
        {
            return index >= 0 && index < 3;
        }

        /// <summary>
        /// Resolves the one Normal colour used by a candidate shape.
        ///
        /// Queue value 1 is the legacy "choose a colour" marker, so a
        /// matrix made only of 1s keeps the client's green/orange random
        /// behaviour.  Values 2..7 and the editor-only value 8 are explicit
        /// colours and must survive the queue hand-off; otherwise the old
        /// implementation silently replaced an editor-selected purple (or
        /// any other colour) with a new random colour.
        /// </summary>
        private static int ResolveSlotColorVariant(List<List<int>> matrix)
        {
            if (matrix == null)
            {
                return 0;
            }

            for (int y = 0; y < matrix.Count; y++)
            {
                List<int> row = matrix[y];
                if (row == null)
                {
                    continue;
                }

                for (int x = 0; x < row.Count; x++)
                {
                    int encoded = row[x];
                    if (encoded <= 1)
                    {
                        continue;
                    }

                    // 8 is the editor's explicit encoding for Normal 1
                    // (yellow); 2..7 already use runtime variant values.
                    return MechanicProjectAdapter.DecodeQueueColorVariant(encoded, 1);
                }
            }

            // No explicit colour was supplied: preserve the original
            // client rule for legacy occupancy-only matrices.
            return MechanicBlockDefs.ResolveRandomNormalVariant(Random.Range(0, 2));
        }

        private static List<MechanicQueueCell> Normalize(List<List<int>> matrix)
        {
            var cells = new List<MechanicQueueCell>();
            if (matrix == null)
            {
                return cells;
            }

            int minX = MechanicBoardFactory.QueueMatrixSize;
            int minY = MechanicBoardFactory.QueueMatrixSize;
            for (int y = 0; y < matrix.Count; y++)
            {
                if (matrix[y] == null)
                {
                    continue;
                }

                for (int x = 0; x < matrix[y].Count; x++)
                {
                    int color = matrix[y][x];
                    if (color <= 0)
                    {
                        continue;
                    }

                    int boardY = QueueJsonYToBoardY(y);
                    minX = System.Math.Min(minX, x);
                    minY = System.Math.Min(minY, boardY);
                }
            }

            if (minX == MechanicBoardFactory.QueueMatrixSize)
            {
                return cells;
            }

            for (int y = 0; y < matrix.Count; y++)
            {
                if (matrix[y] == null)
                {
                    continue;
                }

                for (int x = 0; x < matrix[y].Count; x++)
                {
                    int color = matrix[y][x];
                    if (color > 0)
                    {
                        int boardY = QueueJsonYToBoardY(y);
                        cells.Add(new MechanicQueueCell(x - minX, boardY - minY, color));
                    }
                }
            }

            return cells;
        }

        private static int QueueJsonYToBoardY(int jsonY)
        {
            return MechanicBoardFactory.QueueMatrixSize - 1 - jsonY;
        }
    }
}
