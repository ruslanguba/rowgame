namespace Hourglass.Meta.Save
{
    /// <summary>Where the save lives (<see cref="ResilientSaveStorage"/> over PlayerPrefs in the game, memory in tests).</summary>
    public interface ISaveStorage
    {
        /// <summary>How the last <see cref="TryLoad"/> went, so the game can tell the player about a recovery.</summary>
        SaveLoadOutcome LastLoad { get; }

        bool TryLoad(out SaveData data);

        void Save(SaveData data);

        void Clear();
    }
}
