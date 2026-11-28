using System.Collections.Generic;
using System.IO;
using Hourglass.Gameplay.Config;
using UnityEditor;
using UnityEngine;

namespace Hourglass.EditorTools
{
    /// <summary>
    /// Imports the Blender hourglass renders (tools/blender/render_hourglass.py) as sprites and switches the
    /// game between rendered and procedural art. Re-runnable; assets are only touched through editor APIs.
    /// </summary>
    public static class ArtTool
    {
        private const string Folder = "Assets/_Project/Art/Hourglass";
        private const string ArtPath = Folder + "/HourglassArt.asset";
        private const float PixelsPerUnit = 200f;
        private const string UiFolder = "Assets/_Project/Art/UI";
        private const string UiArtPath = UiFolder + "/UiArt.asset";
        private const int UiIconMaxSize = 256;   // icons show at 150 canvas px at most on a 1080-wide canvas
        private const int UiBackgroundMaxSize = 2048;

        /// <summary>
        /// Imports every PNG in Art/UI as a UI sprite (no mipmaps, clamp, size-capped), collects them into the UiArt
        /// asset and assigns it to the config. Re-run after adding or replacing files (tools/art/process_ui_art.py).
        /// </summary>
        [MenuItem("Hourglass/Art/Import UI Art")]
        public static void ImportUiArt()
        {
            if (!Directory.Exists(UiFolder))
            {
                Debug.LogError($"[ArtTool] {UiFolder} is missing; run tools/art/process_ui_art.py first.");
                return;
            }

            var sprites = new List<Sprite>();
            Color tail = Color.clear;
            foreach (string file in Directory.GetFiles(UiFolder, "*.png"))
            {
                string path = file.Replace('\\', '/');
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    continue;
                }

                bool background = Path.GetFileNameWithoutExtension(path) == "hub_background";
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.isReadable = false;
                importer.maxTextureSize = background ? UiBackgroundMaxSize : UiIconMaxSize;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.crunchedCompression = true; // smaller WebGL download; sides are multiples of 4 (process_ui_art.py)
                importer.compressionQuality = 60;
                importer.SaveAndReimport();
                if (background)
                {
                    tail = BottomRowsColor(path);
                }

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }

            var art = AssetDatabase.LoadAssetAtPath<UiArt>(UiArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<UiArt>();
                AssetDatabase.CreateAsset(art, UiArtPath);
            }

            art.EditorAssign(sprites, tail);
            EditorUtility.SetDirty(art);
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(SetupTool.ConfigPath);
            if (config != null)
            {
                config.EditorAssignUiArt(art);
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtTool] UI art: {sprites.Count} sprites imported and assigned.");
        }

        /// <summary>Average colour of the bottom eight rows of a PNG, read from the file (the import is not readable).</summary>
        private static Color BottomRowsColor(string path)
        {
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                Object.DestroyImmediate(texture);
                return Color.clear;
            }

            Color sum = Color.clear;
            int rows = Mathf.Min(8, texture.height);
            Color[] pixels = texture.GetPixels(0, 0, texture.width, rows); // row 0 is the bottom
            foreach (Color pixel in pixels)
            {
                sum += pixel;
            }

            Object.DestroyImmediate(texture);
            Color average = sum / pixels.Length;
            average.a = 1f;
            return average;
        }

        [MenuItem("Hourglass/Art/Use Procedural UI Icons")]
        public static void UseProceduralUi()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(SetupTool.ConfigPath);
            if (config != null)
            {
                config.EditorAssignUiArt(null);
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }

            Debug.Log("[ArtTool] Procedural UI icons are on.");
        }

        [MenuItem("Hourglass/Art/Use Rendered Hourglass")]
        public static void UseRendered()
        {
            Sprite glass = ImportSprite("hourglass_glass.png");
            Sprite posts = ImportSprite("hourglass_posts.png");
            Sprite cap = ImportSprite("hourglass_cap.png");
            Sprite collar = ImportSprite("hourglass_collar.png");
            Sprite lid = ImportSprite("hourglass_lid.png");
            // The shelf's contact line is at 65 % of its height; its rounded ends (30 px) are 9-slice borders.
            Sprite shelf = ImportSprite("shelf.png", new Vector2(0.5f, 0.65f), new Vector4(30f, 0f, 30f, 0f));
            if (glass == null || cap == null)
            {
                Debug.LogError($"[ArtTool] Renders missing in {Folder}; run tools/blender/render_hourglass.py first.");
                return;
            }

            var art = AssetDatabase.LoadAssetAtPath<HourglassArt>(ArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<HourglassArt>();
                AssetDatabase.CreateAsset(art, ArtPath);
            }

            art.EditorAssign(glass, posts, cap, collar, lid, shelf);
            EditorUtility.SetDirty(art);
            AssignToConfig(art);
            Debug.Log("[ArtTool] Rendered hourglass art is on.");
        }

        [MenuItem("Hourglass/Art/Use Procedural Hourglass")]
        public static void UseProcedural()
        {
            AssignToConfig(null);
            Debug.Log("[ArtTool] Procedural hourglass art is on.");
        }

        private static void AssignToConfig(HourglassArt art)
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(SetupTool.ConfigPath);
            if (config == null)
            {
                Debug.LogError("[ArtTool] GameConfig missing; run Hourglass > Setup > 2 Create Config Assets.");
                return;
            }

            config.EditorAssignArt(art);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private static Sprite ImportSprite(string fileName, Vector2? pivot = null, Vector4 border = default)
        {
            string path = Folder + "/" + fileName;
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.isReadable = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)(pivot.HasValue ? SpriteAlignment.Custom : SpriteAlignment.Center);
            settings.spritePivot = pivot ?? new Vector2(0.5f, 0.5f);
            settings.spriteBorder = border;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
