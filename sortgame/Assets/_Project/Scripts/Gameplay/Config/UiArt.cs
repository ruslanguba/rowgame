using System.Collections.Generic;
using UnityEngine;

namespace Hourglass.Gameplay.Config
{
    /// <summary>
    /// Generated UI illustrations (ai/art/ORDER-01-ui.md), looked up by file name. Optional: any name that is
    /// missing falls back to the procedural icon, so the UI renders with none, some or all of them.
    /// Filled by Hourglass > Art > Import UI Art.
    /// </summary>
    [CreateAssetMenu(menuName = "Hourglass/UI Art", fileName = "UiArt")]
    public sealed class UiArt : ScriptableObject
    {
        [SerializeField, Tooltip("Sprites from Art/UI; each is found by its name (the file name without .png).")]
        private List<Sprite> _sprites = new List<Sprite>();
        [SerializeField, Tooltip("Average colour of the backdrop's bottom rows; fills the screen below the picture on tall phones.")]
        private Color _backdropTail = Color.clear;

        private Dictionary<string, Sprite> _byName;

        public int Count => _sprites.Count;

        /// <summary>Colour below the hub backdrop; alpha 0 when there is no backdrop.</summary>
        public Color BackdropTail => _backdropTail;

        private void OnEnable() => _byName = null; // rebuilt after domain reloads and inspector edits

        private void OnValidate() => _byName = null;

        /// <summary>The sprite with this name, or null.</summary>
        public Sprite Find(string id)
        {
            if (_byName == null)
            {
                _byName = new Dictionary<string, Sprite>();
                foreach (Sprite sprite in _sprites)
                {
                    if (sprite != null)
                    {
                        _byName[sprite.name] = sprite;
                    }
                }
            }

            return id != null && _byName.TryGetValue(id, out Sprite found) ? found : null;
        }

#if UNITY_EDITOR
        public void EditorAssign(IEnumerable<Sprite> sprites, Color backdropTail)
        {
            _sprites = new List<Sprite>(sprites);
            _backdropTail = backdropTail;
            _byName = null;
        }
#endif
    }
}
