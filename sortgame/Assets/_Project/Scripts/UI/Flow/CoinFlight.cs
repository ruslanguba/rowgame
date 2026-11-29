using System;
using Hourglass.Gameplay.Visual;
using Hourglass.Services.Audio;
using Hourglass.UI.Kit;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Flow
{
    /// <summary>Coins pop up around a point and fly into a counter, a clink each; the last one calls back.</summary>
    internal sealed class CoinFlight
    {
        private const float CoinSize = 72f;
        private const float Spread = 0.06f;  // of the screen width
        private const float Stagger = 0.05f;
        private const float PopTime = 0.15f;
        private const float FlyTime = 0.45f;
        private const float PitchDown = -0.05f; // each clink a little different, mostly brighter
        private const float PitchUp = 0.1f;

        private readonly UiKit _kit;
        private readonly UiRoot _ui;
        private readonly ISoundService _sound;

        public CoinFlight(UiKit kit, UiRoot ui, ISoundService sound)
        {
            _kit = kit;
            _ui = ui;
            _sound = sound;
        }

        public void Fly(Vector3 from, RectTransform target, int count, float start, Action onLast)
        {
            for (int i = 0; i < count; i++)
            {
                Image coin = _kit.Icon(_ui.Canvas.transform, IconKind.Coin, UiStyle.Gold, CoinSize);
                Transform t = coin.transform;
                t.position = from + (Vector3)(UnityEngine.Random.insideUnitCircle * Screen.width * Spread);
                t.localScale = Vector3.zero;
                bool last = i == count - 1;
                Sequence.Create()
                    .ChainDelay(start + i * Stagger)
                    .Chain(Tween.Scale(t, Vector3.one, PopTime, Ease.OutBack))
                    .Chain(Tween.Position(t, target.position, FlyTime, Ease.InCubic))
                    .ChainCallback(() =>
                    {
                        _sound.Play(SoundId.Coin, 1f + UnityEngine.Random.Range(PitchDown, PitchUp));
                        if (last)
                        {
                            onLast?.Invoke();
                        }

                        UnityEngine.Object.Destroy(t.gameObject);
                    });
            }
        }
    }
}
