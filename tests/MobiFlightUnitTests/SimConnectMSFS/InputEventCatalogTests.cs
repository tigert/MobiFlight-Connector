using MobiFlight.SimConnectMSFS.InputEvents;

namespace MobiFlightUnitTests.SimConnectMSFS
{
    [TestClass]
    public class InputEventCatalogTests
    {
        // Needs 64 bits: a double or an int would corrupt it
        private const ulong MicHash = 11675888408130357189;

        private static readonly InputEventDescriptor Mic = new("AS1000_MID_COM_1_Mic_Position", MicHash);
        private static readonly InputEventDescriptor Battery = new("ELECTRICAL_BATTERY_1", 42);
        private static readonly InputEventDescriptor Strobe = new("LIGHTING_STROBE_1", 43);

        #region Lookup

        [TestMethod]
        public void Find_ShouldReturnEvent_ByNameAndByHash()
        {
            // Arrange
            var catalog = new InputEventCatalog([Battery, Mic]);

            // Act
            var byName = catalog.FindByName(Mic.Name);
            var byHash = catalog.FindByHash(MicHash);

            // Assert
            Assert.AreEqual(Mic, byName);
            Assert.AreEqual(Mic, byHash);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("OTHER_AIRCRAFT_EVENT")]
        public void FindByName_ShouldReturnNull_WhenAircraftDoesNotHaveEvent(string name)
        {
            // Arrange
            var catalog = new InputEventCatalog([Battery]);

            // Act
            var result = catalog.FindByName(name);

            // Assert
            Assert.IsNull(result);
        }

        [TestMethod]
        public void Events_ShouldBeSortedByName()
        {
            // Arrange & Act
            var catalog = new InputEventCatalog([Strobe, Mic, Battery]);

            // Assert
            CollectionAssert.AreEqual(new[] { Mic, Battery, Strobe }, catalog.Events.ToArray());
        }

        [TestMethod]
        public void Constructor_ShouldKeepFirstEvent_WhenNameIsDuplicate()
        {
            // Arrange
            var duplicate = Battery with { Hash = 99 };

            // Act
            var catalog = new InputEventCatalog([Battery, duplicate]);

            // Assert
            Assert.HasCount(1, catalog.Events);
            Assert.AreEqual(Battery, catalog.FindByName(Battery.Name));
            Assert.IsNull(catalog.FindByHash(99));
        }

        #endregion

        #region Pages

        [TestMethod]
        public void AddPage_ShouldReturnCatalog_WhenThereIsOnePage()
        {
            // Arrange
            var builder = new InputEventCatalogBuilder();

            // Act
            var catalog = builder.AddPage([Battery, Mic], 0, 1);

            // Assert
            Assert.HasCount(2, catalog.Events);
        }

        [TestMethod]
        public void AddPage_ShouldReturnCatalogOnlyWithLastPage_InAnyOrder()
        {
            // Arrange
            var builder = new InputEventCatalogBuilder();

            // Act
            var first = builder.AddPage([Strobe], 2, 3);
            var second = builder.AddPage([Battery], 0, 3);
            var repeated = builder.AddPage([Battery], 0, 3);
            var last = builder.AddPage([Mic], 1, 3);

            // Assert
            Assert.IsNull(first);
            Assert.IsNull(second);
            Assert.IsNull(repeated);
            Assert.HasCount(3, last.Events);
        }

        [TestMethod]
        public void AddPage_ShouldReturnEmptyCatalog_WhenAircraftHasNoEvents()
        {
            // Arrange
            var builder = new InputEventCatalogBuilder();

            // Act
            var catalog = builder.AddPage([], 0, 0);

            // Assert
            Assert.IsEmpty(catalog.Events);
        }

        #endregion
    }
}
