using System;
using System.Collections.Generic;
using System.Linq;

namespace ChristmasBlockBlast
{
    // Native port of reference F.generatePiece: hole rescue, exact slots, clear bias,
    // empty-board pools and weighted candidates. Random is injectable for regression.
    public sealed class PieceGenerator
    {
        private readonly BoardController board;
        private readonly Random random;
        private readonly string[] pool;
        private int presetIndex;
        private string lastPoolKey = "";
        private readonly int[][] presetSkins;
        private static readonly CellPosition[] Directions = { new CellPosition(1, 0), new CellPosition(-1, 0), new CellPosition(0, 1), new CellPosition(0, -1) };
        private static readonly string[] BigPool = { "Rect2x4V", "Rect2x4H", "Square3", "I5H", "I5V", "I4H", "I4V", "Square2" };
        private static readonly string[] HugePool = { "Rect2x4V", "Rect2x4H", "Square3", "I5H", "I5V", "Square4" };
        private sealed class Component
        {
            public readonly List<CellPosition> Cells = new List<CellPosition>();
            public bool Enclosed = true;
        }
        public PieceGenerator(BoardController board, Random random)
        {
            this.board = board; this.random = random;
            pool = ShapeLibrary.Shapes.Keys.Where(k => !ShapeLibrary.Excluded.Contains(k)).ToArray();
            presetSkins = ShapeLibrary.Presets.Select(p => p.Select(_ => random.Next(8)).ToArray()).ToArray();
        }
        private PieceData Build(string key) => new PieceData(ShapeLibrary.Shapes[key], random.Next(8));
        private static string Fingerprint(IEnumerable<CellPosition> cells) => new PieceData(cells, 0).Fingerprint;
        private List<Component> Components()
        {
            var seen = new bool[8, 8]; var result = new List<Component>();
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                if (seen[x, y] || board.Occupied(x, y)) continue;
                var component = new Component(); var queue = new Queue<CellPosition>();
                queue.Enqueue(new CellPosition(x, y)); seen[x, y] = true;
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue(); component.Cells.Add(c);
                    if (c.X == 0 || c.X == 7 || c.Y == 0 || c.Y == 7) component.Enclosed = false;
                    foreach (var d in Directions)
                    {
                        int nx = c.X + d.X, ny = c.Y + d.Y;
                        if (board.Occupied(nx, ny) || seen[nx, ny]) continue;
                        seen[nx, ny] = true; queue.Enqueue(new CellPosition(nx, ny));
                    }
                }
                result.Add(component);
            }
            return result;
        }
        private static bool SafeRemainder(Component hole, CellPosition[] cells, int x, int y)
        {
            var remaining = new HashSet<CellPosition>(hole.Cells);
            foreach (var c in cells) remaining.Remove(new CellPosition(c.X + x, c.Y + y));
            if (remaining.Count == 0) return true;
            if (remaining.Count == 1) return false;
            var queue = new Queue<CellPosition>(); var first = remaining.First();
            queue.Enqueue(first); remaining.Remove(first);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in Directions)
                {
                    var next = new CellPosition(c.X + d.X, c.Y + d.Y);
                    if (remaining.Remove(next)) queue.Enqueue(next);
                }
            }
            return remaining.Count == 0;
        }
        private PieceData Rescue(List<Component> holes, HashSet<string> excluded)
        {
            foreach (var hole in holes)
            {
                string best = null; int coverage = 0;
                foreach (var key in pool)
                {
                    var cells = ShapeLibrary.Shapes[key];
                    if (cells.Length > hole.Cells.Count || excluded.Contains(Fingerprint(cells))) continue;
                    foreach (var origin in hole.Cells)
                    {
                        if (!cells.All(c => hole.Cells.Contains(new CellPosition(origin.X + c.X, origin.Y + c.Y)))) continue;
                        if (cells.Length == hole.Cells.Count) return Build(key);
                        if (cells.Length > coverage && SafeRemainder(hole, cells, origin.X, origin.Y)) { best = key; coverage = cells.Length; }
                    }
                }
                if (best != null) return Build(best);
            }
            return null;
        }
        private int BestScore(PieceData piece, List<Component> holes, int enclosedCount)
        {
            int best = int.MinValue;
            for (int y = 0; y <= 8 - piece.Height; y++) for (int x = 0; x <= 8 - piece.Width; x++)
            {
                if (!board.CanPlace(piece, x, y)) continue;
                var covered = new HashSet<CellPosition>(piece.Cells.Select(c => new CellPosition(c.X + x, c.Y + y)));
                bool fillsHole = holes.Any(h => h.Cells.All(covered.Contains));
                int candidate = board.Simulate(piece, x, y, () =>
                {
                    int lines = board.FullLines().LineCount;
                    bool createsHole = Components().Where(c => c.Enclosed).Sum(c => c.Cells.Count) > enclosedCount;
                    return lines > 0 ? 1000 * lines : fillsHole ? 800 : createsHole ? -500 : 100;
                });
                best = Math.Max(best, candidate);
                if (best >= 2000) return best;
            }
            return best;
        }
        private PieceData FromPool(string[] keys)
        {
            int index = random.Next(keys.Length);
            if (keys.Length > 1 && keys[index] == lastPoolKey) index = (index + 1) % keys.Length;
            lastPoolKey = keys[index]; return Build(lastPoolKey);
        }
        private PieceData Weighted(string[] keys)
        {
            double empty = board.EmptyCount / 64d;
            var weights = keys.Select(k =>
            {
                int length = ShapeLibrary.Shapes[k].Length;
                return (length * empty + (1 - empty) / length) * (length >= 2 && length <= 5 ? 1.8 : 1);
            }).ToArray();
            double value = random.NextDouble() * weights.Sum();
            for (int i = 0; i < keys.Length; i++) if ((value -= weights[i]) <= 0) return Build(keys[i]);
            return Build(keys[0]);
        }
        public PieceData Generate(HashSet<string> excluded)
        {
            var components = Components();
            int enclosedCount = components.Where(c => c.Enclosed).Sum(c => c.Cells.Count);
            var holes = components.Where(c => c.Enclosed && c.Cells.Count > 1).OrderBy(c => c.Cells.Count).ToList();
            var rescue = Rescue(holes, excluded); if (rescue != null) return rescue;
            foreach (var slot in components.Where(c => c.Cells.Count >= 2 && c.Cells.Count <= 9).OrderBy(c => c.Cells.Count))
            {
                string fingerprint = Fingerprint(slot.Cells);
                foreach (var key in pool) if (!excluded.Contains(Fingerprint(ShapeLibrary.Shapes[key])) && Fingerprint(ShapeLibrary.Shapes[key]) == fingerprint) return Build(key);
            }
            var keys = pool.Where(k => !excluded.Contains(Fingerprint(ShapeLibrary.Shapes[k]))).ToArray();
            if (keys.Length == 0) keys = pool;
            if (1 - board.EmptyCount / 64d >= .25)
            {
                PieceData best = null; int score = 0;
                for (int i = 0; i < 12; i++)
                {
                    var candidate = Build(keys[random.Next(keys.Length)]);
                    int value = BestScore(candidate, holes, enclosedCount);
                    if (value > score) { score = value; best = candidate; }
                    if (score >= 2000) break;
                }
                if (best != null && score >= 800) return best;
            }
            double emptyFraction = board.EmptyCount / 64d;
            if (emptyFraction > .9) return FromPool(HugePool);
            if (emptyFraction > .75) return FromPool(BigPool);
            PieceData fallback = null;
            for (int i = 0; i < 10; i++) { fallback = Weighted(keys); if (BestScore(fallback, holes, enclosedCount) >= 100) return fallback; }
            return fallback;
        }
        public PieceData[] GenerateTray(int[] targetSkins)
        {
            var tray = new PieceData[3]; var excluded = new HashSet<string>();
            if (presetIndex < ShapeLibrary.Presets.Length)
            {
                for (int i = 0; i < 3; i++) tray[i] = new PieceData(ShapeLibrary.Shapes[ShapeLibrary.Presets[presetIndex][i]], presetSkins[presetIndex][i]);
                presetIndex++;
            }
            else
            {
                int largeCount = 0;
                for (int i = 0; i < 3; i++)
                {
                    var piece = Generate(excluded);
                    for (int attempt = 0; attempt < 30 && !board.CanPlaceAnywhere(piece); attempt++) piece = Generate(excluded);
                    if (1 - board.EmptyCount / 64d >= .2 && piece.Cells.Length >= 7 && largeCount >= 1)
                        for (int attempt = 0; attempt < 30; attempt++) { piece = Generate(excluded); if (piece.Cells.Length < 7 && board.CanPlaceAnywhere(piece)) break; }
                    if (piece.Cells.Length >= 7) largeCount++;
                    excluded.Add(piece.Fingerprint); tray[i] = piece;
                }
            }
            foreach (var piece in tray) if (random.NextDouble() < .5) AssignItems(piece, targetSkins);
            if (!tray.Any(p => p.Items.Any(i => i >= 0))) AssignItems(tray[random.Next(3)], targetSkins);
            return tray;
        }
        private void AssignItems(PieceData piece, int[] targets)
        {
            if (targets.Length > 0 && random.NextDouble() < .7) piece.Skin = targets[random.Next(targets.Length)];
            int[] weights = { 3, 3, 2, 2 };
            int range = Math.Min(piece.Cells.Length, weights.Length), count = range;
            double value = random.NextDouble() * weights.Take(range).Sum();
            for (int i = 0; i < range; i++) { if (value < weights[i]) { count = i + 1; break; } value -= weights[i]; }
            var indices = Enumerable.Range(0, piece.Cells.Length).ToArray();
            for (int i = indices.Length - 1; i > 0; i--) { int j = random.Next(i + 1); int t = indices[i]; indices[i] = indices[j]; indices[j] = t; }
            for (int i = 0; i < count; i++) piece.Items[indices[i]] = piece.Skin;
        }
    }
}
