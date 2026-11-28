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
        private const int UiFrameMaxSize = 1024;

        /// <summary>
        /// 9-slice borders of the painted frames as fractions of the texture (left, bottom, right, top), measured on
        /// the delivered art: the brass caps and rims stay, the wood between them stretches.
        /// </summary>
        private static readonly Dictionary<string, Vector4> FrameBorders = new Dictionary<string, Vector4>
        {
            { "ui_pill", new Vector4(0.12f, 0.06f, 0.12f, 0.06f) },
            { "ui_tab_bar", new Vector4(0.035f, 0.10f, 0.035f, 0.20f) },
            { "ui_tab_active", new Vector4(0.10f, 0.12f, 0.10f, 0.12f) },
            { "ui_tile", new Vector4(0.10f, 0.10f, 0.10f, 0.10f) },
            { "ui_card", new Vector4(0.06f, 0.12f, 0.06f, 0.12f) },
            { "ui_panel", new Vector4(0.10f, 0.08f, 0.10f, 0.08f) },
            { "ui_button_green", new Vector4(0.10f, 0.30f, 0.10f, 0.30f) },
            { "ui_button_blue", new Vector4(0.10f, 0.30f, 0.10f, 0.30f) },
            { "ui_button_red", new Vector4(0.10f, 0.30f, 0.10f, 0.30f) },
            { "ui_button_grey", new Vector4(0.10f, 0.30f, 0.10f, 0.30f) },
            { "ui_bar_track", new Vector4(0.06f, 0.40f, 0.06f, 0.40f) },
            { "ui_bar_fill", new Vector4(0.04f, 0.40f, 0.04f, 0.40f) },
            { "ui_day_tile", new Vector4(0.18f, 0.15f, 0.18f, 0.15f) }
        };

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

            // Files copied in by process_ui_art.py have no importer until the database sees them; without this they
            // would be skipped below without a word.
            AssetDatabase.Refresh();
            var sprites = new List<Sprite>();
            Color tail = Color.clear;
            foreach (string file in Directory.GetFiles(UiFolder, "*.png"))
            {
                string path = file.Replace('\\', '/');
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    Debug.LogWarning($"[ArtTool] {path} has no texture importer; skipped.");
                    continue;
                }

                string id = Path.GetFileNameWithoutExtension(path);
                bool background = id == "hub_background";
                bool isFrame = FrameBorders.TryGetValue(id, out Vector4 border);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.isReadable = false;
                importer.maxTextureSize = background ? UiBackgroundMaxSize : isFrame ? UiFrameMaxSize : UiIconMaxSize;
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
                {
                    // A file that just arrived is not imported yet, and its source size cannot be read before that.
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }

                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; // sliced sprites need a full-rect mesh
                settings.spriteBorder = isFrame
                    ? new Vector4(Mathf.Round(border.x * width), Mathf.Round(border.y * height), Mathf.Round(border.z * width), Mathf.Round(border.w * height))
                    : Vector4.zero;
                importer.SetTextureSettings(settings);
                importer.textureCompression = TextureImporterCompression.Compressed;
                // Plain block compression, no crunch: crunching ~50 textures in one pass ran the editor out of memory
                // (crnlib "out of memory" crash, 2026-11-28). Sides are multiples of 4 (process_ui_art.py).
                importer.crunchedCompression = false;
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
