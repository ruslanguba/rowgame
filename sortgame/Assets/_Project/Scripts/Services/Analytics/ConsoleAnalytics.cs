using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Hourglass.Services.Analytics
{
    /// <summary>Fake analytics: console log plus a ring buffer of the latest events.</summary>
    public sealed class ConsoleAnalytics : IAnalytics
    {
        private const int BufferSize = 60;

        private readonly List<AnalyticsRecord> _recent = new List<AnalyticsRecord>(BufferSize);

        public IReadOnlyList<AnalyticsRecord> Recent => _recent;

        public event Action<AnalyticsRecord> Logged;

        public void Log(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            var record = new AnalyticsRecord(DateTime.UtcNow, eventName,
                parameters ?? new Dictionary<string, object>());
            if (_recent.Count == BufferSize)
            {
                _recent.RemoveAt(0);
            }

            _recent.Add(record);
            Debug.Log($"[{nameof(ConsoleAnalytics)}] {Format(record)}");
            Logged?.Invoke(record);
        }

        public static string Format(AnalyticsRecord record)
        {
            var text = new StringBuilder(record.Name);
            foreach (KeyValuePair<string, object> pair in record.Parameters)
            {
                text.Append(' ').Append(pair.Key).Append('=').Append(pair.Value);
            }

            return text.ToString();
        }
    }
}
