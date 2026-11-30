using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.Services.Audio;
using Hourglass.UI.Kit;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// Coins pop up around a point and fly into a counter, a clink each; the last one calls back. Each owner has its
    /// own instance and calls <see cref="Cancel"/> when its screen goes away, so its tweens are killed with it
    /// (02-CODE_RULES §5) and no coin flies over the next screen.
    /// </summary>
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
        private readonly List<(Sequence flight, GameObject coin)> _inFlight = new List<(Sequence, GameObject)>();

        public CoinFlight(UiKit kit, UiRoot ui, ISoundService sound)
        {
            _kit = kit;
            _ui = ui;
            _sound = sound;
        }

        public void Fly(Vector3 from, RectTransform target, int count, float start, Action onLast)
        {
            _inFlight.RemoveAll(entry => !entry.flight.isAlive); // the coins that already landed
            for (int i = 0; i < count; i++)
            {
                Image coin = _kit.Icon(_ui.Canvas.transform, IconKind.Coin, UiStyle.Gold, CoinSize);
                Transform t = coin.transform;
                t.position = from + (Vector3)(UnityEngine.Random.insideUnitCircle * Screen.width * Spread);
                t.localScale = Vector3.zero;
                bool last = i == count - 1;
                Sequence flight = Sequence.Create()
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
                _inFlight.Add((flight, coin.gameObject));
            }
        }

        /// <summary>Stops every coin still in the air and removes it; their callbacks do not run.</summary>
        public void Cancel()
        {
            foreach ((Sequence flight, GameObject coin) in _inFlight)
            {
                if (flight.isAlive)
                {
                    flight.Stop();
                }

                if (coin != null)
                {
                    UnityEngine.Object.Destroy(coin);
                }
            }

            _inFlight.Clear();
        }
    }
}
