using System;
using Hourglass.Services.Audio;

namespace Hourglass.Gameplay.Board
{
    /// <summary>
    /// Sounds that follow the board's animation: the view raises a cue at the exact moment (a lid moves, the stream
    /// starts or lands, sand runs through the neck), so the sound matches what the player sees (D18).
    /// </summary>
    public sealed class BoardSoundCues : IDisposable
    {
        private readonly BoardView _view;
        private readonly ISoundService _sound;

        public BoardSoundCues(BoardView view, ISoundService sound)
        {
            _view = view;
            _sound = sound;
            _view.LidMoved += OnLidMoved;
            _view.StreamStarted += OnStreamStarted;
            _view.StreamLanded += OnStreamLanded;
            _view.NeckFlowStarted += OnNeckFlowStarted;
        }

        public void Dispose()
        {
            if (_view == null)
            {
                return; // the view was destroyed with the scene first
            }

            _view.LidMoved -= OnLidMoved;
            _view.StreamStarted -= OnStreamStarted;
            _view.StreamLanded -= OnStreamLanded;
            _view.NeckFlowStarted -= OnNeckFlowStarted;
        }

        private void OnLidMoved(bool open) => _sound.Play(open ? SoundId.LidOpen : SoundId.LidClose);

        private void OnStreamStarted() => _sound.Play(SoundId.Pour);

        private void OnStreamLanded() => _sound.Play(SoundId.Land);

        private void OnNeckFlowStarted() => _sound.Play(SoundId.NeckFlow);
    }
}
