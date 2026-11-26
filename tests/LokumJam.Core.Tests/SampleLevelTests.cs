using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    public class SampleLevelTests
    {
        [Test]
        public void Tutorial_KnownSolution_WinsInNineMoves()
        {
            var board = new Board(SampleLevels.Tutorial());
            const int pink = 1, green = 2, yellow = 3, orange = 4;

            var solution = new[]
            {
                (new Move(orange, Direction.Right, 1), MoveOutcome.Moved),
                (new Move(pink, Direction.Up, 2), MoveOutcome.Exited),
                (new Move(orange, Direction.Left, 1), MoveOutcome.Moved),
                (new Move(orange, Direction.Down, 4), MoveOutcome.Moved),
                (new Move(orange, Direction.Left, 1), MoveOutcome.Exited),
                (new Move(green, Direction.Down, 2), MoveOutcome.Moved),
                (new Move(green, Direction.Right, 2), MoveOutcome.Exited),
                (new Move(yellow, Direction.Right, 1), MoveOutcome.Moved),
                (new Move(yellow, Direction.Down, 1), MoveOutcome.Exited),
            };

            foreach (var (move, expected) in solution)
                Assert.That(board.Move(move), Is.EqualTo(expected), move.ToString());

            Assert.That(board.Status, Is.EqualTo(GameStatus.Won));
            Assert.That(board.MovesUsed, Is.EqualTo(9));
        }

        [Test]
        public void Tutorial_PinkCannotExitBeforeOrangeMoves()
        {
            var board = new Board(SampleLevels.Tutorial());

            Assert.That(board.WouldExit(1, Direction.Up), Is.False);
        }
    }
}
