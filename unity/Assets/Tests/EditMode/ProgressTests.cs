using NUnit.Framework;

namespace LokumJam.Game.Tests.EditMode
{
    public class ProgressTests
    {
        static readonly string[] Ids = { "001", "002", "003", "004" };

        [Test]
        public void FirstLaunch_StartsAtFirstLevel_OnlyFirstUnlocked()
        {
            var progress = new Progress(new MemoryProgressStore());

            Assert.That(progress.ResumeIndex(Ids), Is.EqualTo(0));
            Assert.That(progress.IsUnlocked(Ids, 0), Is.True);
            Assert.That(progress.IsUnlocked(Ids, 1), Is.False);
        }

        [Test]
        public void Winning_UnlocksNext_AndResumesThere()
        {
            var store = new MemoryProgressStore();
            var progress = new Progress(store);
            progress.Started(Ids, 0);
            progress.Won(Ids, 0);

            var reopened = new Progress(store); // oyun kapanıp açıldı
            Assert.That(reopened.ResumeIndex(Ids), Is.EqualTo(1));
            Assert.That(reopened.IsUnlocked(Ids, 1), Is.True);
            Assert.That(reopened.IsUnlocked(Ids, 2), Is.False);
        }

        [Test]
        public void ReplayingEarlierLevel_KeepsFurthestUnlocked()
        {
            var progress = new Progress(new MemoryProgressStore());
            progress.Won(Ids, 0);
            progress.Won(Ids, 1);
            progress.Started(Ids, 0); // geri dönüp 1. bölümü oynuyor

            Assert.That(progress.ResumeIndex(Ids), Is.EqualTo(0));
            Assert.That(progress.IsUnlocked(Ids, 2), Is.True, "geri dönmek kazanılmış ilerlemeyi silmez");
        }

        [Test]
        public void WinningLastLevel_StaysOnLastLevel()
        {
            var progress = new Progress(new MemoryProgressStore());
            progress.Won(Ids, 3);
            Assert.That(progress.ResumeIndex(Ids), Is.EqualTo(3));
        }

        [Test]
        public void SavedLevelNoLongerExists_FallsBackToFirst()
        {
            var store = new MemoryProgressStore();
            new Progress(store).Won(Ids, 2);

            Assert.That(new Progress(store).ResumeIndex(new[] { "001", "005" }), Is.EqualTo(0));
        }

        [Test]
        public void ProgressFollowsIds_WhenLevelsAreInserted()
        {
            var store = new MemoryProgressStore();
            new Progress(store).Won(Ids, 1); // "003"te kaldı

            var withNewLevel = new[] { "001", "001b", "002", "003", "004" };
            Assert.That(new Progress(store).ResumeIndex(withNewLevel), Is.EqualTo(3));
        }

        [Test]
        public void CompletedId_IsFurthestWon_AndNeverGoesBack()
        {
            var progress = new Progress(new MemoryProgressStore());
            Assert.That(progress.CompletedId, Is.EqualTo(""));
            progress.Won(Ids, 2);
            progress.Won(Ids, 0);
            Assert.That(progress.CompletedId, Is.EqualTo("003"));
            progress.Reset();
            Assert.That(progress.CompletedId, Is.EqualTo(""));
        }

        [Test]
        public void Reset_ForgetsEverything()
        {
            var progress = new Progress(new MemoryProgressStore());
            progress.Won(Ids, 2);
            progress.Reset();

            Assert.That(progress.ResumeIndex(Ids), Is.EqualTo(0));
            Assert.That(progress.IsUnlocked(Ids, 1), Is.False);
        }
    }
}
