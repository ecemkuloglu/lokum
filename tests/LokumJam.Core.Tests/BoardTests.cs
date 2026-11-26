using System.Linq;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    public class BoardTests
    {
        // Koordinatlar: x sağa, y aşağı artar. (0,0) sol üst köşe.

        static BlockPlacement Place(int id, BlockColor color, Shape shape, int x, int y)
        {
            return new BlockPlacement(new Block(id, color, shape), new Cell(x, y));
        }

        static Board MakeBoard(
            BlockPlacement[] blocks,
            Gate[] gates = null,
            Cell[] walls = null,
            int width = 5,
            int height = 5,
            int? moveLimit = null)
        {
            return new Board(new Level(width, height, walls ?? new Cell[0], blocks, gates ?? new Gate[0], moveLimit));
        }

        // --- Kayma ---

        [Test]
        public void MaxSlide_StopsAtBoardEdge()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 1, 2) });

            Assert.That(board.MaxSlide(1, Direction.Left), Is.EqualTo(1));
            Assert.That(board.MaxSlide(1, Direction.Right), Is.EqualTo(3));
            Assert.That(board.MaxSlide(1, Direction.Up), Is.EqualTo(2));
            Assert.That(board.MaxSlide(1, Direction.Down), Is.EqualTo(2));
        }

        [Test]
        public void MaxSlide_StopsBeforeWall()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) },
                walls: new[] { new Cell(3, 0) });

            Assert.That(board.MaxSlide(1, Direction.Right), Is.EqualTo(2));
        }

        [Test]
        public void MaxSlide_StopsBeforeOtherBlock()
        {
            var board = MakeBoard(new[]
            {
                Place(1, BlockColor.Pink, Shapes.Horizontal(2), 0, 0),
                Place(2, BlockColor.Green, Shapes.Single, 4, 0),
            });

            Assert.That(board.MaxSlide(1, Direction.Right), Is.EqualTo(2));
        }

        [Test]
        public void MaxSlide_UsesRealCellsNotBoundingBox()
        {
            // L bloğu (0,2)'de:  X.   hücreleri (0,2), (0,3), (1,3). Duvar (1,1)'de.
            //                    XX
            // 1 adım yukarı: (0,1), (0,2), (1,2) boş. Sınırlayıcı kutu (1,1)'deki duvarı
            // kapsardı, ama L'nin o köşesi boş olduğu için hareket geçerli olmalı.
            // 2. adımda sağ hücre (1,1) duvarına çarpar.
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shape.Parse("X.", "XX"), 0, 2) },
                walls: new[] { new Cell(1, 1) });

            Assert.That(board.MaxSlide(1, Direction.Up), Is.EqualTo(1));
            Assert.That(board.MaxSlide(1, Direction.Right), Is.EqualTo(3));
        }

        [Test]
        public void Move_ValidSlide_ChangesPositionAndCountsOneMove()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) }, moveLimit: 10);

            var outcome = board.Move(new Move(1, Direction.Right, 3));

            Assert.That(outcome, Is.EqualTo(MoveOutcome.Moved));
            Assert.That(board.PositionOf(1), Is.EqualTo(new Cell(3, 0)));
            Assert.That(board.MovesUsed, Is.EqualTo(1));
            Assert.That(board.MovesLeft, Is.EqualTo(9));
        }

        [Test]
        public void Move_TooFar_IsInvalidAndChangesNothing()
        {
            var board = MakeBoard(new[]
            {
                Place(1, BlockColor.Pink, Shapes.Single, 0, 0),
                Place(2, BlockColor.Green, Shapes.Single, 2, 0),
            });

            var outcome = board.Move(new Move(1, Direction.Right, 2));

            Assert.That(outcome, Is.EqualTo(MoveOutcome.Invalid));
            Assert.That(board.PositionOf(1), Is.EqualTo(new Cell(0, 0)));
            Assert.That(board.MovesUsed, Is.EqualTo(0));
        }

        [Test]
        public void Move_FreesOldCellsAndOccupiesNewOnes()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Horizontal(2), 0, 0) });

            board.Move(new Move(1, Direction.Down, 2));

            Assert.That(board.BlockAt(new Cell(0, 0)), Is.Null);
            Assert.That(board.BlockAt(new Cell(1, 2))?.Id, Is.EqualTo(1));
        }

        [Test]
        public void Move_UnknownBlock_IsInvalid()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) });

            Assert.That(board.Move(new Move(99, Direction.Right, 1)), Is.EqualTo(MoveOutcome.Invalid));
        }

        // --- Kapıdan çıkış ---

        [Test]
        public void Move_IntoMatchingGate_ExitsBlock()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 2, 3) },
                new[] { new Gate(Side.Top, 2, 1, BlockColor.Pink) });

            var outcome = board.Move(new Move(1, Direction.Up, 3));

            Assert.That(outcome, Is.EqualTo(MoveOutcome.Exited));
            Assert.That(board.Contains(1), Is.False);
            Assert.That(board.BlockAt(new Cell(2, 0)), Is.Null);
        }

        [Test]
        public void Move_ToEdgeWithWrongColorGate_StopsAtEdge()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 2, 3) },
                new[] { new Gate(Side.Top, 2, 1, BlockColor.Green) });

            var outcome = board.Move(new Move(1, Direction.Up, 3));

            Assert.That(outcome, Is.EqualTo(MoveOutcome.Moved));
            Assert.That(board.PositionOf(1), Is.EqualTo(new Cell(2, 0)));
        }

        [Test]
        public void Move_BlockWiderThanGate_DoesNotExit()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Horizontal(3), 1, 4) },
                new[] { new Gate(Side.Top, 1, 2, BlockColor.Pink) });

            Assert.That(board.Move(new Move(1, Direction.Up, 4)), Is.EqualTo(MoveOutcome.Moved));
            Assert.That(board.Contains(1), Is.True);
        }

        [Test]
        public void Move_BlockNotAlignedWithGate_DoesNotExit()
        {
            // Kapı x=0..1, blok x=1..2: genişlik yeter ama hizalı değil.
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Horizontal(2), 1, 4) },
                new[] { new Gate(Side.Top, 0, 2, BlockColor.Pink) });

            Assert.That(board.Move(new Move(1, Direction.Up, 4)), Is.EqualTo(MoveOutcome.Moved));
        }

        [Test]
        public void Move_BlockNarrowerThanGate_Exits()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Yellow, Shapes.Vertical(2), 0, 2) },
                new[] { new Gate(Side.Right, 1, 4, BlockColor.Yellow) });

            Assert.That(board.Move(new Move(1, Direction.Right, 4)), Is.EqualTo(MoveOutcome.Exited));
        }

        [Test]
        public void Move_StoppedByBlockBeforeGate_DoesNotExit()
        {
            var board = MakeBoard(
                new[]
                {
                    Place(1, BlockColor.Pink, Shapes.Single, 0, 2),
                    Place(2, BlockColor.Green, Shapes.Single, 4, 2),
                },
                new[] { new Gate(Side.Right, 2, 1, BlockColor.Pink) });

            Assert.That(board.Move(new Move(1, Direction.Right, 3)), Is.EqualTo(MoveOutcome.Moved));
            Assert.That(board.Contains(1), Is.True);
        }

        [Test]
        public void Move_ZeroSteps_WhenAlreadyAtGate_Exits()
        {
            // Blok zaten kenara yaslı; kapıya doğru itmek tek hamlede çıkarır.
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 4) },
                new[] { new Gate(Side.Bottom, 0, 1, BlockColor.Pink) });

            Assert.That(board.Move(new Move(1, Direction.Down, 0)), Is.EqualTo(MoveOutcome.Exited));
            Assert.That(board.MovesUsed, Is.EqualTo(1));
        }

        [Test]
        public void Move_ZeroSteps_WithoutExit_IsInvalid()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 4) });

            Assert.That(board.Move(new Move(1, Direction.Down, 0)), Is.EqualTo(MoveOutcome.Invalid));
            Assert.That(board.MovesUsed, Is.EqualTo(0));
        }

        [Test]
        public void Move_ShortOfEdge_DoesNotExitEvenIfGateAhead()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 2, 4) },
                new[] { new Gate(Side.Top, 2, 1, BlockColor.Pink) });

            Assert.That(board.Move(new Move(1, Direction.Up, 2)), Is.EqualTo(MoveOutcome.Moved));
            Assert.That(board.PositionOf(1), Is.EqualTo(new Cell(2, 2)));
        }

        // --- Kazanma / kaybetme ---

        [Test]
        public void LastBlockExits_GameIsWon()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) },
                new[] { new Gate(Side.Left, 0, 1, BlockColor.Pink) });

            board.Move(new Move(1, Direction.Left, 0));

            Assert.That(board.Status, Is.EqualTo(GameStatus.Won));
        }

        [Test]
        public void MoveLimitReachedWithBlocksLeft_GameIsLost()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) }, moveLimit: 2);

            board.Move(new Move(1, Direction.Right, 1));
            Assert.That(board.Status, Is.EqualTo(GameStatus.Playing));
            board.Move(new Move(1, Direction.Right, 1));

            Assert.That(board.Status, Is.EqualTo(GameStatus.Lost));
        }

        [Test]
        public void WinningOnLastAllowedMove_IsWonNotLost()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) },
                new[] { new Gate(Side.Right, 0, 1, BlockColor.Pink) },
                moveLimit: 1);

            board.Move(new Move(1, Direction.Right, 4));

            Assert.That(board.Status, Is.EqualTo(GameStatus.Won));
        }

        [Test]
        public void NoMoveLimit_NeverLoses()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) });

            for (int i = 0; i < 50; i++)
                board.Move(new Move(1, i % 2 == 0 ? Direction.Right : Direction.Left, 1));

            Assert.That(board.Status, Is.EqualTo(GameStatus.Playing));
            Assert.That(board.MovesLeft, Is.Null);
        }

        [Test]
        public void AfterGameOver_MovesAreInvalid()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) }, moveLimit: 1);
            board.Move(new Move(1, Direction.Right, 1));

            Assert.That(board.Move(new Move(1, Direction.Right, 1)), Is.EqualTo(MoveOutcome.Invalid));
            Assert.That(board.MovesUsed, Is.EqualTo(1));
        }

        [Test]
        public void EmptyLevel_StartsWon()
        {
            Assert.That(MakeBoard(new BlockPlacement[0]).Status, Is.EqualTo(GameStatus.Won));
        }

        // --- Yasal hamleler ve kopyalama (çözücü için) ---

        [Test]
        public void GetLegalMoves_ListsEverySlideDistanceAndExits()
        {
            // 3x1 tahta, tek blok ortada, sol kapı aynı renk.
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 1, 0) },
                new[] { new Gate(Side.Left, 0, 1, BlockColor.Pink) },
                width: 3, height: 1);

            var moves = board.GetLegalMoves().ToList();

            Assert.That(moves, Is.EquivalentTo(new[]
            {
                new Move(1, Direction.Left, 1),   // kenara gelir ve kapıdan çıkar
                new Move(1, Direction.Right, 1),
            }));
        }

        [Test]
        public void GetLegalMoves_IncludesZeroStepExit()
        {
            var board = MakeBoard(
                new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) },
                new[] { new Gate(Side.Left, 0, 1, BlockColor.Pink) },
                width: 2, height: 1);

            Assert.That(board.GetLegalMoves(), Has.Member(new Move(1, Direction.Left, 0)));
        }

        [Test]
        public void EveryLegalMove_IsAcceptedByMove()
        {
            var board = MakeBoard(
                new[]
                {
                    Place(1, BlockColor.Pink, Shape.Parse("X.", "XX"), 0, 0),
                    Place(2, BlockColor.Green, Shapes.Vertical(2), 3, 1),
                    Place(3, BlockColor.Yellow, Shapes.Single, 1, 4),
                },
                new[]
                {
                    new Gate(Side.Top, 0, 2, BlockColor.Pink),
                    new Gate(Side.Right, 0, 3, BlockColor.Green),
                },
                walls: new[] { new Cell(2, 2) });

            foreach (var move in board.GetLegalMoves())
            {
                var copy = board.Clone();
                Assert.That(copy.Move(move), Is.Not.EqualTo(MoveOutcome.Invalid), move.ToString());
            }
        }

        [Test]
        public void Clone_IsIndependentOfOriginal()
        {
            var board = MakeBoard(new[] { Place(1, BlockColor.Pink, Shapes.Single, 0, 0) }, moveLimit: 5);
            var copy = board.Clone();

            copy.Move(new Move(1, Direction.Right, 2));

            Assert.That(board.PositionOf(1), Is.EqualTo(new Cell(0, 0)));
            Assert.That(board.MovesUsed, Is.EqualTo(0));
            Assert.That(copy.PositionOf(1), Is.EqualTo(new Cell(2, 0)));
        }
    }
}
