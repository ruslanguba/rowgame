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
