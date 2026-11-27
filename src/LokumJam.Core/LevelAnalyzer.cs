using System.Collections.Generic;
using System.Linq;

namespace LokumJam.Core
{
    /// <summary>Bölüm tasarımı için ölçümler: çözüm, ilk bakışta çıkabilen bloklar, işe yaramayan duvarlar.</summary>
    public sealed class LevelAnalysis
    {
        public SolveResult Solve { get; }

        /// <summary>Başlangıçta tek hamlede kapıdan çıkabilen blok sayısı. Çok yüksekse bölüm "kendini çözer".</summary>
        public int ImmediateExits { get; }

        /// <summary>
        /// Kaldırıldığında en kısa çözümü değiştirmeyen duvarlar. Bunlar bulmacaya katkı vermiyor; süs olarak
        /// bilerek konmadıysa kaldırılmalı ya da yeri değiştirilmeli. Çözüm en kısa değilse hesaplanmaz.
        /// </summary>
        public IReadOnlyList<Cell> UselessWalls { get; }

        /// <summary>Her blok tahtada tek başına olsaydı gereken hamlelerin toplamı (duvarlar dahil).</summary>
        public int SoloMoves { get; }

        /// <summary>
        /// Blokların birbirini engellemesinden doğan ek hamle: en kısa çözüm − <see cref="SoloMoves"/>.
        /// 0 ise bloklar birbirinden bağımsızdır, bulmaca yalnızca "hizala ve çıkar"dır. Sıra ve park etme
        /// gerektiren bölümlerde artar; hamle sınırı olmayan bölümlerde asıl zorluk göstergesi budur.
        /// Çözüm en kısa değilse -1.
        /// </summary>
        public int Interference { get; }

        /// <summary>
        /// Kilitlerin bölüme kattığı hamle: en kısa çözüm − kilitler hiç yokmuş gibi en kısa çözüm.
        /// 0 ise kilit süs olarak kalıyor. Kilitli kapı yoksa ya da hesaplanamadıysa -1.
        /// </summary>
        public int LockCost { get; internal set; } = -1;

        /// <summary>Başlangıçta kilit olmasa tek hamlede çıkabilecek ama kilit yüzünden çıkamayan blok sayısı.</summary>
        public int LockedImmediateExits { get; internal set; }

        /// <summary>
        /// Simit geçitlerinin kazandırdığı hamle: geçitler kapalıyken en kısa çözüm − en kısa çözüm.
        /// Geçitler kapalıyken çözüm yoksa <see cref="TunnelRequired"/>. Simit yoksa ya da hesaplanamadıysa -1.
        /// 0 ise simit sıradan bir blok gibi kalıyor.
        /// </summary>
        public int TunnelGain { get; internal set; } = -1;

        public const int TunnelRequired = 99;

        /// <summary>Kilit bölümde bir işe yarıyor mu: çözümü uzatıyor ya da oyuncunun ilk akla gelen çıkışını engelliyor.</summary>
        public bool LocksMatter => LockCost > 0 || LockedImmediateExits > 0;

        public LevelAnalysis(SolveResult solve, int immediateExits, IReadOnlyList<Cell> uselessWalls, int soloMoves)
        {
            Solve = solve;
            ImmediateExits = immediateExits;
            UselessWalls = uselessWalls;
            SoloMoves = soloMoves;
            Interference = solve.Status == SolveStatus.Solved && solve.IsOptimal && soloMoves >= 0 ? solve.MinMoves - soloMoves : -1;
        }
    }

    public static class LevelAnalyzer
    {
        public static LevelAnalysis Analyze(Level level, int maxStates = Solver.DefaultMaxStates)
        {
            var solve = Solver.Solve(level, maxStates);

            var board = new Board(WithoutLimit(level, level.Walls));
            int immediate = CountImmediateExits(board);

            var useless = new List<Cell>();
            if (solve.Status == SolveStatus.Solved && solve.IsOptimal)
            {
                foreach (var wall in level.Walls)
                {
                    var without = WithoutLimit(level, level.Walls.Where(w => !w.Equals(wall)));
                    var other = Solver.Solve(without, maxStates);
                    if (other.Status == SolveStatus.Solved && other.IsOptimal && other.MinMoves == solve.MinMoves)
                        useless.Add(wall);
                }
            }

            int solo = 0;
            foreach (var placement in level.Blocks)
            {
                var alone = Solver.Solve(new Level(level.Width, level.Height, level.Walls, new[] { placement }, SoloGates(level, placement.Block), null), maxStates);
                if (alone.Status != SolveStatus.Solved) { solo = -1; break; }
                solo += alone.MinMoves;
            }

            var analysis = new LevelAnalysis(solve, immediate, useless, solo);
            if (level.Gates.Any(g => g.Locked))
            {
                var openLevel = new Level(level.Width, level.Height, level.Walls, level.Blocks,
                    level.Gates.Select(g => new Gate(g.Side, g.Start, g.Length, g.Color)), null);
                analysis.LockedImmediateExits = CountImmediateExits(new Board(openLevel)) - immediate;
                if (solve.Status == SolveStatus.Solved && solve.IsOptimal)
                {
                    var open = Solver.Solve(openLevel, maxStates);
                    if (open.Status == SolveStatus.Solved && open.IsOptimal) analysis.LockCost = solve.MinMoves - open.MinMoves;
                }
            }
            if (level.Blocks.Any(p => p.Block is SimitBlock) && solve.Status == SolveStatus.Solved && solve.IsOptimal)
            {
                var noTunnels = new Level(level.Width, level.Height, level.Walls,
                    level.Blocks.Select(p => p.Block is SimitBlock
                        ? new BlockPlacement(new Block(p.Block.Id, p.Block.Color, p.Block.Shape), p.Position)
                        : p),
                    level.Gates, null);
                var closed = Solver.Solve(noTunnels, maxStates);
                if (closed.Status == SolveStatus.Unsolvable) analysis.TunnelGain = LevelAnalysis.TunnelRequired;
                else if (closed.Status == SolveStatus.Solved && closed.IsOptimal) analysis.TunnelGain = closed.MinMoves - solve.MinMoves;
            }
            return analysis;
        }

        static int CountImmediateExits(Board board) => board.Blocks.Count(b =>
            new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right }.Any(d => board.WouldExit(b.Id, d)));

        /// <summary>
        /// Blok tahtada tek başınayken kullanabileceği kapılar: kilitli kapılar anahtar olmayan bloklar için açık sayılır
        /// (kilidi açmanın bedeli diğer blokların hamlesidir), anahtar lokumlar için hiç yoktur.
        /// </summary>
        static IEnumerable<Gate> SoloGates(Level level, Block block) =>
            level.Gates.Where(g => !(g.Locked && block.IsKey))
                       .Select(g => g.Locked ? new Gate(g.Side, g.Start, g.Length, g.Color) : g);

        static Level WithoutLimit(Level level, IEnumerable<Cell> walls) =>
            new Level(level.Width, level.Height, walls, level.Blocks, level.Gates, null);
    }
}
