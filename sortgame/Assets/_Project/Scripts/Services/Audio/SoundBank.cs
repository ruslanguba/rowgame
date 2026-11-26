using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hourglass.Services.Audio
{
    /// <summary>
    /// Authored clips that replace procedural sounds, one per <see cref="SoundId"/>. Optional: any sound without a
    /// clip here keeps its synthesised version. Sources and licences of the clips are listed in CREDITS.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Hourglass/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private SoundId _sound;
            [SerializeField] private AudioClip _clip;
            [SerializeField, Range(0f, 1f)] private float _volume = 1f;

            public Entry(SoundId sound, AudioClip clip, float volume)
            {
                _sound = sound;
                _clip = clip;
                _volume = volume;
            }

            public SoundId Sound => _sound;
            public AudioClip Clip => _clip;
            public float Volume => _volume;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => _entries;

#if UNITY_EDITOR
        public void EditorAssign(IEnumerable<Entry> entries)
        {
            _entries = new List<Entry>(entries);
        }
#endif
    }
}
