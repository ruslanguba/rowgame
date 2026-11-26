using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hourglass.Services.Audio
{
    public enum SoundId
    {
        Tap = 0,
        Pour = 1,
        Flip = 2,
        GlassComplete = 3,
        Win = 4,
        Fail = 5,
        Coin = 6,
        Error = 7,
        Tick = 8,
        Star = 9,
        Land = 10,
        LidOpen = 11,
        LidClose = 12,
        NeckFlow = 13
    }

    public interface ISoundService
    {
        bool Muted { get; set; }

        /// <param name="pitch">1 = original; combos and stars raise it step by step.</param>
        void Play(SoundId sound, float pitch = 1f);
    }

    /// <summary>
    /// Every sound is synthesised once at startup (noise, sweeps, chimes), so the game is never silent; a
    /// <see cref="SoundBank"/> replaces some of them with short authored clips (CC0, see CREDITS.md).
    /// </summary>
    public sealed class ProceduralSoundService : ISoundService, IDisposable
    {
        private const int SampleRate = 22050;
        private const float MasterVolume = 0.5f;

        private readonly Dictionary<SoundId, AudioClip> _clips = new Dictionary<SoundId, AudioClip>();
        private readonly Dictionary<SoundId, float> _volumes = new Dictionary<SoundId, float>();
        private const int PitchedVoices = 4;

        private readonly GameObject _host;
        private readonly AudioSource _source;
        private readonly AudioSource[] _pitched = new AudioSource[PitchedVoices];
        private readonly System.Random _noise = new System.Random(1234);
        private int _nextVoice;
        private float _lowpass;

        public bool Muted { get; set; }

        public ProceduralSoundService(SoundBank bank = null)
        {
            _host = new GameObject(nameof(ProceduralSoundService));
            UnityEngine.Object.DontDestroyOnLoad(_host);
            _source = _host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            for (int i = 0; i < PitchedVoices; i++)
            {
                // Separate voices because AudioSource.pitch applies to every one-shot playing on that source.
                _pitched[i] = _host.AddComponent<AudioSource>();
                _pitched[i].playOnAwake = false;
            }

            _clips[SoundId.Tap] = Synth("tap", 0.05f, t => Tone(t, 900f) * Decay(t, 0.05f));
            _clips[SoundId.Pour] = Synth("pour", 0.42f, SandHiss);
            _clips[SoundId.Land] = Synth("land", 0.12f, t => LowNoise(0.25f) * 0.7f * Decay(t, 0.12f));
            _clips[SoundId.Tick] = Synth("tick", 0.06f, t => (Tone(t, 1250f) * 0.6f + Tone(t, 2500f) * 0.2f) * Decay(t, 0.05f));
            _clips[SoundId.Star] = Synth("star", 0.4f, t => (Tone(t, 1568f) + Tone(t, 2349f) * 0.4f) * 0.45f * Decay(t, 0.4f));
            _clips[SoundId.Flip] = Synth("flip", 0.3f, t => Tone(t, Mathf.Lerp(300f, 900f, t / 0.3f)) * 0.5f * Envelope(t, 0.02f, 0.3f));
            _clips[SoundId.GlassComplete] = Synth("complete", 0.35f, t => (Tone(t, 1046f) + Tone(t, 1568f) * 0.5f) * 0.5f * Decay(t, 0.35f));
            _clips[SoundId.Win] = Synth("win", 0.9f, Arpeggio);
            _clips[SoundId.Fail] = Synth("fail", 0.6f, t => Tone(t, Mathf.Lerp(440f, 220f, t / 0.6f)) * 0.5f * Decay(t, 0.6f));
            _clips[SoundId.Coin] = Synth("coin", 0.2f, t => Tone(t, t < 0.07f ? 1318f : 1760f) * 0.5f * Decay(t, 0.2f));
            _clips[SoundId.Error] = Synth("error", 0.15f, t => Square(t, 140f) * 0.25f * Decay(t, 0.15f));
            _clips[SoundId.LidOpen] = Synth("lid_open", 0.08f, t => LowNoise(0.5f) * 0.6f * Decay(t, 0.08f));
            _clips[SoundId.LidClose] = Synth("lid_close", 0.12f, t => (Tone(t, 160f) + LowNoise(0.3f) * 0.5f) * 0.5f * Decay(t, 0.12f));
            _clips[SoundId.NeckFlow] = Synth("neck_flow", 0.6f, NeckTrickle);

            if (bank != null)
            {
                foreach (SoundBank.Entry entry in bank.Entries)
                {
                    if (entry.Clip != null)
                    {
                        _clips[entry.Sound] = entry.Clip;
                        _volumes[entry.Sound] = entry.Volume;
                    }
                }
            }
        }

        public void Play(SoundId sound, float pitch = 1f)
        {
            if (Muted || !_clips.TryGetValue(sound, out AudioClip clip))
            {
                return;
            }

            if (sound == SoundId.Pour || sound == SoundId.Land || sound == SoundId.LidOpen || sound == SoundId.LidClose
                || sound == SoundId.NeckFlow)
            {
                pitch *= 0.92f + 0.16f * (float)_noise.NextDouble(); // no two pours sound identical
            }

            float volume = MasterVolume * (_volumes.TryGetValue(sound, out float v) ? v : 1f);
            if (Mathf.Approximately(pitch, 1f))
            {
                _source.PlayOneShot(clip, volume);
                return;
            }

            AudioSource voice = _pitched[_nextVoice];
            _nextVoice = (_nextVoice + 1) % PitchedVoices;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }

        /// <summary>Soft sand pour: low-passed noise, a slow swell and sparse grain ticks (ASMR, not static).</summary>
        private float SandHiss(float t)
        {
            float body = LowNoise(0.18f) * 0.55f * Envelope(t, 0.05f, 0.42f) * (0.75f + 0.25f * Mathf.Sin(t * 23f));
            float grain = _noise.NextDouble() < 0.012 ? Noise() * 0.5f : 0f;
            return body + grain * Envelope(t, 0.02f, 0.42f);
        }

        /// <summary>A thin trickle through the neck: quieter and brighter than a pour, with dense grain ticks.</summary>
        private float NeckTrickle(float t)
        {
            float body = LowNoise(0.35f) * 0.3f * Envelope(t, 0.04f, 0.6f);
            float grain = _noise.NextDouble() < 0.03 ? Noise() * 0.35f : 0f;
            return body + grain * Envelope(t, 0.02f, 0.6f);
        }

        /// <summary>One-pole low-pass over white noise; smaller cutoff = darker, softer.</summary>
        private float LowNoise(float cutoff)
        {
            _lowpass += cutoff * (Noise() - _lowpass);
            return _lowpass * 2.2f;
        }

        public void Dispose()
        {
            if (_host != null)
            {
                UnityEngine.Object.Destroy(_host);
            }
        }

        private AudioClip Synth(string name, float seconds, Func<float, float> wave)
        {
            int length = Mathf.CeilToInt(seconds * SampleRate);
            var samples = new float[length];
            for (int i = 0; i < length; i++)
            {
                samples[i] = Mathf.Clamp(wave(i / (float)SampleRate), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private float Noise() => (float)(_noise.NextDouble() * 2.0 - 1.0);

        private static float Tone(float t, float frequency) => Mathf.Sin(2f * Mathf.PI * frequency * t);

        private static float Square(float t, float frequency) => Mathf.Sign(Tone(t, frequency));

        private static float Decay(float t, float length) => Mathf.Clamp01(1f - t / length) * Mathf.Clamp01(1f - t / length);

        private static float Envelope(float t, float attack, float length) =>
            Mathf.Clamp01(t / attack) * Mathf.Clamp01((length - t) / (length * 0.4f));

        private static float Arpeggio(float t)
        {
            float[] notes = { 523f, 659f, 784f, 1046f };
            const float Step = 0.15f;
            int index = Mathf.Min(notes.Length - 1, (int)(t / Step));
            float local = t - index * Step;
            float tail = index == notes.Length - 1 ? 0.45f : Step;
            return Tone(t, notes[index]) * 0.45f * Decay(local, tail + 0.1f);
        }
    }
}
