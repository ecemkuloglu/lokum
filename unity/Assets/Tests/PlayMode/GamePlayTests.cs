using System.Collections;
using LokumJam.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LokumJam.Game.Tests.PlayMode
{
    public class GamePlayTests
    {
        GameObject _root;
        MemoryProgressStore _store;
        System.Func<IProgressStore> _previousFactory;

        [SetUp]
        public void SetUp()
        {
            // Testler cihazdaki gerçek ilerlemeye dokunmasın.
            _store = new MemoryProgressStore();
            _previousFactory = GameController.ProgressStoreFactory;
            GameController.ProgressStoreFactory = () => _store;
        }

        [TearDown]
        public void TearDown()
        {
            GameController.ProgressStoreFactory = _previousFactory;
            if (_root != null) Object.Destroy(_root);
        }

        /// <summary>
        /// Testler oyundaki bölüm dosyalarına değil bu sabit bölüme dayanır; bölümler yeniden tasarlanınca bozulmasınlar.
        /// </summary>
        const string ClassicJson = @"{
    ""version"": 1,
    ""id"": ""classic"",
    ""name"": ""Klasik"",
    ""width"": 6,
    ""height"": 6,
    ""moveLimit"": 0,
    ""walls"": [
        { ""x"": 1, ""y"": 5 }
    ],
    ""blocks"": [
        { ""id"": 1, ""color"": ""pink"", ""x"": 0, ""y"": 2, ""shape"": [""XX"", ""XX""] },
        { ""id"": 2, ""color"": ""green"", ""x"": 3, ""y"": 0, ""shape"": [""X"", ""X""] },
        { ""id"": 3, ""color"": ""yellow"", ""x"": 2, ""y"": 4, ""shape"": [""XXX""] },
        { ""id"": 4, ""color"": ""orange"", ""x"": 1, ""y"": 0, ""shape"": [""X""] }
    ],
    ""gates"": [
        { ""side"": ""top"", ""start"": 0, ""length"": 2, ""color"": ""pink"" },
        { ""side"": ""right"", ""start"": 2, ""length"": 2, ""color"": ""green"" },
        { ""side"": ""bottom"", ""start"": 3, ""length"": 3, ""color"": ""yellow"" },
        { ""side"": ""left"", ""start"": 4, ""length"": 1, ""color"": ""orange"" }
    ]
}
";

        /// <summary>Oyunu kurar, Start() ilk bölümü yükledikten sonra sabit test bölümüne geçer.</summary>
        IEnumerator SpawnWithClassicLevel(System.Action<GameController> ready)
        {
            var game = Spawn();
            yield return null;
            game.LoadJson(ClassicJson);
            yield return null; // ilk bölümün blokları yok edilsin (Destroy kare sonunda çalışır)
            Assert.That(game.IsHomeVisible, Is.False, "bölüm yüklemek ana sayfayı kapatır");
            ready(game);
        }

        GameController Spawn()
        {
            var cameraGo = new GameObject("Test Camera") { tag = "MainCamera" };
            cameraGo.AddComponent<Camera>();
            _root = new GameObject("Game");
            cameraGo.transform.SetParent(_root.transform);
            return _root.AddComponent<GameController>();
        }

        [UnityTest]
        public IEnumerator ClassicLevel_PlayedThroughController_IsWonAndAllBlocksDisappear()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);

            Assert.That(game.Board, Is.Not.Null);
            Assert.That(Object.FindObjectsByType<BlockView>(), Has.Length.EqualTo(4));
            Assert.That(game.Hud.IsResultVisible, Is.False);

            const int pink = 1, green = 2, yellow = 3, orange = 4;
            var solution = new[]
            {
                new Move(orange, Direction.Right, 1),
                new Move(pink, Direction.Up, 2),
                new Move(orange, Direction.Left, 1),
                new Move(orange, Direction.Down, 4),
                new Move(orange, Direction.Left, 1),
                new Move(green, Direction.Down, 2),
                new Move(green, Direction.Right, 2),
                new Move(yellow, Direction.Right, 1),
                new Move(yellow, Direction.Down, 1),
            };

            foreach (var move in solution)
            {
                Assert.That(game.ApplyMove(move), Is.Not.EqualTo(MoveOutcome.Invalid), move.ToString());
                while (game.IsAnimating) yield return null;
                yield return new WaitForSeconds(0.3f); // çıkış animasyonu bitsin
            }

            Assert.That(game.Board.Status, Is.EqualTo(GameStatus.Won));
            yield return WaitUntil(() => Object.FindObjectsByType<BlockView>().Length == 0, 2f);
            Assert.That(Object.FindObjectsByType<BlockView>(), Is.Empty);

            // Kazanınca sonuç kartı açılır.
            yield return WaitUntil(() => game.Hud.IsResultVisible, 3f);
            Assert.That(game.Hud.IsResultVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator Restart_HidesResultCard()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);

            game.Hud.ShowResult(true, 3, false);
            game.Restart();
            yield return null;

            Assert.That(game.Hud.IsResultVisible, Is.False);
            Assert.That(game.Board.MovesUsed, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator MoveLimitReached_ShowsLoseCard_AndRetryRestarts()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);
            // Klasik bölüm, 1 hamle sınırıyla: ilk hamleden sonra kaybedilir.
            game.LoadJson(ClassicJson.Replace("\"moveLimit\": 0", "\"moveLimit\": 1"));
            yield return null;

            Assert.That(game.ApplyMove(new Move(4, Direction.Right, 1)), Is.EqualTo(MoveOutcome.Moved));
            Assert.That(game.Board.Status, Is.EqualTo(GameStatus.Lost));
            yield return WaitUntil(() => game.Hud.IsResultVisible, 3f);
            Assert.That(game.Hud.IsResultVisible, Is.True);

            game.Restart();
            yield return null;
            Assert.That(game.Board.Status, Is.EqualTo(GameStatus.Playing));
            Assert.That(game.Hud.IsResultVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator Game_ResumesFromSavedLevel_AndWinningSavesNext()
        {
            var ids = LevelLibrary.LoadAssets().ConvertAll(a => a.name);
            Assume.That(ids.Count, Is.GreaterThanOrEqualTo(3));
            new Progress(_store).Won(ids, 0); // 1. bölüm daha önce kazanılmış

            var game = Spawn();
            yield return null;

            Assert.That(game.Progress.ResumeIndex(ids), Is.EqualTo(1));
            Assert.That(game.HasNextLevel, Is.True);
            // 2. bölümden açıldı: ilk bölümün bloklarıyla değil, 2. bölümünkilerle.
            var second = LevelLibrary.ToLevel(LevelLibrary.LoadAssets()[1].text);
            Assert.That(game.Board.Level.Blocks.Count, Is.EqualTo(second.Blocks.Count));

            // Kazanınca kaldığı yer 3. bölüm olur.
            game.Progress.Won(ids, 1);
            Assert.That(new Progress(_store).ResumeIndex(ids), Is.EqualTo(2));
        }

        // --- Ana sayfa akışı ---

        [UnityTest]
        public IEnumerator Start_ShowsHome_WithResumeLevel()
        {
            var ids = LevelLibrary.LoadAssets().ConvertAll(a => a.name);
            new Progress(_store).Won(ids, 0);

            var game = Spawn();
            yield return null;

            Assert.That(game.IsHomeVisible, Is.True);
            Assert.That(game.Home.PlayText, Does.Contain("Bölüm 2"));
            Assert.That(game.Board.Level.Blocks.Count, Is.EqualTo(LevelLibrary.ToLevel(LevelLibrary.LoadAssets()[1].text).Blocks.Count));
        }

        [UnityTest]
        public IEnumerator PlayFromHome_HidesHome_AndInputWorks()
        {
            var game = Spawn();
            yield return null;
            Assert.That(game.AcceptsInput, Is.False, "ana sayfa açıkken tahta dokunuşa kapalı");

            game.PlayFromHome();
            yield return null;

            Assert.That(game.IsHomeVisible, Is.False);
            Assert.That(game.AcceptsInput, Is.True);
            Assert.That(game.Board.GetLegalMoves(), Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator ShowHome_ThenPlay_RestartsSameLevel()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);
            game.ApplyMove(new Move(4, Direction.Right, 1));
            yield return new WaitForSeconds(0.3f);

            game.ShowHome();
            Assert.That(game.IsHomeVisible, Is.True);
            Assert.That(game.AcceptsInput, Is.False);
            game.PlayFromHome();
            yield return null;

            Assert.That(game.Board.MovesUsed, Is.EqualTo(0));
            Assert.That(game.Board.PositionOf(4), Is.EqualTo(new Cell(1, 0)), "aynı bölüm, baştan");
        }

        [UnityTest]
        public IEnumerator ResultCard_SecondaryButtonGoesHome()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);
            game.LoadJson(ClassicJson.Replace("\"moveLimit\": 0", "\"moveLimit\": 1"));
            yield return null;
            game.ApplyMove(new Move(4, Direction.Right, 1)); // kaybeder
            yield return WaitUntil(() => game.Hud.IsResultVisible, 3f);

            Assert.That(game.Hud.SecondaryLabel, Is.EqualTo("Ana sayfa"));
            game.Hud.SecondaryButton.onClick.Invoke();
            Assert.That(game.IsHomeVisible, Is.True);
            Assert.That(game.Hud.IsResultVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator HudHomeButton_ShowsHome()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);

            game.Hud.HomeButton.onClick.Invoke();
            Assert.That(game.IsHomeVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator Game_AddsAudioListenerWhenSceneHasNone()
        {
            yield return null; // önceki testlerin nesneleri yok edilsin
            Assert.That(Object.FindObjectsByType<AudioListener>(), Is.Empty, "Test kamerasında dinleyici olmamalı.");
            Spawn();
            yield return null;

            Assert.That(Object.FindObjectsByType<AudioListener>(), Has.Length.EqualTo(1));
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float timeout)
        {
            for (float t = 0f; t < timeout && !condition(); t += Time.deltaTime)
                yield return null;
        }

        [UnityTest]
        public IEnumerator BlockView_EndsAtBoardPositionAfterMove()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);

            game.ApplyMove(new Move(4, Direction.Right, 1)); // turuncu (1,0) → (2,0)
            yield return new WaitForSeconds(0.3f);

            var view = System.Linq.Enumerable.First(Object.FindObjectsByType<BlockView>(), v => v.BlockId == 4);
            // 6x6 tahtada (2,0) hücresinin merkezi: x = 2 - 2.5, y = 2.5
            Assert.That(view.transform.localPosition.x, Is.EqualTo(-0.5f).Within(0.001f));
            Assert.That(view.transform.localPosition.y, Is.EqualTo(2.5f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator Restart_RestoresInitialState()
        {
            GameController game = null;
            yield return SpawnWithClassicLevel(g => game = g);

            game.ApplyMove(new Move(4, Direction.Right, 1));
            yield return new WaitForSeconds(0.3f);
            game.Restart();
            yield return null;

            Assert.That(game.Board.MovesUsed, Is.EqualTo(0));
            Assert.That(game.Board.PositionOf(4), Is.EqualTo(new Cell(1, 0)));
            Assert.That(Object.FindObjectsByType<BlockView>(), Has.Length.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator FirstLevel_HasNextLevelOnlyIfMoreFilesExist()
        {
            var game = Spawn();
            yield return null;

            Assert.That(game.HasNextLevel, Is.EqualTo(LevelLibrary.LoadAssets().Count > 1));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator EditorTestLevel_IsLoadedInsteadOfFirstLevel_AndConsumedOnce()
        {
            // Bölüm editörünün "Oyna" düğmesinin yaptığı gibi test bölümünü bırak.
            var data = new LokumJam.Core.Data.LevelData { id = "test", width = 3, height = 1 };
            data.blocks.Add(new LokumJam.Core.Data.BlockData { id = 7, color = "purple", x = 0, y = 0, shape = { "X" } });
            data.gates.Add(new LokumJam.Core.Data.GateData { side = "right", start = 0, length = 1, color = "purple" });
            UnityEditor.SessionState.SetString(GameController.TestLevelKey, LevelLibrary.ToJson(data));

            var game = Spawn();
            yield return null;

            Assert.That(game.Board.Width, Is.EqualTo(3));
            Assert.That(game.Board.Contains(7), Is.True);
            Assert.That(game.IsHomeVisible, Is.False, "editörün test bölümü ana sayfayı atlar");
            Assert.That(game.HasNextLevel, Is.False, "Test bölümünden sonraki bölüme geçilmemeli.");
            Assert.That(UnityEditor.SessionState.GetString(GameController.TestLevelKey, ""), Is.Empty);

            Assert.That(game.ApplyMove(new Move(7, Direction.Right, 2)), Is.EqualTo(MoveOutcome.Exited));
            Assert.That(game.Board.Status, Is.EqualTo(GameStatus.Won));
        }
#endif
    }
}
