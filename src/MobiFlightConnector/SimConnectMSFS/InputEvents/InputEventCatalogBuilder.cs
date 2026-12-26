using System;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlight.SimConnectMSFS.InputEvents
{
    /// <summary>
    /// Collects the pages that SimConnect_EnumerateInputEvents returns. Use a new builder for each request.
    /// </summary>
    public class InputEventCatalogBuilder
    {
        private readonly Dictionary<uint, InputEventDescriptor[]> pages = [];

        /// <param name="pageIndex">Zero-based, dwEntryNumber in SimConnect.</param>
        /// <param name="pageCount">dwOutOf in SimConnect.</param>
        /// <returns>The catalog when all pages are here, otherwise null.</returns>
        public InputEventCatalog AddPage(IEnumerable<InputEventDescriptor> events, uint pageIndex, uint pageCount)
        {
            ArgumentNullException.ThrowIfNull(events);

            pages[pageIndex] = [.. events];
            if (pages.Count < pageCount) return null;

            return new InputEventCatalog(pages.OrderBy(page => page.Key).SelectMany(page => page.Value));
        }
    }
}
