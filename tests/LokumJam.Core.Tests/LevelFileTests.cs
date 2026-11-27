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

        [TestCaseSource(nameof(LevelFiles))]
        public void LevelFile_HasNoUselessWalls(string file)
        {
            var analysis = LevelAnalyzer.Analyze(LevelConverter.ToLevel(Load(file)));

            Assert.That(analysis.UselessWalls, Is.Empty, $"{file}: bu duvarlar en kısa çözümü değiştirmiyor.");
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void LevelFile_LocksMatter(string file)
        {
            var analysis = LevelAnalyzer.Analyze(LevelConverter.ToLevel(Load(file)));

            if (analysis.LockCost >= 0)
                Assert.That(analysis.LocksMatter, Is.True, $"{file}: kilit ne çözümü uzatıyor ne de bir çıkışı engelliyor; süs olarak kalmış.");
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void LevelFile_SimitTunnelsMatter(string file)
        {
            var analysis = LevelAnalyzer.Analyze(LevelConverter.ToLevel(Load(file)));

            if (analysis.TunnelGain >= 0)
                Assert.That(analysis.TunnelGain, Is.GreaterThan(0), $"{file}: simitin içinden geçmek hiçbir şey kazandırmıyor; simit sıradan bir blok gibi kalmış.");
        }

        /// <summary>Galata (21–30): her bölümde simit var, hamle sınırı başlıyor (cömert), zorluk geriye düşmüyor, 30. bölüm zirve.</summary>
        [Test]
        public void Galata_FollowsDifficultyCurve()
        {
            var levels = Enumerable.Range(21, 10).Select(n => $"{n:D3}.json").Where(f => File.Exists(Path.Combine(LevelJson.LevelsFolder(), f))).ToList();
            Assume.That(levels, Has.Count.EqualTo(10), "Galata'nın 10 bölümü henüz tamamlanmadı.");

            var data = levels.Select(Load).ToList();
            var moves = data.Select(d => Solver.Solve(LevelConverter.ToLevel(d)).MinMoves).ToList();
            TestContext.WriteLine("En kısa çözümler: " + string.Join(", ", moves) + " | sınırlar: " + string.Join(", ", data.Select(d => d.moveLimit)));

            Assert.That(data.All(d => d.blocks.Any(b => b.kind == "simit")), Is.True, "Her Galata bölümünde simit var.");
            Assert.That(data.Select(d => d.moveLimit), Has.All.GreaterThan(0), "21. bölümden itibaren hamle sınırı var.");
            for (int i = 0; i < data.Count; i++)
                Assert.That(data[i].moveLimit, Is.GreaterThanOrEqualTo(moves[i] + 2), $"{levels[i]}: sınır en az 2 hamle tampon bırakmalı.");
            Assert.That(moves, Is.Ordered, "Zorluk semt içinde geriye düşmemeli.");
            Assert.That(moves[9], Is.GreaterThan(moves[8]), "30. bölüm semtin zirvesi.");
        }

        /// <summary>Kapalıçarşı (11–20): her bölümde kilit ve anahtar var, zorluk geriye düşmüyor, 20. bölüm zirve.</summary>
        [Test]
        public void Kapalicarsi_FollowsDifficultyCurve()
        {
            var levels = Enumerable.Range(11, 10).Select(n => $"{n:D3}.json").Where(f => File.Exists(Path.Combine(LevelJson.LevelsFolder(), f))).ToList();
            Assume.That(levels, Has.Count.EqualTo(10), "Kapalıçarşı'nın 10 bölümü henüz tamamlanmadı.");

            var data = levels.Select(Load).ToList();
            var moves = data.Select(d => Solver.Solve(LevelConverter.ToLevel(d)).MinMoves).ToList();
            TestContext.WriteLine("En kısa çözümler: " + string.Join(", ", moves));

            Assert.That(data.Select(d => d.moveLimit), Has.All.EqualTo(0), "İlk 20 bölümde hamle sınırı olmamalı.");
            Assert.That(data.All(d => d.blocks.Any(b => b.key) && d.gates.Any(g => g.locked)), Is.True, "Her Kapalıçarşı bölümü kilit/anahtar kullanır.");
            Assert.That(moves, Is.Ordered, "Zorluk semt içinde geriye düşmemeli.");
            Assert.That(moves[9], Is.GreaterThan(moves[8]), "20. bölüm semtin zirvesi.");
        }

        /// <summary>Tasarım dokümanı §6–7: ilk 20 bölümde hamle sınırı yok; semtin 10. bölümü zirve; duvarlar semtin sonlarında.</summary>
        [Test]
        public void Eminonu_FollowsDifficultyCurve()
        {
            var levels = Enumerable.Range(1, 10).Select(n => $"{n:D3}.json").Where(f => File.Exists(Path.Combine(LevelJson.LevelsFolder(), f))).ToList();
            Assume.That(levels, Has.Count.EqualTo(10), "Eminönü'nün 10 bölümü henüz tamamlanmadı.");

            var data = levels.Select(Load).ToList();
            var moves = data.Select(d => Solver.Solve(LevelConverter.ToLevel(d)).MinMoves).ToList();
            TestContext.WriteLine("En kısa çözümler: " + string.Join(", ", moves));

            Assert.That(data.Select(d => d.moveLimit), Has.All.EqualTo(0), "İlk 20 bölümde hamle sınırı olmamalı.");
            Assert.That(moves[0], Is.EqualTo(1), "İlk bölüm tek hamlede biter: sürükle ve çıkar.");
            Assert.That(moves, Is.Ordered, "Eminönü bir öğretici semt; zorluk geriye düşmemeli.");
            Assert.That(moves[9], Is.GreaterThan(moves[8]), "10. bölüm semtin zirvesi.");
            Assert.That(data.Take(6).Select(d => d.walls.Count), Has.All.EqualTo(0), "Duvarlar semtin sonlarında tanıtılır.");
        }

        [Test]
        public void ClassicLevel_KnownSolution_WinsInNineMoves()
        {
            var board = new Board(LevelConverter.ToLevel(LevelJson.Read(TestLevels.ClassicJson)));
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
