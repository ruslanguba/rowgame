using Hourglass.Gameplay.Config;
using NUnit.Framework;
using UnityEngine;

namespace Hourglass.Tests.Gameplay
{
    public sealed class UiArtTests
    {
        private UiArt _art;
        private Texture2D _texture;

        [SetUp]
        public void SetUp()
        {
            _texture = new Texture2D(4, 4);
            _art = ScriptableObject.CreateInstance<UiArt>();
            _art.EditorAssign(new[] { Make("coin"), null, Make("heart") }, Color.red);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_art);
            Object.DestroyImmediate(_texture);
        }

        [Test]
        public void Find_ReturnsTheSpriteByName_AndSkipsEmptySlots()
        {
            Assert.That(_art.Find("coin"), Is.Not.Null);
            Assert.That(_art.Find("coin").name, Is.EqualTo("coin"));
            Assert.That(_art.Find("heart"), Is.Not.Null);
        }

        [Test]
        public void Find_UnknownOrNullName_ReturnsNull()
        {
            Assert.That(_art.Find("star"), Is.Null);
            Assert.That(_art.Find(null), Is.Null);
        }

        [Test]
        public void EditorAssign_ReplacesTheLookup()
        {
            Assert.That(_art.Find("coin"), Is.Not.Null);

            _art.EditorAssign(new[] { Make("star") }, Color.clear);

            Assert.That(_art.Find("coin"), Is.Null, "the old lookup must not survive a re-assign");
            Assert.That(_art.Find("star"), Is.Not.Null);
            Assert.That(_art.BackdropTail, Is.EqualTo(Color.clear));
        }

        private Sprite Make(string name)
        {
            Sprite sprite = Sprite.Create(_texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            sprite.name = name;
            return sprite;
        }
    }
}
