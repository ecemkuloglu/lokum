using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using LokumJam.Core;
using LokumJam.Core.Data;

namespace LokumJam.LevelLab
{
    /// <summary>
    /// Bölüm tasarımı için komut satırı aracı.
    ///   stats [klasör]      Tüm bölümlerin özet tablosu (en kısa çözüm, durum sayısı, uyarılar).
    ///   show &lt;dosya&gt;...    Tahtayı metin olarak çizer ve en kısa çözümü yazar.
    /// </summary>
    static class Program
    {
        static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string command = args.Length > 0 ? args[0] : "stats";
            try
            {
                switch (command)
                {
                    case "stats": Stats(args.Length > 1 ? args[1] : DefaultFolder()); return 0;
                    case "show": foreach (var file in args.Skip(1)) Show(file); return 0;
                    case "generate": Generate(args.Skip(1).ToArray()); return 0;
                    case "addwalls": AddWalls(args[1], args.Length > 2 ? int.Parse(args[2]) : 1, args.Length > 3 ? args[3] : args[1]); return 0;
                    default:
                        Console.Error.WriteLine("Kullanım: stats [klasör] | show <dosya>...");
                        return 2;
                }
            }
            catch (Exception e) when (e is LevelFormatException || e is IOException || e is JsonException)
            {
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }

