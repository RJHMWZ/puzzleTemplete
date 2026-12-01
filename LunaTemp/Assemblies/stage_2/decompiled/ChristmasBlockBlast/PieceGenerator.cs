using System;
using System.Collections.Generic;
using System.Linq;

namespace ChristmasBlockBlast
{
	public sealed class PieceGenerator
	{
		private sealed class Component
		{
			public readonly List<CellPosition> Cells = new List<CellPosition>();

			public bool Enclosed = true;
		}

		private readonly BoardController board;

		private readonly Random random;

		private readonly string[] pool;

		private int presetIndex;

		private string lastPoolKey = "";

		private readonly int[][] presetSkins;

		private static readonly CellPosition[] Directions = new CellPosition[4]
		{
			new CellPosition(1, 0),
			new CellPosition(-1, 0),
			new CellPosition(0, 1),
			new CellPosition(0, -1)
		};

		private static readonly string[] BigPool = new string[8] { "Rect2x4V", "Rect2x4H", "Square3", "I5H", "I5V", "I4H", "I4V", "Square2" };

		private static readonly string[] HugePool = new string[6] { "Rect2x4V", "Rect2x4H", "Square3", "I5H", "I5V", "Square4" };

		public PieceGenerator(BoardController board, Random random)
		{
			this.board = board;
			this.random = random;
			pool = ShapeLibrary.Shapes.Keys.Where((string k) => !ShapeLibrary.Excluded.Contains(k)).ToArray();
			presetSkins = ShapeLibrary.Presets.Select((string[] p) => p.Select((string _) => random.Next(8)).ToArray()).ToArray();
		}

		private PieceData Build(string key)
		{
			return new PieceData(ShapeLibrary.Shapes[key], random.Next(8));
		}

		private static string Fingerprint(IEnumerable<CellPosition> cells)
		{
			return new PieceData(cells, 0).Fingerprint;
		}

