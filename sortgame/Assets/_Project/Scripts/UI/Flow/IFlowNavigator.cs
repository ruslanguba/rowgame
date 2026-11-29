using Hourglass.UI.Screens;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The moves between screens and states that every flow may ask for. <see cref="GameFlow"/> implements it and
    /// routes each call to the flow that owns it, so the flows never hold references to each other in a circle.
    /// </summary>
    internal interface IFlowNavigator
    {
        void ShowHome();

        void ShowHub(HubTab tab, bool allowOffer = true);

        void StartLevel(int level);

        /// <summary>Leaves the current attempt: unbinds the board, clears the attempt, resets the DEV time scale.</summary>
        void EndSession();

        /// <summary>After a side popup closes, shows the offers of the state the level is in again.</summary>
        void ReturnToSessionState();

        void RefreshHud();

        void RefreshHub(bool cards = true);

        /// <summary>The single place that decides whether board taps are accepted.</summary>
        void SyncInput();

        void UpdateTutorial();

        void OpenShop(string source);

        void OpenSeason(string source);
    }
}
