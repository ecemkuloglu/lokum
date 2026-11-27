using System.Linq;
using LokumJam.Core.Data;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    /// <summary>Galata mekaniği: simit. İnce bloklar simitin orta satırı/sütunu boyunca içinden geçer.</summary>
    public class SimitTests
    {
        const int Simit = 1, Pink = 2;

        // 7x5 tahta; simit (2,1)-(4,3) arasında, ortası (3,2). Pembe tekli (0,2): simitin orta satırında.
        static Level Make(BlockPlacement mover, params Gate[] gates) => new Level(7, 5, new Cell[0], new[]
        {
            new BlockPlacement(new SimitBlock(Simit, BlockColor.Cream), new Cell(2, 1)),
            mover,
        }, gates);

        static BlockPlacement Single(int x, int y) => new BlockPlacement(new Block(Pink, BlockColor.Pink, Shapes.Single), new Cell(x, y));

        [Test]
        public void SingleBlock_PassesThroughSimitAlongMiddleRow()
        {
            var board = new Board(Make(Single(0, 2)));

            Assert.That(board.MaxSlide(Pink, Direction.Right), Is.EqualTo(6), "simitin içinden geçip duvara kadar");
            Assert.That(board.CanStop(Pink, Direction.Right, 1), Is.True, "simitin önünde");
            Assert.That(board.CanStop(Pink, Direction.Right, 2), Is.False, "halkanın üstünde durulamaz");
            Assert.That(board.CanStop(Pink, Direction.Right, 3), Is.True, "ortadaki boşlukta durulur");
            Assert.That(board.CanStop(Pink, Direction.Right, 4), Is.False);
            Assert.That(board.CanStop(Pink, Direction.Right, 5), Is.True, "simitin arkasında");

            Assert.That(board.Move(new Move(Pink, Direction.Right, 2)), Is.EqualTo(MoveOutcome.Invalid));
            Assert.That(board.Move(new Move(Pink, Direction.Right, 6)), Is.EqualTo(MoveOutcome.Moved));
            Assert.That(board.PositionOf(Pink), Is.EqualTo(new Cell(6, 2)));
        }

        [Test]
        public void SingleBlock_PassesVerticallyAlongMiddleColumn_ButNotOffAxis()
        {
            var board = new Board(Make(Single(3, 0)));
            Assert.That(board.MaxSlide(Pink, Direction.Down), Is.EqualTo(4));

            // Halkanın köşe sütunundan (x=2) dikey geçiş yok.
            var offAxis = new Board(Make(Single(2, 0)));
            Assert.That(offAxis.MaxSlide(Pink, Direction.Down), Is.EqualTo(0));

            // Orta satırdaki halka hücresine dikey gelince de geçit değil: (2,2) halkası yatay geçittir.
            var fromHole = new Board(Make(Single(3, 2)));
            Assert.That(fromHole.MaxSlide(Pink, Direction.Down), Is.EqualTo(2), "ortadan aşağı, alt geçitten çıkar");
            Assert.That(fromHole.MaxSlide(Pink, Direction.Left), Is.EqualTo(3));
        }

        [Test]
        public void WideBlocks_CannotPass_ThinBarsCan()
        {
            // 2 genişliğinde blok dikey hareket ederken geçemez.
            var wide = new Board(Make(new BlockPlacement(new Block(Pink, BlockColor.Pink, Shapes.Horizontal(2)), new Cell(2, 4))));
            Assert.That(wide.MaxSlide(Pink, Direction.Up), Is.EqualTo(0));

            // Yatay çubuk (yüksekliği 1) yatay hareket ederken geçer.
            var bar = new Board(Make(new BlockPlacement(new Block(Pink, BlockColor.Pink, Shapes.Horizontal(2)), new Cell(0, 2))));
            Assert.That(bar.MaxSlide(Pink, Direction.Right), Is.EqualTo(5));
            Assert.That(bar.CanStop(Pink, Direction.Right, 5), Is.True);
            Assert.That(bar.CanStop(Pink, Direction.Right, 2), Is.False, "çubuk hem halkada hem ortada: durulamaz");
        }

        [Test]
        public void Block_CanExitThroughGateBehindSimit()
        {
            var board = new Board(Make(Single(0, 2), new Gate(Side.Right, 2, 1, BlockColor.Pink)));

            Assert.That(board.WouldExit(Pink, Direction.Right), Is.True);
            Assert.That(board.Move(new Move(Pink, Direction.Right, 6)), Is.EqualTo(MoveOutcome.Exited));
        }

        [Test]
        public void Block_ExitsWhileStillInsideSimitAtEdge()
        {
            // Simit sağ kenara yaslı: tekli, halkanın sağ geçidinin içindeyken kapıdan çıkar.
            var level = new Level(5, 3, new Cell[0], new[]
            {
                new BlockPlacement(new SimitBlock(Simit, BlockColor.Cream), new Cell(2, 0)),
                Single(0, 1),
            }, new[] { new Gate(Side.Right, 1, 1, BlockColor.Pink) });
            var board = new Board(level);

            Assert.That(board.MaxSlide(Pink, Direction.Right), Is.EqualTo(4));
            Assert.That(board.Move(new Move(Pink, Direction.Right, 4)), Is.EqualTo(MoveOutcome.Exited));
        }

        [Test]
        public void Simit_MovesAndExits_AndIsJammedByBlockInItsHole()
        {
            var level = Make(Single(3, 2), new Gate(Side.Top, 2, 3, BlockColor.Cream));
            var board = new Board(level);

            // Ortadaki lokum simiti her yönde kilitler: halkanın hangi kenarı kayarsa kaysın ortaya girer.
            foreach (var direction in new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right })
                Assert.That(board.MaxSlide(Simit, direction), Is.EqualTo(0), direction.ToString());

            Assert.That(board.Move(new Move(Pink, Direction.Down, 2)), Is.EqualTo(MoveOutcome.Moved), "ortadan aşağı geçidi kullanarak çıkar");
            Assert.That(board.Move(new Move(Simit, Direction.Up, 1)), Is.EqualTo(MoveOutcome.Exited));
        }

        [Test]
        public void LegalMoves_NeverStopOnRing()
        {
            var board = new Board(Make(Single(0, 2)));
            var steps = board.GetLegalMoves().Where(m => m.BlockId == Pink && m.Direction == Direction.Right).Select(m => m.Steps);
            Assert.That(steps, Is.EquivalentTo(new[] { 1, 3, 5, 6 }));
        }

        [Test]
        public void Solver_UsesTunnel_AndAgreesWithExhaustiveSearch()
        {
            // Pembe kapı simitin arkasında; dolaşmak yerine içinden geçmek en kısa yol.
            var level = new Level(5, 5, new[] { new Cell(0, 1), new Cell(0, 3) }, new[]
            {
                new BlockPlacement(new SimitBlock(Simit, BlockColor.Yellow), new Cell(1, 1)),
                new BlockPlacement(new Block(Pink, BlockColor.Pink, Shapes.Single), new Cell(0, 2)),
                new BlockPlacement(new Block(3, BlockColor.Green, Shapes.Single), new Cell(4, 0)),
            }, new[]
            {
                new Gate(Side.Right, 2, 1, BlockColor.Pink),
                new Gate(Side.Bottom, 1, 3, BlockColor.Yellow),
                new Gate(Side.Top, 4, 1, BlockColor.Green),
            });

            var result = Solver.Solve(level);

            Assert.That(result.Status, Is.EqualTo(SolveStatus.Solved));
            Assert.That(result.MinMoves, Is.EqualTo(ExhaustiveSearch.MinMoves(level)));
            Assert.That(result.Solution.First(m => m.BlockId == Pink).Direction, Is.EqualTo(Direction.Right));
        }

        [Test]
        public void Converter_RoundTripsSimit_AndRejectsWrongShape()
        {
            var data = LevelConverter.FromLevel(Make(Single(0, 2)), "t", "t");
            Assert.That(data.blocks.Single(b => b.id == Simit).kind, Is.EqualTo("simit"));
            Assert.That(data.blocks.Single(b => b.id == Pink).kind, Is.EqualTo(""));

            var level = LevelConverter.ToLevel(LevelJson.Read(LevelJson.Write(data)));
            Assert.That(level.Blocks.Single(p => p.Block.Id == Simit).Block, Is.InstanceOf<SimitBlock>());

            data.blocks.Single(b => b.id == Simit).shape = new System.Collections.Generic.List<string> { "XX", "XX" };
            Assert.Throws<LevelFormatException>(() => LevelConverter.ToLevel(data));
        }

        [Test]
        public void Editing_AddSimit_RequiresFreeRing()
        {
            var data = new LevelData { id = "t", width = 5, height = 5 };
            LevelEditing.AddBlock(data, new[] { new Cell(2, 2) }, BlockColor.Pink); // ortaya: izinli

            Assert.That(LevelEditing.AddSimit(data, new Cell(1, 1), BlockColor.Cream), Is.GreaterThan(0));
            Assert.That(LevelEditing.AddSimit(data, new Cell(3, 3), BlockColor.Cream), Is.EqualTo(-1), "tahtadan taşar");
            Assert.That(LevelEditing.Check(data).Errors, Is.Empty);
            Assert.That(LevelEditing.ToggleKeyAt(data, new Cell(1, 1)), Is.False, "simit anahtar olamaz");
        }
    }

    /// <summary>Küçük bölümlerde en kısa çözümü her durumu deneyerek bulur (çözücüyü doğrulamak için).</summary>
    public static class ExhaustiveSearch
    {
        public static int MinMoves(Level level)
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
                        Assert.That(child.Move(move), Is.Not.EqualTo(MoveOutcome.Invalid), $"yasal hamle geçersiz çıktı: {move}");
                        if (seen.Add(Key(child))) next.Add(child);
                    }
                }
                frontier = next;
            }
            return -1;
        }

        static string Key(Board board) =>
            string.Join(";", board.Blocks.OrderBy(b => b.Id).Select(b => $"{b.Id}@{board.PositionOf(b.Id)}"));
    }
}
