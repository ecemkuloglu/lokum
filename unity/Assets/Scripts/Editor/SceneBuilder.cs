using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LokumJam.Game.Editor
{
    /// <summary>
    /// Oyun sahnesini koddan oluşturur ve Build Settings'e ekler.
    /// Menü: Lokum Jam → Oyun Sahnesini Oluştur. Komut satırından:
    /// <c>Unity -batchmode -executeMethod LokumJam.Game.Editor.SceneBuilder.Build -quit</c>
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";

        [MenuItem("Lokum Jam/Oyun Sahnesini Oluştur")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = LokumTheme.Eminonu.BackgroundBottom;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var game = new GameObject("Game").AddComponent<GameController>();
            var serialized = new SerializedObject(game);
            serialized.FindProperty("_camera").objectReferenceValue = camera;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Debug.Log($"[LokumJam] Sahne oluşturuldu: {ScenePath}");
        }
    }
}
