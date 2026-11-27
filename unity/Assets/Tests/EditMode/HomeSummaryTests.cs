using System.Linq;
using NUnit.Framework;

namespace LokumJam.Game.Tests.EditMode
{
    public class HomeSummaryTests
    {
        static readonly string[] Ids = Enumerable.Range(1, 20).Select(n => n.ToString("D3")).ToArray();
        static readonly string[] Names = Enumerable.Range(1, 10).Select(n => $"Eminönü {n}")
            .Concat(Enumerable.Range(1, 10).Select(n => $"Kapalıçarşı {n}")).ToArray();

        static Progress WonUpTo(int lastWonIndex)
        {
            var progress = new Progress(new MemoryProgressStore());
            for (int i = 0; i <= lastWonIndex; i++) progress.Won(Ids, i);
            return progress;
        }

        [Test]
        public void FirstLaunch()
        {
            var s = HomeSummary.From(Ids, Names, new Progress(new MemoryProgressStore()));
            Assert.That(s.District, Is.EqualTo("Eminönü"));
            Assert.That(s.LevelIndex, Is.EqualTo(0));
            Assert.That(s.LevelInDistrict, Is.EqualTo(1));
            Assert.That(s.DecorCount, Is.EqualTo(0));
            Assert.That(s.DecorTotal, Is.EqualTo(10));
        }

        [Test]
        public void MidDistrict()
        {
            var s = HomeSummary.From(Ids, Names, WonUpTo(2));
            Assert.That(s.LevelIndex, Is.EqualTo(3));
            Assert.That(s.LevelInDistrict, Is.EqualTo(4));
            Assert.That(s.DecorCount, Is.EqualTo(3));
        }

        [Test]
        public void DistrictFinished_ShowsNextDistrictWithEmptyShop()
        {
            var s = HomeSummary.From(Ids, Names, WonUpTo(9));
            Assert.That(s.District, Is.EqualTo("Kapalıçarşı"));
            Assert.That(s.LevelInDistrict, Is.EqualTo(1));
            Assert.That(s.DecorCount, Is.EqualTo(0));
            Assert.That(s.DecorTotal, Is.EqualTo(10));
        }

        [Test]
        public void ReplayingEarlier_KeepsDecor()
        {
            var progress = WonUpTo(4);
            progress.Started(Ids, 1);
            var s = HomeSummary.From(Ids, Names, progress);
            Assert.That(s.LevelIndex, Is.EqualTo(1));
            Assert.That(s.DecorCount, Is.EqualTo(5));
        }

        [Test]
        public void LastLevelWon_ShowsFullShop()
        {
            var s = HomeSummary.From(Ids, Names, WonUpTo(19));
            Assert.That(s.LevelIndex, Is.EqualTo(19));
            Assert.That(s.District, Is.EqualTo("Kapalıçarşı"));
            Assert.That(s.DecorCount, Is.EqualTo(10));
        }
    }
}
