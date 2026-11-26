using System.IO;
using Hourglass.Bootstrap;
using Hourglass.Gameplay.Board;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Input;
using Hourglass.Services.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hourglass.EditorTools
{
    /// <summary>
    /// One-click project setup, re-runnable: config assets, fonts, particle material and the Main scene are
    /// created through editor APIs, so no scene or asset file is ever edited by hand.
    /// </summary>
    public static class SetupTool
    {
        public const string ConfigPath = "Assets/_Project/Configs/GameConfig.asset";
        public const string MaterialPath = "Assets/_Project/Materials/Particles.mat";
        public const string SandMaterialPath = "Assets/_Project/Materials/SandContent.mat";
        public const string StreamMaterialPath = "Assets/_Project/Materials/SandStream.mat";
        public const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string FontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string TmpPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        private static readonly Color CameraBackground = new Color(0.20f, 0.17f, 0.36f);

        [MenuItem("Hourglass/Setup/1 Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<Font>(FontPath) != null)
            {
                Debug.Log("[SetupTool] TMP Essentials already present.");
                return;
            }

            string full = Path.GetFullPath(TmpPackage);
            if (!File.Exists(full))
            {
                Debug.LogError($"[SetupTool] TMP Essentials package not found at {full}.");
                return;
            }

            AssetDatabase.ImportPackage(full, false);
            Debug.Log("[SetupTool] TMP Essentials import started.");
        }

        [MenuItem("Hourglass/Setup/2 Create Config Assets")]
        public static void CreateConfigAssets()
        {
            EnsureFolder("Assets/_Project/Configs");
            EnsureFolder("Assets/_Project/Materials");
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default")) { name = "Particles" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            var sandMaterial = AssetDatabase.LoadAssetAtPath<Material>(SandMaterialPath);
            if (sandMaterial == null)
            {
                sandMaterial = new Material(Shader.Find("Hourglass/SandContent")) { name = "SandContent" };
                AssetDatabase.CreateAsset(sandMaterial, SandMaterialPath);
            }

            config.EditorAssignSandMaterial(sandMaterial);
            var streamMaterial = AssetDatabase.LoadAssetAtPath<Material>(StreamMaterialPath);
            if (streamMaterial == null)
            {
                streamMaterial = new Material(Shader.Find("Hourglass/SandStream")) { name = "SandStream" };
                AssetDatabase.CreateAsset(streamMaterial, StreamMaterialPath);
            }

            config.EditorAssignStreamMaterial(streamMaterial);
            config.EditorAssignSounds(CreateSoundBank());
            LevelCatalog catalog = LevelTools.LoadOrCreateCatalog();
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                Debug.LogWarning("[SetupTool] LiberationSans.ttf missing; run step 1 first.");
            }

            config.EditorAssign(catalog, font, material);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[SetupTool] Config assets ready.");
        }

        private const string SoundBankPath = "Assets/_Project/Audio/SoundBank.asset";

        /// <summary>Authored clips (CREDITS.md) and their volumes; sounds not listed stay procedural.</summary>
        private static SoundBank CreateSoundBank()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundBankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, SoundBankPath);
            }

            bank.EditorAssign(new[]
            {
                new SoundBank.Entry(SoundId.LidOpen, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/lid_open.wav"), 0.9f),
                new SoundBank.Entry(SoundId.LidClose, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/lid_close.wav"), 0.35f),
                new SoundBank.Entry(SoundId.Land, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/sand_land.wav"), 0.8f)
            });
            EditorUtility.SetDirty(bank);
            return bank;
        }

        [MenuItem("Hourglass/Setup/3 Build Main Scene")]
        public static void BuildMainScene()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogError("[SetupTool] GameConfig missing; run step 2 first.");
                return;
            }

            EnsureFolder("Assets/_Project/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Reload after NewScene: creating a scene unloads unused assets, which invalidates the earlier handle.
            config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CameraBackground;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.AddComponent<AudioListener>();

            var board = new GameObject("Board").AddComponent<BoardView>();
            var input = new GameObject("PointerInput").AddComponent<PointerInput>();
            var scope = new GameObject("GameScope").AddComponent<GameCompositionRoot>();
            var so = new SerializedObject(scope);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_camera").objectReferenceValue = camera;
            so.FindProperty("_board").objectReferenceValue = board;
            so.FindProperty("_input").objectReferenceValue = input;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[SetupTool] Main scene built and set as the only build scene.");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