		private List<Component> Components()
		{
			bool[,] seen = new bool[8, 8];
			List<Component> result = new List<Component>();
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					if (seen[x, y] || board.Occupied(x, y))
					{
						continue;
					}
					Component component = new Component();
					Queue<CellPosition> queue = new Queue<CellPosition>();
					queue.Enqueue(new CellPosition(x, y));
					seen[x, y] = true;
					while (queue.Count > 0)
					{
						CellPosition c = queue.Dequeue();
						component.Cells.Add(c);
						if (c.X == 0 || c.X == 7 || c.Y == 0 || c.Y == 7)
						{
							component.Enclosed = false;
						}
						CellPosition[] directions = Directions;
						for (int i = 0; i < directions.Length; i++)
						{
							CellPosition d = directions[i];
							int nx = c.X + d.X;
							int ny = c.Y + d.Y;
							if (!board.Occupied(nx, ny) && !seen[nx, ny])
							{
								seen[nx, ny] = true;
								queue.Enqueue(new CellPosition(nx, ny));
							}
						}
					}
					result.Add(component);
				}
			}
			return result;
		}

		private static bool SafeRemainder(Component hole, CellPosition[] cells, int x, int y)
		{
			HashSet<CellPosition> remaining = new HashSet<CellPosition>(hole.Cells);
			for (int i = 0; i < cells.Length; i++)
			{
				CellPosition c = cells[i];
				remaining.Remove(new CellPosition(c.X + x, c.Y + y));
			}
			if (remaining.Count == 0)
			{
				return true;
			}
			if (remaining.Count == 1)
			{
				return false;
			}
			Queue<CellPosition> queue = new Queue<CellPosition>();
			CellPosition first = remaining.First();
			queue.Enqueue(first);
			remaining.Remove(first);
			while (queue.Count > 0)
			{
				CellPosition c2 = queue.Dequeue();
				CellPosition[] directions = Directions;
				for (int j = 0; j < directions.Length; j++)
				{
					CellPosition d = directions[j];
					CellPosition next = new CellPosition(c2.X + d.X, c2.Y + d.Y);
					if (remaining.Remove(next))
					{
						queue.Enqueue(next);
					}
				}
			}
			return remaining.Count == 0;
		}

		private PieceData Rescue(List<Component> holes, HashSet<string> excluded)
		{
			foreach (Component hole in holes)
			{
				string best = null;
				int coverage = 0;
				string[] array = pool;
				foreach (string key in array)
				{
					CellPosition[] cells = ShapeLibrary.Shapes[key];
					if (cells.Length > hole.Cells.Count || excluded.Contains(Fingerprint(cells)))
					{
						continue;
					}
					foreach (CellPosition origin in hole.Cells)
					{
						if (cells.All((CellPosition c) => hole.Cells.Contains(new CellPosition(origin.X + c.X, origin.Y + c.Y))))
						{
							if (cells.Length == hole.Cells.Count)
							{
								return Build(key);
							}
							if (cells.Length > coverage && SafeRemainder(hole, cells, origin.X, origin.Y))
							{
								best = key;
								coverage = cells.Length;
							}
						}
					}
				}
				if (best != null)
				{
					return Build(best);
				}
			}
			return null;
		}

		private int BestScore(PieceData piece, List<Component> holes, int enclosedCount)
		{
			int best = int.MinValue;
			for (int y = 0; y <= 8 - piece.Height; y++)
			{
				for (int x = 0; x <= 8 - piece.Width; x++)
				{
					if (!board.CanPlace(piece, x, y))
					{
						continue;
					}
					HashSet<CellPosition> covered = new HashSet<CellPosition>(piece.Cells.Select((CellPosition c) => new CellPosition(c.X + x, c.Y + y)));
					bool fillsHole = holes.Any((Component h) => h.Cells.All(covered.Contains));
					int candidate = board.Simulate(piece, x, y, delegate
					{
						int lineCount = board.FullLines().LineCount;
						bool flag = (from c in Components()
							where c.Enclosed
							select c).Sum((Component c) => c.Cells.Count) > enclosedCount;
						return (lineCount > 0) ? (1000 * lineCount) : (fillsHole ? 800 : (flag ? (-500) : 100));
					});
					best = Math.Max(best, candidate);
					if (best >= 2000)
					{
						return best;
					}
				}
			}
			return best;
		}

		private PieceData FromPool(string[] keys)
		{
			int index = random.Next(keys.Length);
			if (keys.Length > 1 && keys[index] == lastPoolKey)
			{
				index = (index + 1) % keys.Length;
			}
			lastPoolKey = keys[index];
			return Build(lastPoolKey);
		}

		private PieceData Weighted(string[] keys)
		{
			double empty = (double)board.EmptyCount / 64.0;
			double[] weights = keys.Select(delegate(string k)
			{
				int num = ShapeLibrary.Shapes[k].Length;
				return ((double)num * empty + (1.0 - empty) / (double)num) * ((num >= 2 && num <= 5) ? 1.8 : 1.0);
			}).ToArray();
			double value = random.NextDouble() * weights.Sum();
			for (int i = 0; i < keys.Length; i++)
			{
				if ((value -= weights[i]) <= 0.0)
				{
					return Build(keys[i]);
				}
			}
			return Build(keys[0]);
		}

		public PieceData Generate(HashSet<string> excluded)
		{
			List<Component> components = Components();
			int enclosedCount = components.Where((Component c) => c.Enclosed).Sum((Component c) => c.Cells.Count);
			List<Component> holes = (from c in components
				where c.Enclosed && c.Cells.Count > 1
				orderby c.Cells.Count
				select c).ToList();
			PieceData rescue = Rescue(holes, excluded);
			if (rescue != null)
			{
				return rescue;
			}
			foreach (Component slot in from c in components
				where c.Cells.Count >= 2 && c.Cells.Count <= 9
				orderby c.Cells.Count
				select c)
			{
				string fingerprint = Fingerprint(slot.Cells);
				string[] array = pool;
				foreach (string key in array)
				{
					if (!excluded.Contains(Fingerprint(ShapeLibrary.Shapes[key])) && Fingerprint(ShapeLibrary.Shapes[key]) == fingerprint)
					{
						return Build(key);
					}
				}
			}
			string[] keys = pool.Where((string k) => !excluded.Contains(Fingerprint(ShapeLibrary.Shapes[k]))).ToArray();
			if (keys.Length == 0)
			{
				keys = pool;
			}
			if (1.0 - (double)board.EmptyCount / 64.0 >= 0.25)
			{
				PieceData best = null;
				int score = 0;
				for (int j = 0; j < 12; j++)
				{
					PieceData candidate = Build(keys[random.Next(keys.Length)]);
					int value = BestScore(candidate, holes, enclosedCount);
					if (value > score)
					{
						score = value;
						best = candidate;
					}
					if (score >= 2000)
					{
						break;
					}
				}
				if (best != null && score >= 800)
				{
					return best;
				}
			}
			double emptyFraction = (double)board.EmptyCount / 64.0;
			if (emptyFraction > 0.9)
			{
				return FromPool(HugePool);
			}
			if (emptyFraction > 0.75)
			{
				return FromPool(BigPool);
			}
			PieceData fallback = null;
			for (int i = 0; i < 10; i++)
			{
				fallback = Weighted(keys);
				if (BestScore(fallback, holes, enclosedCount) >= 100)
				{
					return fallback;
				}
			}
			return fallback;
		}

		public PieceData[] GenerateTray(int[] targetSkins)
		{
			PieceData[] tray = new PieceData[3];
			HashSet<string> excluded = new HashSet<string>();
			if (presetIndex < ShapeLibrary.Presets.Length)
			{
				for (int j = 0; j < 3; j++)
				{
					tray[j] = new PieceData(ShapeLibrary.Shapes[ShapeLibrary.Presets[presetIndex][j]], presetSkins[presetIndex][j]);
				}
				presetIndex++;
			}
			else
			{
				int largeCount = 0;
				for (int k = 0; k < 3; k++)
				{
					PieceData piece = Generate(excluded);
					for (int attempt2 = 0; attempt2 < 30; attempt2++)
					{
						if (board.CanPlaceAnywhere(piece))
						{
							break;
						}
						piece = Generate(excluded);
					}
					if (1.0 - (double)board.EmptyCount / 64.0 >= 0.2 && piece.Cells.Length >= 7 && largeCount >= 1)
					{
						for (int attempt = 0; attempt < 30; attempt++)
						{
							piece = Generate(excluded);
							if (piece.Cells.Length < 7 && board.CanPlaceAnywhere(piece))
							{
								break;
							}
						}
					}
					if (piece.Cells.Length >= 7)
					{
						largeCount++;
					}
					excluded.Add(piece.Fingerprint);
					tray[k] = piece;
				}
			}
			PieceData[] array = tray;
			foreach (PieceData piece2 in array)
			{
				if (random.NextDouble() < 0.5)
				{
					AssignItems(piece2, targetSkins);
				}
			}
			if (!tray.Any((PieceData p) => p.Items.Any((int i) => i >= 0)))
			{
				AssignItems(tray[random.Next(3)], targetSkins);
			}
			return tray;
		}

		private void AssignItems(PieceData piece, int[] targets)
		{
			if (targets.Length != 0 && random.NextDouble() < 0.7)
			{
				piece.Skin = targets[random.Next(targets.Length)];
			}
			int[] weights = new int[4] { 3, 3, 2, 2 };
			int range = Math.Min(piece.Cells.Length, weights.Length);
			int count = range;
			double value = random.NextDouble() * (double)weights.Take(range).Sum();
			for (int k = 0; k < range; k++)
			{
				if (value < (double)weights[k])
				{
					count = k + 1;
					break;
				}
				value -= (double)weights[k];
			}
			int[] indices = Enumerable.Range(0, piece.Cells.Length).ToArray();
			for (int j = indices.Length - 1; j > 0; j--)
			{
				int l = random.Next(j + 1);
				int t = indices[j];
				indices[j] = indices[l];
				indices[l] = t;
			}
			for (int i = 0; i < count; i++)
			{
				piece.Items[indices[i]] = piece.Skin;
			}
		}
	}
}
