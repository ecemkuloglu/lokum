using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LokumJam.Game.Editor
{
    /// <summary>
    /// Her bölümün oyun içi görüntüsünü PNG olarak kaydeder (görsel kontrol ve mağaza görselleri için).
    /// Menü: Lokum Jam → Ekran Görüntülerini Al. Komut satırından:
    /// <c>Unity -batchmode -projectPath unity -executeMethod LokumJam.Game.Editor.Screenshots.CaptureAll -quit</c>
    /// Ortam değişkenleri: LOKUM_SHOTS (klasör, varsayılan ../build/screenshots), LOKUM_SHOT_WIDTH (varsayılan 1080).
    /// </summary>
    public static class Screenshots
    {
        [MenuItem("Lokum Jam/Ekran Görüntülerini Al")]
        public static void CaptureAll()
        {
            string folder = Environment.GetEnvironmentVariable("LOKUM_SHOTS");
            if (string.IsNullOrEmpty(folder)) folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "build", "screenshots"));
            int width = int.TryParse(Environment.GetEnvironmentVariable("LOKUM_SHOT_WIDTH"), out int w) ? w : 1080;
            int height = width * 16 / 9;
            Directory.CreateDirectory(folder);

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                var texture = new RenderTexture(width, height, 24) { antiAliasing = 4 };
                camera.targetTexture = texture;
                // Ekran görüntüleri cihazdaki gerçek ilerlemeye dokunmasın.
                var store = new MemoryProgressStore();
                var previousFactory = GameController.ProgressStoreFactory;
                GameController.ProgressStoreFactory = () => store;
                var game = new GameObject("Game").AddComponent<GameController>();
                game.Initialize(camera);
                GameController.ProgressStoreFactory = previousFactory;

                var levels = LevelLibrary.LoadAssets();
                foreach (var asset in levels)
                {
                    game.LoadJson(asset.text);
                    game.FitCamera();
                    Save(camera, texture, Path.Combine(folder, $"{asset.name}.png"));
                }

                // Bölüm sonu kartı: ilk bölümün çözülmüş hâli.
                if (levels.Count > 0)
                {
                    game.LoadJson(levels[0].text);
                    game.FitCamera();
                    game.Hud.ShowResult(true, 1, levels.Count > 1);
                    Save(camera, texture, Path.Combine(folder, "result.png"));
                }
                // Ana sayfa: hiç oynanmamış, sonra Kapalıçarşı 4'te (3 bölüm kazanılmış).
                if (game.LoadLibrary())
                {
                    game.ShowHome();
                    Save(camera, texture, Path.Combine(folder, "home.png"));
                    var ids = levels.ConvertAll(a => a.name);
                    for (int i = 0; i < Math.Min(13, ids.Count); i++) game.Progress.Won(ids, i);
                    game.ShowHome();
                    Save(camera, texture, Path.Combine(folder, "home-progress.png"));
                }
                Debug.Log($"[LokumJam] {levels.Count} ekran görüntüsü: {folder}");
            }
            finally
            {
                if (!Application.isBatchMode && !string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
            }
        }

        static void Save(Camera camera, RenderTexture target, string path)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
