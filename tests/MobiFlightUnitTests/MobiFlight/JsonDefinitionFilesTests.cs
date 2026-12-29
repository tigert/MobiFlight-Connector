using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.CustomDevices;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;

namespace MobiFlight.Tests
{
    [TestClass()]
    public class JsonDefinitionFileTests
    {
        [TestInitialize]
        public void Setup() {
            // enable schema validation to not exceed 1,000 limit per hour
            // https://www.newtonsoft.com/jsonschema
            JsonBackedObject.SkipSchemaValidation = false;
        }

        [TestCleanup]
        public void Cleanup()
        {
            // enable schema validation
            // https://www.newtonsoft.com/jsonschema
            JsonBackedObject.SkipSchemaValidation = true;
        }

        [TestMethod()]
        public void BoardDefinitionFileTest()
        {
            BoardDefinitions.LoadDefinitions();

            Assert.IsFalse(BoardDefinitions.LoadingError);

            var coreBoard = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight Mega");
            Assert.AreEqual(BoardPartnerLevel.Core, coreBoard.PartnerLevel);

            var partnerBoard = BoardDefinitions.GetBoardByMobiFlightType("Kav Mega");
            Assert.AreEqual(BoardPartnerLevel.Partner, partnerBoard.PartnerLevel);

            var communityBoard = BoardDefinitions.GetBoardByMobiFlightType("MobiFlight GenericI2C Mega");
            Assert.AreEqual(BoardPartnerLevel.Community, communityBoard.PartnerLevel);
        }

        [TestMethod()]
        public void CustomDeviceDefinitionFileTest()
        {
            CustomDeviceDefinitions.LoadDefinitions();

            Assert.IsFalse(CustomDeviceDefinitions.LoadingError);
        }

        [TestMethod()]
        public void JoystickDefinitionFileTest()
        {
            var manager = new JoystickManager();

            Assert.IsFalse(manager.LoadingError);
        }

        [TestMethod()]
        public void JoystickDefinitionFiles_ShouldHaveUniqueInputRolesFromCatalog()
        {
            // Arrange
            var manager = new JoystickManager();
            var catalog = JObject.Parse(File.ReadAllText("assets/Controllers/control-roles.json"));
            var knownRoles = ((JObject)catalog["Roles"]).Properties().Select(property => property.Name).ToHashSet();

            // Act
            var definitionsWithInputRoles = manager.Definitions
                .Where(definition => definition.Inputs?.Exists(input => input.Role is not null) == true)
                .ToList();

            // Assert
            Assert.IsNotEmpty(definitionsWithInputRoles, "No definition file has input roles. Are the files copied?");
            foreach (var definition in definitionsWithInputRoles)
            {
                var inputRoles = definition.Inputs
                    .Where(input => input.Role is not null)
                    .Select(input => input.Role)
                    .ToList();
                var duplicateRoles = inputRoles.GroupBy(role => role).Where(group => group.Count() > 1).Select(group => group.Key);

                Assert.IsEmpty(duplicateRoles, $"{definition.InstanceName}: an input role must not occur twice.");
                Assert.IsEmpty(inputRoles.Except(knownRoles), $"{definition.InstanceName}: an input role is not in control-roles.json.");
            }
        }

        [TestMethod()]
        public void MidiDefinitionFileTest()
        {
            var manager = new MidiBoardManager();

            Assert.IsFalse(manager.LoadingError);
        }

        [TestMethod()]
        [DataRow("VID_2341&PID_0001", "^VID_2341&PID_0001", true)]
        [DataRow("VID_2341&PID_0002", "^VID_2341&PID_0001", false)]
        [DataRow("VID_1A86&PID_7523", "^VID_1A86&PID_7523", true)]
        [DataRow("VID_0403+PID_6001+TEST", "^VID_0403\\+PID_6001\\+.+", true)]
        public void ByHardwareIdMatcher_IsMatchingCorrectly(string hardwareId, string hardwareIdPattern, bool expectedResult)
        {
            Assert.AreEqual(expectedResult, BoardDefinitions.ByHardwareIdMatcher(hardwareId, hardwareIdPattern));
        }
    }
}