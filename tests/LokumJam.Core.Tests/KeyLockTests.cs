using System;
using System.Linq;
using LokumJam.Core.Data;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    /// <summary>Kapalıçarşı mekaniği: anahtar lokum ve kilitli kapı.</summary>
    public class KeyLockTests
    {
        // 4x4 tahta. Pembe (0,3) kilitli üst kapının (x=0) hizasında; yeşil anahtar (3,3) sağ kapının (y=3) hizasında.
        static Level TwoBlockLevel(bool secondKey = false) => new Level(4, 4, new Cell[0], new[]
        {
            new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(0, 3)),
            new BlockPlacement(new KeyBlock(2, BlockColor.Green, Shapes.Single), new Cell(3, 3)),
            new BlockPlacement(secondKey ? new KeyBlock(3, BlockColor.Yellow, Shapes.Single) : new Block(3, BlockColor.Yellow, Shapes.Single), new Cell(1, 0)),
        }, new[]
        {
            new Gate(Side.Top, 0, 1, BlockColor.Pink, locked: true),
            new Gate(Side.Right, 3, 1, BlockColor.Green),
            new Gate(Side.Top, 1, 1, BlockColor.Yellow),
        });

        [Test]
        public void LockedGate_DoesNotLetBlockOut_UntilKeyExits()
        {
            var board = new Board(TwoBlockLevel());

            Assert.That(board.LocksOpen, Is.False);
            Assert.That(board.WouldExit(1, Direction.Up), Is.False);
            Assert.That(board.Move(new Move(1, Direction.Up, 3)), Is.EqualTo(MoveOutcome.Moved), "kilitli kapıya yaslanır ama çıkmaz");
            Assert.That(board.Move(new Move(1, Direction.Up, 0)), Is.EqualTo(MoveOutcome.Invalid), "kilitliyken itmek de çıkarmaz");

            Assert.That(board.Move(new Move(2, Direction.Right, 0)), Is.EqualTo(MoveOutcome.Exited), "anahtar kendi kapısından çıkar");
            Assert.That(board.LocksOpen, Is.True);
            Assert.That(board.Move(new Move(1, Direction.Up, 0)), Is.EqualTo(MoveOutcome.Exited), "kilit açıldı");
        }

        [Test]
        public void TwoKeys_LockOpensOnlyAfterBoth()
        {
            var board = new Board(TwoBlockLevel(secondKey: true));
            Assert.That(board.KeysLeft, Is.EqualTo(2));

            board.Move(new Move(2, Direction.Right, 0));
            Assert.That(board.LocksOpen, Is.False);
            Assert.That(board.WouldExit(1, Direction.Up), Is.False);

            board.Move(new Move(3, Direction.Up, 0));
            Assert.That(board.LocksOpen, Is.True);
            Assert.That(board.WouldExit(1, Direction.Up), Is.True);
        }

        [Test]
        public void Clone_KeepsLockState()
        {
            var board = new Board(TwoBlockLevel());
            board.Move(new Move(2, Direction.Right, 0));
            var copy = board.Clone();

            Assert.That(copy.LocksOpen, Is.True);
            Assert.That(new Board(TwoBlockLevel()).Clone().LocksOpen, Is.False);
        }

        [Test]
        public void LevelWithoutKeys_IsSolvedAsBefore_LocksAreIrrelevant()
        {
            var board = new Board(new Level(3, 1, new Cell[0],
                new[] { new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(0, 0)) },
                new[] { new Gate(Side.Right, 0, 1, BlockColor.Pink) }));
            Assert.That(board.LocksOpen, Is.True);
        }

        [Test]
        public void LockedGateWithoutAnyKey_IsInvalid()
        {
            Assert.Throws<ArgumentException>(() => new Level(3, 3, new Cell[0],
                new[] { new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(0, 0)) },
                new[] { new Gate(Side.Top, 0, 1, BlockColor.Pink, locked: true) }));
        }

        [Test]
        public void Solver_ExitsKeyBeforeLockedColor()
        {
            var result = Solver.Solve(TwoBlockLevel());

            Assert.That(result.Status, Is.EqualTo(SolveStatus.Solved));
            var order = result.Solution.Select(m => m.BlockId).ToList();
            Assert.That(order.IndexOf(2), Is.LessThan(order.LastIndexOf(1)), "anahtar, kilitli kapıyı kullanan bloktan önce çıkmalı");
            Assert.That(result.MinMoves, Is.EqualTo(3));
        }

        [Test]
        public void Solver_KeyWhoseOnlyGateIsLocked_IsUnsolvableWithoutSearching()
        {
            var level = new Level(3, 3, new Cell[0],
                new[] { new BlockPlacement(new KeyBlock(1, BlockColor.Pink, Shapes.Single), new Cell(0, 0)) },
                new[] { new Gate(Side.Top, 0, 1, BlockColor.Pink, locked: true) });

            var result = Solver.Solve(level);

            Assert.That(result.Status, Is.EqualTo(SolveStatus.Unsolvable));
            Assert.That(result.StatesExplored, Is.EqualTo(1));
        }

        [Test]
        public void Solver_AgreesWithExhaustiveSearch_OnKeyLevel()
        {
            // Anahtar (yeşil), kilitli pembe kapının önünü kapatıyor; önce anahtarın yolu açılmalı.
            var level = new Level(4, 4, new[] { new Cell(2, 2) }, new[]
            {
                new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Vertical(2)), new Cell(0, 2)),
                new BlockPlacement(new KeyBlock(2, BlockColor.Green, Shapes.Horizontal(2)), new Cell(0, 0)),
                new BlockPlacement(new Block(3, BlockColor.Yellow, Shapes.Single), new Cell(3, 0)),
            }, new[]
            {
                new Gate(Side.Top, 0, 1, BlockColor.Pink, locked: true),
                new Gate(Side.Right, 0, 1, BlockColor.Green),
                new Gate(Side.Bottom, 3, 1, BlockColor.Yellow),
            });

            var result = Solver.Solve(level);

            Assert.That(result.Status, Is.EqualTo(SolveStatus.Solved));
            Assert.That(result.MinMoves, Is.EqualTo(Bfs(level)));
        }

        static int Bfs(Level level)
        {
            var start = new Board(level);
            var seen = new System.Collections.Generic.HashSet<string> { Key(start) };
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
                        if (seen.Add(Key(child))) next.Add(child);
                    }
                }
                frontier = next;
            }
            return -1;
        }

        static string Key(Board board) =>
            string.Join(";", board.Blocks.OrderBy(b => b.Id).Select(b => $"{b.Id}@{board.PositionOf(b.Id)}"));

        [Test]
        public void Analyzer_HandlesLockedGates()
        {
            // Pembe tek başına 1 hamle (kilit açık sayılır), anahtar 1 hamle; birlikte de 3 bloğun toplamı kadar.
            var analysis = LevelAnalyzer.Analyze(TwoBlockLevel());

            Assert.That(analysis.SoloMoves, Is.EqualTo(3));
            Assert.That(analysis.Interference, Is.EqualTo(0));
        }

        // --- Veri ---

        [Test]
        public void Converter_RoundTripsKeysAndLocks()
        {
            var data = LevelConverter.FromLevel(TwoBlockLevel(), "t", "t");
            Assert.That(data.blocks.Single(b => b.id == 2).key, Is.True);
            Assert.That(data.blocks.Single(b => b.id == 1).key, Is.False);
            Assert.That(data.gates.Single(g => g.color == "pink").locked, Is.True);

            var json = LevelJson.Write(data);
            var level = LevelConverter.ToLevel(LevelJson.Read(json));
            Assert.That(level.Blocks.Single(p => p.Block.Id == 2).Block, Is.InstanceOf<KeyBlock>());
            Assert.That(level.Gates.Single(g => g.Color == BlockColor.Pink).Locked, Is.True);
        }

        [Test]
        public void OldFilesWithoutKeyFields_LoadAsPlainBlocks()
        {
            var level = LevelConverter.ToLevel(LevelJson.Read(TestLevels.ClassicJson));
            Assert.That(level.Blocks.Any(p => p.Block.IsKey), Is.False);
            Assert.That(level.Gates.Any(g => g.Locked), Is.False);
        }

        [Test]
        public void Editing_TogglesKeyAndLock_AndWarnsAboutUnusableKey()
        {
            var data = new LevelData { id = "t", width = 4, height = 4 };
            LevelEditing.AddBlock(data, new[] { new Cell(0, 0) }, BlockColor.Pink);
            LevelEditing.SetGate(data, Side.Top, 0, 0, BlockColor.Pink);

            Assert.That(LevelEditing.ToggleKeyAt(data, new Cell(0, 0)), Is.True);
            Assert.That(LevelEditing.ToggleLockAt(data, Side.Top, 0), Is.True);
            Assert.That(data.blocks[0].key && data.gates[0].locked, Is.True);
            Assert.That(LevelEditing.Check(data).Warnings, Has.Some.Contains("kilitsiz kapı yok"));

            Assert.That(LevelEditing.ToggleKeyAt(data, new Cell(3, 3)), Is.False, "boş hücre");
            Assert.That(LevelEditing.ToggleLockAt(data, Side.Left, 0), Is.False, "kapı yok");
        }
    }
}
