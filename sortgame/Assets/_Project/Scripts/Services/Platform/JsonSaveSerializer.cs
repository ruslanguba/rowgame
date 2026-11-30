using System;
using Hourglass.Meta.Save;
using UnityEngine;

namespace Hourglass.Services.Platform
{
    /// <summary>The save as JSON through JsonUtility (fields, lists and longs; no reflection beyond Unity's own).</summary>
    public sealed class JsonSaveSerializer : ISaveSerializer
    {
        public string Serialize(SaveData data) => JsonUtility.ToJson(data);

        public SaveData Deserialize(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<SaveData>(text);
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"[{nameof(JsonSaveSerializer)}] Not a save: {exception.Message}");
                return null;
            }
        }
    }
}
