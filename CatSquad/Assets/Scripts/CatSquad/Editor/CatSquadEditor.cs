using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatSquad.EditorTools
{
    /// <summary>Все PNG из Resources/Art импортируются как спрайты.</summary>
    public class CatSquadArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.wrapMode = assetPath.Contains("/Art/bg_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.SetTextureSettings(s);
        }
    }

    public static class CatSquadSetup
    {
        const string ScenePath = "Assets/Scenes/CatSquad.unity";

        /// <summary>Создаёт сцену и добавляет её в Build Settings. Вызывается и из батч-режима.</summary>
        [MenuItem("Cat Squad/Создать сцену игры")]
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            var c = cam.AddComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = 6;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.AddComponent<AudioListener>();
            new GameObject("Game").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[CatSquad] Scene created: " + ScenePath);
        }

        [MenuItem("Cat Squad/Собрать Windows-билд")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/CatSquad.exe",
                target = BuildTarget.StandaloneWindows64,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[CatSquad] Build result: " + report.summary.result + ", errors: " + report.summary.totalErrors);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Cat Squad/Собрать WebGL (для браузера / itch.io)")]
        public static void BuildWebGL()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // чтобы работало на любом хостинге
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "BuildWebGL",
                target = BuildTarget.WebGL,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[CatSquad] WebGL build result: " + report.summary.result + ", errors: " + report.summary.totalErrors);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Cat Squad/Сбросить сохранение")]
        public static void WipeSave()
        {
            SaveData.Wipe();
            Debug.Log("[CatSquad] Save wiped");
        }
    }
}
