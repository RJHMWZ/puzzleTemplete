using System;
using System.Runtime.CompilerServices;

namespace ChristmasBlockBlast
{
	[IsReadOnly]
	public struct CellPosition : IEquatable<CellPosition>
	{
		public readonly int X;

		public readonly int Y;

		public CellPosition(int x, int y)
		{
			X = x;
			Y = y;
		}

		public bool Equals(CellPosition other)
		{
			return X == other.X && Y == other.Y;
		}

		public override bool Equals(object obj)
		{
			return obj is CellPosition other && Equals(other);
		}

		public override int GetHashCode()
		{
			return Y * 8 + X;
		}
	}
}
