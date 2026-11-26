using System.IO;
using System.Linq;
using LokumJam.Core.Data;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    public class SolverTests
    {
        static BlockPlacement Place(int id, BlockColor color, Shape shape, int x, int y) =>
            new BlockPlacement(new Block(id, color, shape), new Cell(x, y));

        static Level Make(BlockPlacement[] blocks, Gate[] gates, int w = 4, int h = 4, Cell[] walls = null, int? limit = null) =>
            new Level(w, h, walls ?? new Cell[0], blocks, gates, limit);

        static void AssertSolutionWins(Level level, SolveResult result)
        {
            var board = new Board(new Level(level.Width, level.Height, level.Walls, level.Blocks, level.Gates, null));
            foreach (var move in result.Solution)
                Assert.That(board.Move(move), Is.Not.EqualTo(MoveOutcome.Invalid), move.ToString());
            Assert.That(board.Status, Is.EqualTo(GameStatus.Won));
        }

        [Test]
        public void EmptyLevel_IsSolvedWithZeroMoves()
        {
            var result = Solver.Solve(Make(new BlockPlacement[0], new Gate[0]));
            Assert.That(result.Status, Is.EqualTo(SolveStatus.Solved));
            Assert.That(result.MinMoves, Is.EqualTo(0));
        }

        [Test]
        public void SingleBlockInFrontOfGate_OneMove()
        {
            var level = Make(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 2, 3) },
                new[] { new Gate(Side.Top, 2, 1, BlockColor.Pink) });

            var result = Solver.Solve(level);

            Assert.That(result.MinMoves, Is.EqualTo(1));
            Assert.That(result.Solution[0], Is.EqualTo(new Move(1, Direction.Up, 3)));
        }

        [Test]
        public void BlockNeedingRepositioning_TwoMoves()
        {
            // Kapı x=3'te, blok x=0'da: önce sağa, sonra yukarı.
            var level = Make(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 3) },
                new[] { new Gate(Side.Top, 3, 1, BlockColor.Pink) });

            var result = Solver.Solve(level);

            Assert.That(result.MinMoves, Is.EqualTo(2));
            AssertSolutionWins(level, result);
        }

        [Test]
        public void BlockWithNoMatchingGate_IsUnsolvable()
        {
            var level = Make(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) },
                new[] { new Gate(Side.Top, 0, 1, BlockColor.Green) });

            Assert.That(Solver.Solve(level).Status, Is.EqualTo(SolveStatus.Unsolvable));
        }

        [Test]
        public void BlockTooWideForEveryGate_IsUnsolvable()
        {
            var level = Make(
                new[] { Place(1, BlockColor.Pink, Shapes.Square2, 1, 1) },
                new[] { new Gate(Side.Top, 0, 1, BlockColor.Pink), new Gate(Side.Left, 0, 1, BlockColor.Pink) });

            Assert.That(Solver.Solve(level).Status, Is.EqualTo(SolveStatus.Unsolvable));
        }

        [Test]
        public void BlockerMustMoveFirst()
        {
            // 3x3: pembe (0,2) yukarı çıkmak istiyor, yeşil (0,0) yolu kapatıyor ve sağdan çıkıyor.
            var level = Make(
                new[]
                {
                    Place(1, BlockColor.Pink, Shapes.Single, 0, 2),
                    Place(2, BlockColor.Green, Shapes.Single, 0, 0),
                },
                new[] { new Gate(Side.Top, 0, 1, BlockColor.Pink), new Gate(Side.Right, 0, 1, BlockColor.Green) },
                w: 3, h: 3);

            var result = Solver.Solve(level);

            Assert.That(result.MinMoves, Is.EqualTo(2));
            Assert.That(result.Solution[0].BlockId, Is.EqualTo(2));
            AssertSolutionWins(level, result);
        }

        [Test]
        public void MoveLimitIsIgnoredWhileSearching()
        {
            var level = Make(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 3) },
                new[] { new Gate(Side.Top, 3, 1, BlockColor.Pink) },
                limit: 1);

            Assert.That(Solver.Solve(level).MinMoves, Is.EqualTo(2));
        }

        [Test]
        public void StateLimit_StopsSearch()
        {
            var level = Make(
                new[]
                {
                    Place(1, BlockColor.Pink, Shapes.Single, 0, 0),
                    Place(2, BlockColor.Green, Shapes.Single, 3, 3),
                },
                new[] { new Gate(Side.Top, 3, 1, BlockColor.Pink), new Gate(Side.Left, 0, 1, BlockColor.Green) });

            var result = Solver.Solve(level, maxStates: 5);

            Assert.That(result.Status, Is.EqualTo(SolveStatus.LimitReached));
            Assert.That(result.IsOptimal, Is.False);
        }

        [Test]
        public void NormalSolve_IsOptimal()
        {
            var level = Make(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 3) },
                new[] { new Gate(Side.Top, 3, 1, BlockColor.Pink) });

            Assert.That(Solver.Solve(level).IsOptimal, Is.True);
        }

        /// <summary>8 bloklu açık bir 8x8 tahta: kesin arama sınıra dayanır, yedek arama çözümü kanıtlar.</summary>
        static Level LargeOpenLevel() => new Level(8, 8, new[] { new Cell(3, 3), new Cell(6, 6) }, new[]
        {
            Place(1, BlockColor.Pink, Shapes.Square2, 0, 0), Place(2, BlockColor.Green, Shapes.Vertical(3), 2, 0),
            Place(3, BlockColor.Yellow, Shapes.Horizontal(3), 3, 1), Place(4, BlockColor.Orange, Shapes.L, 6, 0),
            Place(5, BlockColor.Red, Shapes.Single, 0, 4), Place(6, BlockColor.Purple, Shapes.Horizontal(2), 1, 6),
            Place(7, BlockColor.Pink, Shapes.Vertical(2), 5, 5), Place(8, BlockColor.Green, Shapes.T, 2, 4),
        }, new[]
        {
            new Gate(Side.Top, 0, 3, BlockColor.Pink), new Gate(Side.Top, 5, 2, BlockColor.Green),
            new Gate(Side.Right, 0, 3, BlockColor.Orange), new Gate(Side.Right, 5, 3, BlockColor.Yellow),
            new Gate(Side.Bottom, 0, 2, BlockColor.Purple), new Gate(Side.Bottom, 4, 3, BlockColor.Pink),
            new Gate(Side.Left, 2, 3, BlockColor.Red), new Gate(Side.Left, 6, 2, BlockColor.Green),
        }, null);

        [Test]
        public void LargeOpenLevel_IsProvenSolvable()
        {
            var level = LargeOpenLevel();
            var timer = System.Diagnostics.Stopwatch.StartNew();

            var result = Solver.Solve(level);

            TestContext.WriteLine($"{result.Status} hamle={result.MinMoves} en kısa={result.IsOptimal} durum={result.StatesExplored} süre={timer.ElapsedMilliseconds} ms");
            Assert.That(result.Status, Is.EqualTo(SolveStatus.Solved));
            AssertSolutionWins(level, result);
        }

        [Test]
        public void BlockThatFitsNoGate_IsRejectedWithoutSearching()
        {
            var level = Make(
                // 3 genişliğindeki blok üst/alt kapılara sığmaz; sol/sağda pembe kapı yok.
                new[] { Place(1, BlockColor.Pink, Shapes.Horizontal(3), 0, 0) },
                new[] { new Gate(Side.Top, 0, 2, BlockColor.Pink), new Gate(Side.Bottom, 1, 2, BlockColor.Pink), new Gate(Side.Left, 0, 2, BlockColor.Green) });

            var result = Solver.Solve(level);

            Assert.That(result.Status, Is.EqualTo(SolveStatus.Unsolvable));
            Assert.That(result.StatesExplored, Is.EqualTo(1));
        }

        [TestCase(1, 3)]
        [TestCase(8, 10)]
        [TestCase(9, 12)]
        [TestCase(20, 25)]
        public void SuggestMoveLimit_AddsBuffer(int minMoves, int expected)
        {
            Assert.That(Solver.SuggestMoveLimit(minMoves), Is.EqualTo(expected));
        }

        [Test]
        public void Level001_ShortestSolutionIsEightMoves()
        {
            // Elle bulunan çözüm 9 hamleydi; çözücü turuncunun sarı çıktıktan sonra
            // doğrudan (2,4)'e inip soldan çıkabildiğini buldu: 8 hamle.
            var data = LevelJson.Read(File.ReadAllText(Path.Combine(LevelJson.LevelsFolder(), "001.json")));
            var level = LevelConverter.ToLevel(data);

            var result = Solver.Solve(level);

            TestContext.WriteLine(string.Join(" | ", result.Solution) + $" (durum: {result.StatesExplored})");
            Assert.That(result.MinMoves, Is.EqualTo(8));
            AssertSolutionWins(level, result);
        }

        [Test]
        public void Solver_AgreesWithPlainBfsOnSmallLevels()
        {
            // A* sonucunun en kısa olduğunu, her durumu deneyen sade bir BFS ile karşılaştırarak doğrula.
            var levels = new[]
            {
                Make(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 3) }, new[] { new Gate(Side.Top, 3, 1, BlockColor.Pink) }),
                Make(new[]
                {
                    Place(1, BlockColor.Pink, Shapes.Horizontal(2), 0, 0),
                    Place(2, BlockColor.Green, Shapes.Vertical(2), 2, 0),
                    Place(3, BlockColor.Yellow, Shapes.Single, 0, 3),
                }, new[]
                {
                    new Gate(Side.Bottom, 2, 2, BlockColor.Pink),
                    new Gate(Side.Left, 0, 2, BlockColor.Green),
                    new Gate(Side.Right, 3, 1, BlockColor.Yellow),
                }, walls: new[] { new Cell(1, 2) }),
            };

            foreach (var level in levels)
                Assert.That(Solver.Solve(level).MinMoves, Is.EqualTo(PlainBfsMinMoves(level)));
        }

        static int PlainBfsMinMoves(Level level)
        {
            var start = new Board(new Level(level.Width, level.Height, level.Walls, level.Blocks, level.Gates, null));
            var seen = new System.Collections.Generic.HashSet<string> { Describe(start) };
            var frontier = new System.Collections.Generic.List<Board> { start };
            for (int depth = 0; frontier.Count > 0; depth++)
            {
                var next = new System.Collections.Generic.List<Board>();
                foreach (var board in frontier)
                {
                    if (board.Status == GameStatus.Won) return depth;
                    foreach (var move in board.GetLegalMoves())
                    {
                        var child = board.Clone();
                        child.Move(move);
                        if (seen.Add(Describe(child))) next.Add(child);
                    }
                }
                frontier = next;
            }
            return -1;
        }

        static string Describe(Board board) =>
            string.Join(";", board.Blocks.OrderBy(b => b.Id).Select(b => $"{b.Id}@{board.PositionOf(b.Id)}"));
    }
}
