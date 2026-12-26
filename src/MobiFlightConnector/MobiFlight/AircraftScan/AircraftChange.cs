using System;

namespace MobiFlight.AircraftScan
{
    /// <summary>
    /// One notification about an aircraft variable. The value can be the same as before: an MSFS push
    /// button always sends 0. Do not filter equal values.
    /// </summary>
    public record AircraftChange(string Name, object Value, TimeSpan Time);
}
