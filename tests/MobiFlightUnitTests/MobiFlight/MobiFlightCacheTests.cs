using CommandMessenger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace MobiFlight.Tests
{
    [TestClass()]
    public class MobiFlightCacheTests
    {
        [TestMethod()]
        public void StartKeepAwake_CallsDeactivateConnectedModulePowerSave_Immediately()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var mockModule = new Mock<MobiFlightModule>("COM1", CreateMinimalBoard());

            // Add a mock module to the cache
            cache.AddTestModule("SERIAL1", mockModule.Object);

            // Act
            cache.StartKeepAwake();

            // Assert
            mockModule.Verify(m => m.SetPowerSaveMode(false), Times.Once(),
                "SetPowerSaveMode(false) should be called immediately when StartKeepAwake is invoked");
        }

        [TestMethod()]
        public void StopKeepAwake_CallsActivateConnectedModulePowerSave()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var mockModule = new Mock<MobiFlightModule>("COM1", CreateMinimalBoard());

            // Add a mock module to the cache
            cache.AddTestModule("SERIAL1", mockModule.Object);

            // Act
            cache.StopKeepAwake();

            // Assert
            mockModule.Verify(m => m.SetPowerSaveMode(true), Times.Once(),
                "SetPowerSaveMode(true) should be called when StopKeepAwake is invoked");
        }

        [TestMethod]
        public void UpdateConnectedModuleName_UpdatesModuleNameInCache()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            cache.GetAvailableComModules().Add(new MobiFlightModuleInfo { Serial = "SERIAL1", Name = "OldName" });

            // Use a REAL module instance - no mocking needed!
            var cachedModule = new MobiFlightModule("COM1", CreateMinimalBoard());
            cachedModule.Serial = "SERIAL1";
            cachedModule.Version = "1.0.0"; // So HasMfFirmware() returns true
            cachedModule.Name = "OldName";
            cache.AddTestModule("SERIAL1", cachedModule);

            // Create another REAL module with the new name
            var updatedModule = new MobiFlightModule("COM2", CreateMinimalBoard());
            updatedModule.Serial = "SERIAL1";
            updatedModule.Version = "1.0.0"; // So HasMfFirmware() returns true
            updatedModule.Name = "NewName";

            // Act - call with the updated module
            cache.UpdateConnectedModuleName(updatedModule);

            // Assert - verify BOTH instances were updated by the method
            var availableComModule = cache.GetAvailableComModules().First();
            Assert.IsNotNull(availableComModule);
            Assert.AreEqual("NewName", availableComModule.Name, "MobiFlightModuleInfo.Name should be updated to 'NewName' in AvailableComModules");
            Assert.AreEqual("SERIAL1", availableComModule.Serial, "Serial should remain unchanged in AvailableComModules");

            // The cached module should now have the new name
            Assert.AreEqual("NewName", cachedModule.Name, "The cached module's Name property should be updated by UpdateConnectedModuleName");
        }

        #region RefreshModule Tests

        [TestMethod()]
        public void RefreshModule_ShouldRemoveOldSerial_WhenSerialOnPortChanged()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var module = CreateMobiFlightModule("COM1", "SN-123-ABC");
            cache.RefreshModule(module);
            // Issue 3688: "Regenerate Serial" changes the serial of the registered module.
            module.Serial = "SN-E6635C469F6F3331";

            // Act
            cache.RefreshModule(module);

            // Assert
            Assert.IsNull(cache.GetModuleBySerial("SN-123-ABC"), "The old serial should not stay in the module list.");
            Assert.AreSame(module, cache.GetModuleBySerial("SN-E6635C469F6F3331"), "The module should be in the list with the new serial.");
        }

        [TestMethod()]
        public void RefreshModule_ShouldRaiseInputEventsOnce_WhenSerialOnPortChanged()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var module = CreateMobiFlightModule("COM1", "SN-123-ABC");
            cache.RefreshModule(module);
            module.Serial = "SN-E6635C469F6F3331";
            var buttonEvents = 0;
            cache.OnButtonPressed += (sender, e) => buttonEvents++;

            // Act
            cache.RefreshModule(module);
            RaiseButtonChange(module);

            // Assert
            Assert.AreEqual(1, buttonEvents, "Each input event of the board should reach the cache once.");
        }

        [TestMethod()]
        public void RefreshModule_ShouldKeepModule_WhenSerialIsUnchanged()
        {
            // Arrange
            var cache = new TestableMobiFlightCache();
            var module = CreateMobiFlightModule("COM1", "SN-123-ABC");
            cache.RefreshModule(module);

            // Act
            cache.RefreshModule(module);

            // Assert
            Assert.AreSame(module, cache.GetModuleBySerial("SN-123-ABC"), "The module should stay in the list with its serial.");
        }

        // Builds a module with MobiFlight firmware and no serial port.
        private static MobiFlightModule CreateMobiFlightModule(string port, string serial)
        {
            return new MobiFlightModule(port, CreateMinimalBoard())
            {
                Serial = serial,
                Name = "TestBoard",
                Version = "3.1.4" // So HasMfFirmware() returns true
            };
        }

        // Raises a button event on the module, as a ButtonChange command from the firmware does.
        private static void RaiseButtonChange(MobiFlightModule module)
        {
            var command = new ReceivedCommand(new[] { ((int)MobiFlightModule.Command.ButtonChange).ToString(), "Button", "0" });
            var onButtonChange = typeof(MobiFlightModule).GetMethod("OnButtonChange", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(onButtonChange, "OnButtonChange should exist.");
            onButtonChange.Invoke(module, new object[] { command });
        }

        #endregion

        // Testable subclass to expose internal members for testing
        private class TestableMobiFlightCache : MobiFlightCache
        {
            public void AddTestModule(string serial, MobiFlightModule module)
            {
                // Use reflection to access the private Modules dictionary
                var modulesField = typeof(MobiFlightCache).GetField("Modules",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var modules = modulesField.GetValue(this) as System.Collections.Concurrent.ConcurrentDictionary<string, MobiFlightModule>;
                modules.TryAdd(serial, module);
            }

            public List<MobiFlightModuleInfo> GetAvailableComModules()
            {
                var availableComModulesField = typeof(MobiFlightCache).GetField("AvailableComModules",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                return availableComModulesField.GetValue(this) as List<MobiFlightModuleInfo>;
            }
        }
        private static Board CreateMinimalBoard()
        {
            return new Board
            {
                Info = new Info
                {
                    MobiFlightType = "TestType",
                    FriendlyName = "TestBoard",
                    FirmwareBaseName = "test",
                    FirmwareExtension = "hex"
                },
                Connection = new Connection
                {
                    ConnectionDelay = 0,
                    TimeoutForFirmwareUpdate = 15000
                },
                AvrDudeSettings = new AvrDudeSettings
                {
                    Timeout = 15000
                },
                HardwareIds = new List<string>(),
                ModuleLimits = new ModuleLimits(),
                Pins = new List<MobiFlightPin>(),
                UsbDriveSettings = new UsbDriveSettings()
            };
        }
    }
}