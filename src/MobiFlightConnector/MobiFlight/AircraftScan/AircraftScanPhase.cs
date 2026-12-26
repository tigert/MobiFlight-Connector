namespace MobiFlight.AircraftScan
{
    public enum AircraftScanPhase
    {
        /// <summary>The source sends its first values. They are not changes.</summary>
        Settling,
        /// <summary>The user touches nothing. The scanner learns the noise.</summary>
        HandsOff,
        /// <summary>The user moves the control.</summary>
        Listening
    }
}
