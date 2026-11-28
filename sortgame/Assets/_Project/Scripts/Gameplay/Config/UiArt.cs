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

        private Dictionary<string, Sprite> _byName;

        public int Count => _sprites.Count;

        /// <summary>The sprite with this name, or null.</summary>
        public Sprite Find(string name)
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

            return name != null && _byName.TryGetValue(name, out Sprite found) ? found : null;
        }

#if UNITY_EDITOR
        public void EditorAssign(IEnumerable<Sprite> sprites)
        {
            _sprites = new List<Sprite>(sprites);
            _byName = null;
        }
#endif
    }
}
