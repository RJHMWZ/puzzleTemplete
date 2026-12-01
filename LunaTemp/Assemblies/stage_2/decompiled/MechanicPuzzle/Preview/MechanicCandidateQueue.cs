using System;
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
			slotColorVariants[slotIndex] = ((slots[slotIndex] != null && slots[slotIndex].Count > 0) ? ResolveSlotColorVariant(matrix) : 0);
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
					if (encoded > 1)
					{
						return MechanicProjectAdapter.DecodeQueueColorVariant(encoded);
					}
				}
			}
			return MechanicBlockDefs.ResolveRandomNormalVariant(UnityEngine.Random.Range(0, 2));
		}

		private static List<MechanicQueueCell> Normalize(List<List<int>> matrix)
		{
			List<MechanicQueueCell> cells = new List<MechanicQueueCell>();
			if (matrix == null)
			{
				return cells;
			}
			int minX = 5;
			int minY = 5;
			for (int y2 = 0; y2 < matrix.Count; y2++)
			{
				if (matrix[y2] == null)
				{
					continue;
				}
				for (int x = 0; x < matrix[y2].Count; x++)
				{
					int color = matrix[y2][x];
					if (color > 0)
					{
						int boardY = QueueJsonYToBoardY(y2);
						minX = Math.Min(minX, x);
						minY = Math.Min(minY, boardY);
					}
				}
			}
			if (minX == 5)
			{
				return cells;
			}
			for (int y = 0; y < matrix.Count; y++)
			{
				if (matrix[y] == null)
				{
					continue;
				}
				for (int x2 = 0; x2 < matrix[y].Count; x2++)
				{
					int color2 = matrix[y][x2];
					if (color2 > 0)
					{
						int boardY2 = QueueJsonYToBoardY(y);
						cells.Add(new MechanicQueueCell(x2 - minX, boardY2 - minY, color2));
					}
				}
			}
			return cells;
		}

		private static int QueueJsonYToBoardY(int jsonY)
		{
			return 4 - jsonY;
		}
	}
}
