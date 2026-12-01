using System;
using System.Collections.Generic;
using System.Linq;

namespace ChristmasBlockBlast
{
	public sealed class BoardController
	{
		public const int Size = 8;

		public readonly int[,] Skins = new int[8, 8];

		public readonly int[,] Items = new int[8, 8];

		public int Score { get; private set; }

		public int EmptyCount
		{
			get
			{
				int count = 0;
				for (int y = 0; y < 8; y++)
				{
					for (int x = 0; x < 8; x++)
					{
						if (!Occupied(x, y))
						{
							count++;
						}
					}
				}
				return count;
			}
		}

		public BoardController()
		{
			Reset();
		}

		public void Reset()
		{
			Score = 0;
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					Skins[x, y] = -1;
					Items[x, y] = -1;
				}
			}
		}

		public bool Occupied(int x, int y)
		{
			return x < 0 || y < 0 || x >= 8 || y >= 8 || Skins[x, y] >= 0;
		}

		public bool CanPlace(PieceData piece, int x, int y)
		{
			return piece?.Cells.All((CellPosition c) => !Occupied(x + c.X, y + c.Y)) ?? false;
		}

		public CellPosition? FirstPlacement(PieceData piece)
		{
			for (int y = 0; y <= 8 - piece.Height; y++)
			{
				for (int x = 0; x <= 8 - piece.Width; x++)
				{
					if (CanPlace(piece, x, y))
					{
						return new CellPosition(x, y);
					}
				}
			}
			return null;
		}

		public bool CanPlaceAnywhere(PieceData piece)
		{
			return FirstPlacement(piece).HasValue;
		}

		public bool IsGameOver(IEnumerable<PieceData> tray)
		{
			PieceData[] remaining = tray.Where((PieceData p) => p != null).ToArray();
			return remaining.Length != 0 && !remaining.Any(CanPlaceAnywhere);
		}

		public bool Place(PieceData piece, int x, int y)
		{
			if (!CanPlace(piece, x, y))
			{
				return false;
			}
			for (int i = 0; i < piece.Cells.Length; i++)
			{
				CellPosition c = piece.Cells[i];
				Skins[x + c.X, y + c.Y] = piece.Skin;
				Items[x + c.X, y + c.Y] = piece.Items[i];
			}
			Score += piece.Cells.Length;
			return true;
		}

		public LineClearResult FullLines()
		{
			LineClearResult result = new LineClearResult();
			for (int i = 0; i < 8; i++)
			{
				bool row = true;
				bool column = true;
				for (int j = 0; j < 8; j++)
				{
					row &= Occupied(j, i);
					column &= Occupied(i, j);
				}
				if (row)
				{
					result.Rows.Add(i);
				}
				if (column)
				{
					result.Columns.Add(i);
				}
			}
			foreach (int y2 in result.Rows)
			{
				for (int x2 = 0; x2 < 8; x2++)
				{
					result.Cells.Add(new CellPosition(x2, y2));
				}
			}
			foreach (int x in result.Columns)
			{
				for (int y = 0; y < 8; y++)
				{
					result.Cells.Add(new CellPosition(x, y));
				}
			}
			return result;
		}

		public LineClearResult Preview(PieceData piece, int x, int y)
		{
			if (!CanPlace(piece, x, y))
			{
				return new LineClearResult();
			}
			return Simulate(piece, x, y, FullLines);
		}

		internal T Simulate<T>(PieceData piece, int x, int y, Func<T> inspect)
		{
			if (!CanPlace(piece, x, y))
			{
				throw new InvalidOperationException("Invalid simulation");
			}
			CellPosition[] cells = piece.Cells;
			for (int i = 0; i < cells.Length; i++)
			{
				CellPosition c = cells[i];
				Skins[x + c.X, y + c.Y] = piece.Skin;
			}
			try
			{
				return inspect();
			}
			finally
			{
				CellPosition[] cells2 = piece.Cells;
				for (int j = 0; j < cells2.Length; j++)
				{
					CellPosition c2 = cells2[j];
					Skins[x + c2.X, y + c2.Y] = -1;
				}
			}
		}

		public LineClearResult ClearLines()
		{
			LineClearResult result = FullLines();
			foreach (CellPosition c in result.Cells)
			{
				if (Items[c.X, c.Y] >= 0)
				{
					result.CollectedItems.Add(Items[c.X, c.Y]);
					result.CellItems.Add(c, Items[c.X, c.Y]);
				}
				Skins[c.X, c.Y] = -1;
				Items[c.X, c.Y] = -1;
			}
			Score += result.Score;
			return result;
		}

		public void AddScore(int amount)
		{
			Score += amount;
		}

		public void Prefill()
		{
			CellPosition[] prefill = ShapeLibrary.Prefill;
			for (int i = 0; i < prefill.Length; i++)
			{
				CellPosition c = prefill[i];
				Skins[c.X, c.Y] = 7;
				Items[c.X, c.Y] = -1;
			}
		}
	}
}
