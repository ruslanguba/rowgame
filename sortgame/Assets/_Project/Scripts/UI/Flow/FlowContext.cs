using Hourglass.Gameplay.Config;
using Hourglass.Meta;
using Hourglass.Services.Audio;
using Hourglass.Services.Platform;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// What nearly every flow needs: config, profile, screens, sound, haptics, analytics, the attempt state and the
    /// navigator. Built once in <see cref="GameFlow.Start"/> (the screens exist only from then on) and passed to each
    /// flow's constructor; nothing is looked up from it by type, so every other dependency stays explicit.
    /// </summary>
    internal sealed class FlowContext
    {
        public GameConfig Config { get; }
        public PlayerProfile Profile { get; }
        public UiRoot Ui { get; }
        public ISoundService Sound { get; }
        public IHaptics Haptics { get; }
        public FlowAnalytics Analytics { get; }
        public PlayState State { get; }
        public IFlowNavigator Navigator { get; }

        public FlowContext(GameConfig config, PlayerProfile profile, UiRoot ui, ISoundService sound, IHaptics haptics,
            FlowAnalytics analytics, PlayState state, IFlowNavigator navigator)
        {
            Config = config;
            Profile = profile;
            Ui = ui;
            Sound = sound;
            Haptics = haptics;
            Analytics = analytics;
            State = state;
            Navigator = navigator;
        }
    }
}
