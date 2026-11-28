using System;
using System.Collections.Generic;
using System.Reflection;
using Hourglass.Gameplay.Config;
using NUnit.Framework;
using UnityEditor;
using IconKind = Hourglass.Gameplay.Visual.IconKind; // UnityEditor has its own IconKind

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// The other direction of <see cref="UiArtAssetTests"/>: every name the code asks for is delivered. A typo in
    /// <see cref="ArtIds"/> or a missing file would otherwise fall back to the procedural shape without notice.
    /// </summary>
    public sealed class ArtIdsTests
    {
        private const string ArtPath = "Assets/_Project/Art/UI/UiArt.asset";

        private static IEnumerable<string> AllIds()
        {
            foreach (FieldInfo field in typeof(ArtIds).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && field.FieldType == typeof(string))
                {
                    yield return (string)field.GetRawConstantValue();
                }
            }
        }

        [Test]
        public void EveryArtId_IsDelivered()
        {
            var art = AssetDatabase.LoadAssetAtPath<UiArt>(ArtPath);
            Assert.That(art, Is.Not.Null, "run Hourglass > Art > Import UI Art");

            var missing = new List<string>();
            foreach (string id in AllIds())
            {
                if (art.Find(id) == null)
                {
                    missing.Add(id);
                }
            }

            Assert.That(missing, Is.Empty, "ArtIds names art that is not in UiArt: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryIconKind_HasAPicture_ExceptLockAndHand()
        {
            var ids = new HashSet<string>(AllIds());
            foreach (IconKind kind in Enum.GetValues(typeof(IconKind)))
            {
                string id = ArtIds.ForIcon(kind);
                if (kind == IconKind.Lock || kind == IconKind.Hand)
                {
                    Assert.That(id, Is.Null, $"{kind} keeps its procedural shape");
                    continue;
                }

                Assert.That(id, Is.Not.Null, $"{kind} has no painted picture");
                Assert.That(ids, Does.Contain(id), $"{kind} maps to '{id}', which is not an ArtIds name");
            }
        }

        [Test]
        public void IsGlyph_TellsGlyphsFromIllustrations()
        {
            Assert.That(ArtIds.IsGlyph(ArtIds.IconPlay), Is.True);
            Assert.That(ArtIds.IsGlyph(ArtIds.IconCheck), Is.True);
            Assert.That(ArtIds.IsGlyph(ArtIds.Coin), Is.False);
            Assert.That(ArtIds.IsGlyph(ArtIds.BoosterUndo), Is.False);
            Assert.That(ArtIds.IsGlyph(null), Is.False);
        }
    }
}
