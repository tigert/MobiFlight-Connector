using System;

namespace MobiFlight.AircraftScan
{
    /// <summary>
    /// A variable that probably belongs to the control that the user moved.
    /// </summary>
    /// <param name="IsQuiet">The variable did not change while the user touched nothing.</param>
    /// <param name="Movements">Groups of changes with a pause between them.</param>
    public record AircraftScanCandidate(string Name, object LastValue, bool IsQuiet, int Movements, TimeSpan FirstSeen);
}
