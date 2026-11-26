using UnityEngine;

namespace Hourglass.Gameplay.Config
{
    /// <summary>
    /// Rendered hourglass layers (tools/blender/render_hourglass.py). Optional: when the config has none,
    /// GlassView falls back to the procedural SpriteFactory art, so the game always renders.
    /// Sprites are imported at 200 px/unit with a centred pivot, so Blender units equal world units.
    /// </summary>
    [CreateAssetMenu(menuName = "Hourglass/Hourglass Art", fileName = "HourglassArt")]
    public sealed class HourglassArt : ScriptableObject
    {
        [SerializeField, Tooltip("Glass shell: highlights and edges, drawn over the sand.")]
        private Sprite _glass;
        [SerializeField, Tooltip("Posts between the caps, drawn over the glass.")]
        private Sprite _posts;
        [SerializeField, Tooltip("Interior silhouette, for reference: the SandContent shader computes the profile itself.")]
        private Sprite _mask;
        [SerializeField, Tooltip("One cap; drawn at the top and the bottom.")]
        private Sprite _cap;
        [SerializeField, Tooltip("Multiplied over the cap and posts of glasses that cannot flip.")]
        private Color _wetTint = new Color(0.62f, 0.72f, 0.88f);
        [SerializeField, Range(0f, 1f)] private float _glassOpacity = 0.9f;

        public Sprite Glass => _glass;
        public Sprite Posts => _posts;
        public Sprite Mask => _mask;
        public Sprite Cap => _cap;
        public Color WetTint => _wetTint;
        public float GlassOpacity => _glassOpacity;
        public bool IsComplete => _glass != null && _cap != null;

#if UNITY_EDITOR
        public void EditorAssign(Sprite glass, Sprite posts, Sprite mask, Sprite cap)
        {
            _glass = glass;
            _posts = posts;
            _mask = mask;
            _cap = cap;
        }
#endif
    }
}
