namespace Hourglass.Services.Iap
{
    /// <summary>Controls of a simulated store, for the developer panel. A real store SDK has none (null).</summary>
    public interface IIapDebug
    {
        /// <summary>When true, every purchase fails.</summary>
        bool SimulateFailure { get; set; }
    }
}
