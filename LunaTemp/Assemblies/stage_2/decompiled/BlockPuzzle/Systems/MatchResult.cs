using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class MatchResult
	{
		public struct PositionEnumerator
		{
			private readonly MatchResult result;

			private int index;

			public Vector2Int Current => result.MatchedPositions[index];

			public PositionEnumerator(MatchResult result)
			{
				this.result = result;
				index = -1;
			}

			public bool MoveNext()
			{
				return ++index < result.PositionCount;
			}

			public PositionEnumerator GetEnumerator()
			{
				return this;
			}
		}

		private static readonly Stack<MatchResult> pool = new Stack<MatchResult>(16);

		private static readonly object poolLock = new object();

		private const int DEFAULT_CAPACITY = 16;

		public IMatchRule Rule { get; set; }

		public Vector2Int[] MatchedPositions { get; private set; }

		public int PositionCount { get; private set; }

		public int Score { get; set; }

		public string MatchType { get; set; }

		public int Count => PositionCount;

		private MatchResult()
		{
			MatchedPositions = new Vector2Int[16];
			PositionCount = 0;
			Score = 0;
			MatchType = string.Empty;
		}

		public static MatchResult Get()
		{
			lock (poolLock)
			{
				if (pool.Count > 0)
				{
					MatchResult result = pool.Pop();
					result.Reset();
					return result;
				}
			}
			return new MatchResult();
		}

		public static MatchResult Get(IMatchRule rule, int score = 0, string matchType = "")
		{
			MatchResult result = Get();
			result.Rule = rule;
			result.Score = score;
			result.MatchType = matchType;
			return result;
		}

		public void Return()
		{
			lock (poolLock)
			{
				if (pool.Count < 64)
				{
					pool.Push(this);
				}
			}
		}

		public static void ReturnAll(List<MatchResult> results)
		{
			if (results == null)
			{
				return;
			}
			foreach (MatchResult result in results)
			{
				result?.Return();
			}
			results.Clear();
		}

		public void AddPosition(Vector2Int pos)
		{
			if (PositionCount >= MatchedPositions.Length)
			{
				Vector2Int[] newArray = new Vector2Int[MatchedPositions.Length * 2];
				Array.Copy(MatchedPositions, newArray, PositionCount);
				MatchedPositions = newArray;
			}
			MatchedPositions[PositionCount++] = pos;
		}

		public void AddRow(int y, int width)
		{
			EnsureCapacity(width);
			for (int x = 0; x < width; x++)
			{
				MatchedPositions[PositionCount++] = new Vector2Int(x, y);
			}
		}

		public void AddColumn(int x, int height)
		{
			EnsureCapacity(height);
			for (int y = 0; y < height; y++)
			{
				MatchedPositions[PositionCount++] = new Vector2Int(x, y);
			}
		}

		private void EnsureCapacity(int additionalCount)
		{
			int required = PositionCount + additionalCount;
			if (required > MatchedPositions.Length)
			{
				int newSize = Math.Max(MatchedPositions.Length * 2, required);
				Vector2Int[] newArray = new Vector2Int[newSize];
				Array.Copy(MatchedPositions, newArray, PositionCount);
				MatchedPositions = newArray;
			}
		}

		private void Reset()
		{
			Rule = null;
			PositionCount = 0;
			Score = 0;
			MatchType = string.Empty;
		}

		public PositionEnumerator GetPositions()
		{
			return new PositionEnumerator(this);
		}
	}
}
