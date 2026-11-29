using System.Collections.Generic;
using Hourglass.Services.Analytics;

namespace Hourglass.UI.Flow
{
    /// <summary>Analytics with the flows' call style: an event name plus (key, value) pairs.</summary>
    internal sealed class FlowAnalytics
    {
        private readonly IAnalytics _analytics;

        public FlowAnalytics(IAnalytics analytics)
        {
            _analytics = analytics;
        }

        public IReadOnlyList<AnalyticsRecord> Recent => _analytics.Recent;

        public void Log(string name, params (string key, object value)[] parameters)
        {
            var values = new Dictionary<string, object>(parameters.Length);
            foreach ((string key, object value) in parameters)
            {
                values[key] = value;
            }

            _analytics.Log(name, values);
        }
    }
}
