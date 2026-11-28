using TMPro;
using UnityEngine;

namespace Hourglass.UI.Kit
{
    /// <summary>
    /// Gives a TextMeshPro label a dark outline once the label is live. TMP can set an outline only after its own
    /// Awake (it needs the label's material instance), and labels built under an inactive page are not awake yet;
    /// a copied shared material goes stale when the dynamic font atlas grows. So the outline is applied here, in
    /// OnEnable, which runs after the label's own Awake and OnEnable on the same object.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class TextOutline : MonoBehaviour
    {
        private const float Width = 0.22f;
        private static readonly Color32 Colour = new Color32(58, 32, 18, 255);

        private bool _applied;
        private Material _instance;

        private void OnEnable()
        {
            if (_applied)
            {
                return;
            }

            var label = GetComponent<TextMeshProUGUI>();
            label.outlineWidth = Width;
            label.outlineColor = Colour;
            _instance = label.fontSharedMaterial; // the per-label instance TMP made for the outline
            _applied = true;
        }

        private void OnDestroy()
        {
            // TMP does not free that instance when the label goes; popups and hub cards are rebuilt often.
            var label = GetComponent<TextMeshProUGUI>();
            // Never the font asset's own material: destroying an asset would fail (and break every other label).
            bool own = _instance != null && label != null && label.font != null && _instance != label.font.material;
            if (own)
            {
                Destroy(_instance);
            }
        }
    }
}
