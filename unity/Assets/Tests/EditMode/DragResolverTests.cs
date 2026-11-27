using LokumJam.Core;
using NUnit.Framework;

namespace LokumJam.Game.Tests.EditMode
{
    public class DragResolverTests
    {
        // 5x1 tahta; blok x=1'de, sağ kenarda aynı renk kapı.
        static Board Corridor()
        {
            return new Board(new Level(5, 1, new Cell[0],
                new[] { new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(1, 0)) },
                new[] { new Gate(Side.Right, 0, 1, BlockColor.Pink) }));
        }

        [Test]
        public void SmallDrag_SnapsBack()
        {
            Assert.That(DragResolver.TryResolve(Corridor(), 1, true, 0.3f, out _), Is.False);
        }

        [Test]
        public void DragRoundsToNearestCell()
        {
            Assert.That(DragResolver.TryResolve(Corridor(), 1, true, 1.6f, out var move), Is.True);
            Assert.That(move, Is.EqualTo(new Move(1, Direction.Right, 2)));
        }

        [Test]
        public void NegativeDrag_MovesLeft()
        {
            Assert.That(DragResolver.TryResolve(Corridor(), 1, true, -0.9f, out var move), Is.True);
            Assert.That(move, Is.EqualTo(new Move(1, Direction.Left, 1)));
        }

        [Test]
        public void DragPastEdge_ClampsToMaxSlide()
        {
            DragResolver.TryResolve(Corridor(), 1, true, 10f, out var move);
            Assert.That(move.Steps, Is.EqualTo(3));
        }

        [Test]
        public void ClampAlong_AllowsOvershootOnlyTowardMatchingGate()
        {
            var board = Corridor();
            Assert.That(DragResolver.ClampAlong(board, 1, true, 10f), Is.EqualTo(3f + DragResolver.ExitOvershoot));
            Assert.That(DragResolver.ClampAlong(board, 1, true, -10f), Is.EqualTo(-1f));
            Assert.That(DragResolver.ClampAlong(board, 1, false, 10f), Is.EqualTo(0f));
        }

        [Test]
        public void PushIntoGateWhenAlreadyAtEdge_Exits()
        {
            var board = new Board(new Level(2, 1, new Cell[0],
                new[] { new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(1, 0)) },
                new[] { new Gate(Side.Right, 0, 1, BlockColor.Pink) }));

            Assert.That(DragResolver.TryResolve(board, 1, true, 0.6f, out var move), Is.True);
            Assert.That(move, Is.EqualTo(new Move(1, Direction.Right, 0)));
            Assert.That(board.Move(move), Is.EqualTo(MoveOutcome.Exited));
        }

        [Test]
        public void VerticalPositiveDrag_IsDown()
        {
            Assert.That(DragResolver.DirectionOf(false, 1f), Is.EqualTo(Direction.Down));
            Assert.That(DragResolver.DirectionOf(false, -1f), Is.EqualTo(Direction.Up));
        }

        [TestCase(1.9f, 1)]  // halkanın üstüne (2) bırakıldı, simitin önüne (1) daha yakın
        [TestCase(2.2f, 3)]  // halkanın üstü, ortadaki boşluğa (3) daha yakın
        [TestCase(3.0f, 3)]  // ortadaki boşluk
        [TestCase(4.4f, 5)]  // halkanın sağ geçidi → simitin arkası
        public void ReleaseOnSimitRing_SnapsToNearestStop(float along, int expected)
        {
            // 7x5: simit (2,1)-(4,3), tekli (0,2) orta satırda.
            var board = new Board(new Level(7, 5, new Cell[0], new[]
            {
                new BlockPlacement(new SimitBlock(1, BlockColor.Cream), new Cell(2, 1)),
                new BlockPlacement(new Block(2, BlockColor.Pink, Shapes.Single), new Cell(0, 2)),
            }, new Gate[0]));

            Assert.That(DragResolver.TryResolve(board, 2, true, along, out var move), Is.True);
            Assert.That(move.Steps, Is.EqualTo(expected));
            Assert.That(board.Move(move), Is.EqualTo(MoveOutcome.Moved));
        }
    }
}
