using System.Collections.Generic;
using System.IO;
using Hourglass.Gameplay.Config;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// Gate for the delivered UI art (ai/art/ORDER-01-ui.md): every PNG in Art/UI is in the UiArt asset under its own
    /// unique name, the asset is wired into the config, and the textures can be block-compressed. A file that is
    /// added but not imported would otherwise fall back to the procedural icon without notice.
    /// </summary>
    public sealed class UiArtAssetTests
    {
        private const string Folder = "Assets/_Project/Art/UI";
        private const string ArtPath = Folder + "/UiArt.asset";
        private const string ConfigPath = "Assets/_Project/Configs/GameConfig.asset";

        [Test]
        public void EveryDeliveredFile_IsInTheAsset_Once()
        {
            var art = AssetDatabase.LoadAssetAtPath<UiArt>(ArtPath);
            Assert.That(art, Is.Not.Null, "run Hourglass > Art > Import UI Art");

            var names = new HashSet<string>();
            foreach (string file in Directory.GetFiles(Folder, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                Assert.That(names.Add(name), Is.True, $"{name} is delivered twice");
                Assert.That(art.Find(name), Is.Not.Null, $"{name}.png is in Art/UI but not in UiArt: re-run Import UI Art");
            }

            Assert.That(art.Count, Is.EqualTo(names.Count), "UiArt holds sprites whose files are gone");
        }

        [Test]
        public void Asset_IsAssignedToTheConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var art = AssetDatabase.LoadAssetAtPath<UiArt>(ArtPath);

            Assert.That(config, Is.Not.Null);
            Assert.That(config.UiArt, Is.SameAs(art));
        }

        [Test]
        public void EveryTexture_HasSidesThatAreMultiplesOfFour()
        {
            foreach (string file in Directory.GetFiles(Folder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                Assert.That(width % 4 == 0 && height % 4 == 0, Is.True,
                    $"{Path.GetFileName(file)} is {width}x{height}: block compression needs multiples of 4, or it ships raw");
            }
        }

        [Test]
        public void Backdrop_HasATailColour()
        {
            var art = AssetDatabase.LoadAssetAtPath<UiArt>(ArtPath);
            Assume.That(art != null && art.Find("hub_background") != null);

            Assert.That(art.BackdropTail.a, Is.GreaterThan(0f), "re-run Import UI Art to sample the backdrop's bottom colour");
        }
    }
}
