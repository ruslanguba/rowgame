using Hourglass.Gameplay.Visual;
using Hourglass.Services.Audio;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;

namespace Hourglass.UI.Flow
{
    /// <summary>What the player sees and feels outside the board: the UI kit, generated sprites, sound and haptics.</summary>
    public sealed class PresentationServices
    {
        public UiKit Kit { get; }
        public SpriteFactory Sprites { get; }
        public ISoundService Sound { get; }
        public IHaptics Haptics { get; }

        public PresentationServices(UiKit kit, SpriteFactory sprites, ISoundService sound, IHaptics haptics)
        {
            Kit = kit;
            Sprites = sprites;
            Sound = sound;
            Haptics = haptics;
        }
    }
}
