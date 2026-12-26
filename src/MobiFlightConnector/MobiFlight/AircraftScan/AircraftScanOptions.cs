using System;

namespace MobiFlight.AircraftScan
{
    /// <summary>
    /// Timing and sensitivity of a scan. The defaults are estimates until we have recorded traces.
    /// </summary>
    public record AircraftScanOptions
    {
        public TimeSpan Settle { get; init; } = TimeSpan.FromMilliseconds(500);

        public TimeSpan HandsOff { get; init; } = TimeSpan.FromSeconds(2);

        /// <summary>How fast activity fades. A longer pause starts a new movement.</summary>
        public TimeSpan Decay { get; init; } = TimeSpan.FromSeconds(1);

        /// <summary>How far activity must rise above the noise floor.</summary>
        public double GateFactor { get; init; } = 4;
    }
}
