namespace Hourglass.Meta.Save
{
    /// <summary>Turns <see cref="SaveData"/> into text and back (JsonUtility in the game, which Meta cannot reference).</summary>
    public interface ISaveSerializer
    {
        string Serialize(SaveData data);

        /// <summary>The data, or null when the text is not a save; never throws.</summary>
        SaveData Deserialize(string text);
    }
}
