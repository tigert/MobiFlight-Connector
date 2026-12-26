using System;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlight.SimConnectMSFS.InputEvents
{
    /// <summary>
    /// All input events of one aircraft. Configs store the name, SimConnect needs the hash.
    /// Immutable, so other threads can read it while the next aircraft loads.
    /// </summary>
    public class InputEventCatalog
    {
        public static readonly InputEventCatalog Empty = new([]);

        private readonly Dictionary<string, InputEventDescriptor> byName = [];
        private readonly Dictionary<ulong, InputEventDescriptor> byHash = [];

        public InputEventCatalog(IEnumerable<InputEventDescriptor> events)
        {
            ArgumentNullException.ThrowIfNull(events);

            foreach (var inputEvent in events)
            {
                // The first entry wins, a duplicate must not break the whole aircraft
                if (!byName.TryAdd(inputEvent.Name, inputEvent)) continue;
                byHash.TryAdd(inputEvent.Hash, inputEvent);
            }

            Events = [.. byName.Values.OrderBy(inputEvent => inputEvent.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <summary>The events, sorted by name.</summary>
        public IReadOnlyList<InputEventDescriptor> Events { get; }

        /// <returns>The event, or null if this aircraft does not have it.</returns>
        public InputEventDescriptor FindByName(string name) =>
            name is null ? null : byName.GetValueOrDefault(name);

        /// <returns>The event, or null if this aircraft does not have it.</returns>
        public InputEventDescriptor FindByHash(ulong hash) => byHash.GetValueOrDefault(hash);
    }
}
