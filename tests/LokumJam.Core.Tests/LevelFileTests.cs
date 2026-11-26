using System.Collections.Generic;
using System.IO;
using System.Linq;
using LokumJam.Core.Data;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    /// <summary>Oyundaki gerçek bölüm dosyalarını (unity/Assets/Resources/Levels/*.json) denetler.</summary>
    public class LevelFileTests
    {
        static IEnumerable<string> LevelFiles() =>
            Directory.GetFiles(LevelJson.LevelsFolder(), "*.json").OrderBy(f => f).Select(Path.GetFileName);

        static LevelData Load(string file) => LevelJson.Read(File.ReadAllText(Path.Combine(LevelJson.LevelsFolder(), file)));

        [Test]
        public void LevelsFolder_HasLevels()
        {
            Assert.That(LevelFiles(), Is.Not.Empty);
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void LevelFile_IsValidAndIdMatchesFileName(string file)
        {
            var data = Load(file);
            var report = LevelEditing.Check(data);

            Assert.That(report.Errors, Is.Empty);
            Assert.That(data.id, Is.EqualTo(Path.GetFileNameWithoutExtension(file)));
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void LevelFile_IsSolvableWithinMoveLimit(string file)
        {
            var level = LevelConverter.ToLevel(Load(file));

            var result = Solver.Solve(level);

            Assert.That(result.Status, Is.EqualTo(SolveStatus.Solved), $"{file}: çözüm bulunamadı ({result.StatesExplored} durum denendi).");
            if (level.MoveLimit.HasValue)
                Assert.That(result.MinMoves, Is.LessThanOrEqualTo(level.MoveLimit.Value),
                    $"{file}: en kısa çözüm {result.MinMoves} hamle, sınır {level.MoveLimit.Value}.");
        }

        [Test]
        public void Level001_KnownSolution_WinsInNineMoves()
        {
            var board = new Board(LevelConverter.ToLevel(Load("001.json")));
            const int pink = 1, green = 2, yellow = 3, orange = 4;

            Assert.That(board.WouldExit(pink, Direction.Up), Is.False, "Turuncu, pembenin yolunu kapatmalı.");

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
        }
    }
}
