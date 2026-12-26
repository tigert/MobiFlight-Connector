namespace MobiFlight.SimConnectMSFS.InputEvents
{
    /// <summary>
    /// An MSFS input event of the current aircraft. SimConnect addresses it by hash.
    /// </summary>
    public record InputEventDescriptor(string Name, ulong Hash);
}
