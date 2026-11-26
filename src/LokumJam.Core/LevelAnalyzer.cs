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
            int immediate = board.Blocks.Count(b =>
                new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right }.Any(d => board.WouldExit(b.Id, d)));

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
                var alone = Solver.Solve(new Level(level.Width, level.Height, level.Walls, new[] { placement }, level.Gates, null), maxStates);
                if (alone.Status != SolveStatus.Solved) { solo = -1; break; }
                solo += alone.MinMoves;
            }

            return new LevelAnalysis(solve, immediate, useless, solo);
        }

        static Level WithoutLimit(Level level, IEnumerable<Cell> walls) =>
            new Level(level.Width, level.Height, walls, level.Blocks, level.Gates, null);
    }
}
