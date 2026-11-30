using System;
using System.Collections.Generic;
using System.Linq;

namespace ChristmasBlockBlast
{
    // Pure data model. Coordinates follow the HTML: x rightwards, y downwards.
    public readonly struct CellPosition : IEquatable<CellPosition>
    {
        public readonly int X, Y;
        public CellPosition(int x, int y) { X = x; Y = y; }
        public bool Equals(CellPosition other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is CellPosition other && Equals(other);
        public override int GetHashCode() => Y * 8 + X;
    }

    public sealed class PieceData
    {
        public readonly CellPosition[] Cells;
        public readonly int Width, Height;
        public int Skin;
        public readonly int[] Items;
        public PieceData(IEnumerable<CellPosition> cells, int skin)
        {
            var source = cells.ToArray();
            if (source.Length == 0) throw new ArgumentException("Empty piece");
            int x = source.Min(c => c.X), y = source.Min(c => c.Y);
            Cells = source.Select(c => new CellPosition(c.X - x, c.Y - y)).ToArray();
            if (Cells.Distinct().Count() != Cells.Length) throw new ArgumentException("Duplicate piece coordinates");
            Width = Cells.Max(c => c.X) + 1;
            Height = Cells.Max(c => c.Y) + 1;
            Skin = skin;
            Items = Enumerable.Repeat(-1, Cells.Length).ToArray();
        }
        public string Fingerprint => string.Join(";", Cells.OrderBy(c => c.X).ThenBy(c => c.Y).Select(c => c.X + "," + c.Y));
    }

    public sealed class LineClearResult
    {
        public readonly List<int> Rows = new List<int>(), Columns = new List<int>();
        public readonly HashSet<CellPosition> Cells = new HashSet<CellPosition>();
        public readonly List<int> CollectedItems = new List<int>();
        public readonly Dictionary<CellPosition, int> CellItems = new Dictionary<CellPosition, int>();
        public int LineCount => Rows.Count + Columns.Count;
        public int Score => LineCount * 100 * (LineCount > 1 ? 2 : 1);
    }

    public sealed class BoardController
    {
        public const int Size = 8;
        public readonly int[,] Skins = new int[Size, Size];
        public readonly int[,] Items = new int[Size, Size];
        public int Score { get; private set; }
        public BoardController() { Reset(); }
        public void Reset()
        {
            Score = 0;
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) { Skins[x, y] = -1; Items[x, y] = -1; }
        }
        public bool Occupied(int x, int y) => x < 0 || y < 0 || x >= Size || y >= Size || Skins[x, y] >= 0;
        public bool CanPlace(PieceData piece, int x, int y) => piece != null && piece.Cells.All(c => !Occupied(x + c.X, y + c.Y));
        public CellPosition? FirstPlacement(PieceData piece)
        {
            for (int y = 0; y <= Size - piece.Height; y++) for (int x = 0; x <= Size - piece.Width; x++)
                if (CanPlace(piece, x, y)) return new CellPosition(x, y);
            return null;
        }
        public bool CanPlaceAnywhere(PieceData piece) => FirstPlacement(piece).HasValue;
        public bool IsGameOver(IEnumerable<PieceData> tray)
        {
            var remaining = tray.Where(p => p != null).ToArray();
            return remaining.Length > 0 && !remaining.Any(CanPlaceAnywhere);
        }
        public bool Place(PieceData piece, int x, int y)
        {
            if (!CanPlace(piece, x, y)) return false;
            for (int i = 0; i < piece.Cells.Length; i++)
            {
                var c = piece.Cells[i];
                Skins[x + c.X, y + c.Y] = piece.Skin;
                Items[x + c.X, y + c.Y] = piece.Items[i];
            }
            Score += piece.Cells.Length;
            return true;
        }
        public LineClearResult FullLines()
        {
            var result = new LineClearResult();
            for (int i = 0; i < Size; i++)
            {
                bool row = true, column = true;
                for (int j = 0; j < Size; j++) { row &= Occupied(j, i); column &= Occupied(i, j); }
                if (row) result.Rows.Add(i);
                if (column) result.Columns.Add(i);
            }
            foreach (int y in result.Rows) for (int x = 0; x < Size; x++) result.Cells.Add(new CellPosition(x, y));
            foreach (int x in result.Columns) for (int y = 0; y < Size; y++) result.Cells.Add(new CellPosition(x, y));
            return result;
        }
        public LineClearResult Preview(PieceData piece, int x, int y)
        {
            if (!CanPlace(piece, x, y)) return new LineClearResult();
            return Simulate(piece, x, y, FullLines);
        }
        internal T Simulate<T>(PieceData piece, int x, int y, Func<T> inspect)
        {
            if (!CanPlace(piece, x, y)) throw new InvalidOperationException("Invalid simulation");
            foreach (var c in piece.Cells) Skins[x + c.X, y + c.Y] = piece.Skin;
            try { return inspect(); }
            finally { foreach (var c in piece.Cells) Skins[x + c.X, y + c.Y] = -1; }
        }
        public LineClearResult ClearLines()
        {
            var result = FullLines();
            foreach (var c in result.Cells)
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
        public int EmptyCount
        {
            get { int count = 0; for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) if (!Occupied(x, y)) count++; return count; }
        }
        public void AddScore(int amount) { Score += amount; }
        public void Prefill()
        {
            foreach (var c in ShapeLibrary.Prefill) { Skins[c.X, c.Y] = 7; Items[c.X, c.Y] = -1; }
        }
    }
}