        static string DefaultFolder()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "LokumJam.sln"))) dir = dir.Parent;
            if (dir == null) throw new IOException("LokumJam.sln bulunamadı; klasörü elle verin.");
            return Path.Combine(dir.FullName, "unity", "Assets", "Resources", "Levels");
        }

        static LevelData Load(string file) => JsonSerializer.Deserialize<LevelData>(File.ReadAllText(file), Json);

        static void Stats(string folder)
        {
            Console.WriteLine($"{"Bölüm",-6} {"Ad",-14} {"Tahta",-6} {"Blok",4} {"Duvar",5} {"Sınır",5} {"Çözüm",6} {"Durum",9} {"Hemen",5} {"Etki",4} {"Kilit",5} {"Simit",5}  Uyarılar");
            foreach (var file in Directory.GetFiles(folder, "*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                var data = Load(file);
                var level = LevelConverter.ToLevel(data);
                var a = LevelAnalyzer.Analyze(level);
                var notes = LevelEditing.Check(data).Warnings.ToList();
                if (a.UselessWalls.Count > 0) notes.Add("işe yaramayan duvar: " + string.Join(" ", a.UselessWalls));
                if (a.TunnelGain == 0) notes.Add("simit geçidi kullanılmıyor");
                if (a.LockCost >= 0 && !a.LocksMatter) notes.Add("kilit süs: ne çözümü uzatıyor ne bir çıkışı engelliyor");
                else if (a.LockCost == 0) notes.Add($"kilit yalnızca sırayı belirliyor ({a.LockedImmediateExits} çıkışı engelliyor)");
                if (!a.Solve.IsOptimal && a.Solve.Status == SolveStatus.Solved) notes.Add("çözüm en kısa olmayabilir");

                string solution = a.Solve.Status == SolveStatus.Solved ? a.Solve.MinMoves.ToString() : a.Solve.Status.ToString();
                Console.WriteLine($"{data.id,-6} {data.name,-14} {data.width + "x" + data.height,-6} {data.blocks.Count,4} {data.walls.Count,5} " +
                                  $"{(data.moveLimit == 0 ? "-" : data.moveLimit.ToString()),5} {solution,6} {a.Solve.StatesExplored,9:N0} {a.ImmediateExits,5} {a.Interference,4} {(a.LockCost < 0 ? "-" : a.LockCost.ToString()),5} {Tunnel(a),5}  {string.Join("; ", notes)}");
            }
        }

        /// <summary>
        /// generate out=klasör n=2000 interference=0 keys=0 locks=0 lockcost=0 simits=0 tunnel=0 blocks=5 walls=0 colors=5 min=6 max=12 immediate=1 seed=1 top=8 size=6
        /// </summary>
        static void Generate(string[] args)
        {
            var opt = args.Select(a => a.Split('=', 2)).ToDictionary(p => p[0], p => p.Length > 1 ? p[1] : "");
            int Get(string key, int fallback) => opt.TryGetValue(key, out var v) ? int.Parse(v) : fallback;
            string outDir = opt.TryGetValue("out", out var o) ? o : "candidates";
            Directory.CreateDirectory(outDir);

            int size = Get("size", 6);
            var generator = new Generator(Get("seed", 1))
            {
                Width = size, Height = size,
                Blocks = Get("blocks", 5), Walls = Get("walls", 0), Colors = Get("colors", 5),
                Keys = Get("keys", 0), Locks = Get("locks", 0), Simits = Get("simits", 0),
            };
            if (opt.TryGetValue("shapes", out var shapes)) generator.ShapePool = shapes.Split(',');
            int minLockCost = Get("lockcost", 0), minTunnel = Get("tunnel", 0);
            int minInterference = Get("interference", 0), min = Get("min", 6), max = Get("max", 12), maxImmediate = Get("immediate", 1), top = Get("top", 8);

            var found = new System.Collections.Generic.List<(LevelData Data, LevelAnalysis Analysis)>();
            int n = Get("n", 2000);
            for (int i = 0; i < n; i++)
            {
                var data = generator.TryCreate("c" + i);
                if (data == null || LevelEditing.Check(data).Errors.Count > 0) continue;
                var level = LevelConverter.ToLevel(data);
                var quick = Solver.Solve(level, 40_000);
                if (quick.Status != SolveStatus.Solved || !quick.IsOptimal || quick.MinMoves < min || quick.MinMoves > max) continue;
                var analysis = LevelAnalyzer.Analyze(level, 40_000);
                if (analysis.ImmediateExits > maxImmediate || analysis.UselessWalls.Count > 0 || analysis.Interference < minInterference) continue;
                if (minLockCost > 0 && analysis.LockCost < minLockCost) continue;
                if (minTunnel > 0 && analysis.TunnelGain < minTunnel) continue;
                found.Add((data, analysis));
            }

            Console.WriteLine($"{found.Count} uygun aday bulundu; en geniş arama gerektiren {top} tanesi:");
            foreach (var (data, analysis) in found.OrderByDescending(f => f.Analysis.Interference * 1000 + Math.Min(999, f.Analysis.Solve.StatesExplored / 50)).Take(top))
            {
                File.WriteAllText(Path.Combine(outDir, data.id + ".json"), LevelFile.Format(data));
                Console.WriteLine($"-- {data.id}: {analysis.Solve.MinMoves} hamle, {analysis.Solve.StatesExplored:N0} durum, başta çıkabilen {analysis.ImmediateExits}, etkileşim {analysis.Interference}");
                Console.WriteLine(Draw(LevelConverter.ToLevel(data)));
            }
        }

        /// <summary>
        /// addwalls &lt;dosya&gt; [adet] [çıktı]: Her adımda, duvar olunca etkileşimi (sonra en kısa çözümü) en çok artıran boş hücreyi
        /// duvar yapar (eşitlikte durum sayısını büyüten). Böylece her duvar bulmacaya katkı verir.
        /// </summary>
        static void AddWalls(string file, int count, string output)
        {
            var data = Load(file);
            for (int n = 0; n < count; n++)
            {
                var baseline = LevelAnalyzer.Analyze(LevelConverter.ToLevel(data));
                (Cell Cell, int Score, LevelAnalysis A)? best = null;
                for (int x = 0; x < data.width; x++)
                    for (int y = 0; y < data.height; y++)
                    {
                        var cell = new Cell(x, y);
                        if (LevelEditing.IsWall(data, cell) || LevelEditing.BlockAt(data, cell) != null) continue;
                        LevelEditing.ToggleWall(data, cell);
                        var a = LevelAnalyzer.Analyze(LevelConverter.ToLevel(data), 100_000);
                        LevelEditing.ToggleWall(data, cell);
                        if (a.Solve.Status != SolveStatus.Solved || !a.Solve.IsOptimal || a.UselessWalls.Count > 0) continue;
                        int score = a.Interference * 100_000 + (a.Solve.MinMoves - baseline.Solve.MinMoves) * 10_000 + Math.Min(9_999, a.Solve.StatesExplored / 10);
                        if (best == null || score > best.Value.Score) best = (cell, score, a);
                    }
                if (best == null) { Console.WriteLine("Katkı veren duvar bulunamadı."); break; }
                LevelEditing.ToggleWall(data, best.Value.Cell);
                Console.WriteLine($"Duvar {best.Value.Cell}: {baseline.Solve.MinMoves} → {best.Value.A.Solve.MinMoves} hamle, etkileşim {best.Value.A.Interference}");
            }
            File.WriteAllText(output, LevelFile.Format(data));
            Show(output);
        }

        static string Tunnel(LevelAnalysis a) =>
            a.TunnelGain < 0 ? "-" : a.TunnelGain == LevelAnalysis.TunnelRequired ? "şart" : a.TunnelGain.ToString();

        static void Show(string file)
        {
            var data = Load(file);
            var level = LevelConverter.ToLevel(data);
            Console.WriteLine($"== {data.id} · {data.name} ==");
            Console.WriteLine(Draw(level));

            var timer = Stopwatch.StartNew();
            var a = LevelAnalyzer.Analyze(level);
            if (a.LockCost >= 0) Console.WriteLine($"Kilit maliyeti: {a.LockCost} hamle");
            if (a.TunnelGain >= 0) Console.WriteLine($"Simit geçidi kazancı: {Tunnel(a)}");
            Console.WriteLine($"{a.Solve.Status}, {a.Solve.MinMoves} hamle, {a.Solve.StatesExplored:N0} durum, {timer.ElapsedMilliseconds} ms, başta çıkabilen {a.ImmediateExits} blok, etkileşim {a.Interference}");
            if (a.UselessWalls.Count > 0) Console.WriteLine("İşe yaramayan duvarlar: " + string.Join(" ", a.UselessWalls));

            var board = new Board(new Level(level.Width, level.Height, level.Walls, level.Blocks, level.Gates, null));
            for (int i = 0; i < a.Solve.Solution.Count; i++)
            {
                var move = a.Solve.Solution[i];
                var color = board.Blocks.First(b => b.Id == move.BlockId).Color;
                var outcome = board.Move(move);
                Console.WriteLine($"  {i + 1,2}. {Letter(color)}{move.BlockId} {move.Direction,-5} {move.Steps}{(outcome == MoveOutcome.Exited ? "  → çıktı" : "")}");
            }
            Console.WriteLine();
        }

        /// <summary>Tahtanın metin çizimi: büyük harf blok, # duvar, kenarlardaki küçük harfler kapı.</summary>
        public static string Draw(Level level)
        {
            int w = level.Width, h = level.Height;
            var grid = new char[w + 2, h + 2];
            for (int x = 0; x < w + 2; x++)
                for (int y = 0; y < h + 2; y++)
                    grid[x, y] = (x == 0 || y == 0 || x == w + 1 || y == h + 1) ? ' ' : '.';
            foreach (var wall in level.Walls) grid[wall.X + 1, wall.Y + 1] = '#';
            foreach (var p in level.Blocks)
                foreach (var c in p.Block.Shape.Cells)
                    grid[p.Position.X + c.X + 1, p.Position.Y + c.Y + 1] = Letter(p.Block.Color);
            foreach (var gate in level.Gates)
                for (int i = gate.Start; i <= gate.End; i++)
                {
                    char g = char.ToLowerInvariant(Letter(gate.Color));
                    switch (gate.Side)
                    {
                        case Side.Top: grid[i + 1, 0] = g; break;
                        case Side.Bottom: grid[i + 1, h + 1] = g; break;
                        case Side.Left: grid[0, i + 1] = g; break;
                        default: grid[w + 1, i + 1] = g; break;
                    }
                }

            var sb = new StringBuilder();
            for (int y = 0; y < h + 2; y++)
            {
                for (int x = 0; x < w + 2; x++) sb.Append(grid[x, y]).Append(' ');
                sb.AppendLine();
            }
            var keys = level.Blocks.Where(p => p.Block.IsKey).Select(p => $"{Letter(p.Block.Color)}{p.Block.Id}@{p.Position}").ToList();
            var locks = level.Gates.Where(g => g.Locked).Select(g => $"{g.Side} {g.Start}..{g.End} {g.Color}").ToList();
            if (keys.Count > 0) sb.AppendLine("  Anahtar: " + string.Join(", ", keys));
            if (locks.Count > 0) sb.AppendLine("  Kilitli: " + string.Join(", ", locks));
            return sb.ToString();
        }

        static char Letter(BlockColor color)
        {
            switch (color)
            {
                case BlockColor.Pink: return 'P';
                case BlockColor.Green: return 'G';
                case BlockColor.Yellow: return 'Y';
                case BlockColor.Orange: return 'O';
                case BlockColor.Red: return 'R';
                case BlockColor.Purple: return 'U';
                default: return 'C';
            }
        }
    }
}
