using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Controllers;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace MobiFlight.Tests
{
    [TestClass()]
    public class JoystickDefinitionTests
    {
        [TestMethod()]
        public void MapDeviceNameToLabelTest_WhenDeviceNameExists()
        {
            var inputDefinition = new JoystickInput()
            {
                Id = 17,
                Type = JoystickDeviceType.Button,
                Label = "Mode - IAS"
            };

            var joystickDefinition = new JoystickDefinition
            {
                Inputs = new List<JoystickInput> { inputDefinition }
            };

            // Act
            var label = joystickDefinition.MapDeviceNameToLabel("Button 17");

            // Assert
            Assert.AreEqual("Mode - IAS", label);
        }

        [TestMethod()]
        public void MapDeviceNameToLabelTest_WhenDeviceNameNotExists()
        {
            var inputDefinition = new JoystickInput()
            {
                Id = 17,
                Type = JoystickDeviceType.Button,
                Label = "Mode - IAS"
            };

            var joystickDefinition = new JoystickDefinition
            {
                Inputs = new List<JoystickInput> { inputDefinition }
            };

            // Act
            var label = joystickDefinition.MapDeviceNameToLabel("Button 18");

            // Assert
            Assert.AreEqual("Button 18", label);
        }

        [TestMethod()]
        public void MapDeviceNameToLabel_WhenInputsIsNotInitialized_ReturnsDeviceName()
        {
            var joystickDefinition = new JoystickDefinition();

            var label = joystickDefinition.MapDeviceNameToLabel("Button 1");

            Assert.AreEqual("Button 1", label);
        }

        [TestMethod()]
        public void FindInputByName_WhenInputsIsNotInitialized_ReturnsNull()
        {
            var joystickDefinition = new JoystickDefinition
            {
                Inputs = null
            };

            var result = joystickDefinition.FindInputByName("Button 1");

            Assert.IsNull(result);
        }

        #region Role Tests

        private static JoystickDefinition CreateMcduDefinition()
        {
            return new JoystickDefinition
            {
                Inputs =
                [
                    new JoystickInput { Id = 43, Type = JoystickDeviceType.Button, Label = "Line-Select-Key 1L", Role = "cdu.lsk.1l" },
                    new JoystickInput { Id = 44, Type = JoystickDeviceType.Button, Label = "Key without role" }
                ]
            };
        }

        [TestMethod]
        public void FindDeviceRole_ShouldReturnRole_WhenInputHasRole()
        {
            // Arrange
            var definition = CreateMcduDefinition();

            // Act
            var role = definition.FindDeviceRole("Button 43");

            // Assert
            Assert.AreEqual("cdu.lsk.1l", role);
        }

        [TestMethod]
        public void FindDeviceRole_ShouldReturnNull_WhenInputHasNoRole()
        {
            // Arrange
            var definition = CreateMcduDefinition();

            // Act
            var role = definition.FindDeviceRole("Button 44");

            // Assert
            Assert.IsNull(role);
        }

        [TestMethod]
        public void FindDeviceRole_ShouldReturnNull_WhenDeviceNameNotFound()
        {
            // Arrange
            var definition = CreateMcduDefinition();

            // Act
            var role = definition.FindDeviceRole("Button 99");

            // Assert
            Assert.IsNull(role);
        }

        [TestMethod]
        public void FindDeviceRole_ShouldReturnNull_WhenInputsIsNull()
        {
            // Arrange
            var definition = new JoystickDefinition { Inputs = null };

            // Act
            var role = definition.FindDeviceRole("Button 43");

            // Assert
            Assert.IsNull(role);
        }

        [TestMethod]
        public void FindDeviceNameByRole_ShouldReturnDeviceName_WhenRoleExists()
        {
            // Arrange
            var definition = CreateMcduDefinition();

            // Act
            var deviceName = definition.FindDeviceNameByRole("cdu.lsk.1l");

            // Assert
            Assert.AreEqual("Button 43", deviceName);
        }

        [TestMethod]
        public void FindDeviceNameByRole_ShouldReturnNull_WhenRoleNotFound()
        {
            // Arrange
            var definition = CreateMcduDefinition();

            // Act
            var deviceName = definition.FindDeviceNameByRole("cdu.key.a");

            // Assert
            Assert.IsNull(deviceName);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public void FindDeviceNameByRole_ShouldReturnNull_WhenRoleIsNullOrEmpty(string deviceRole)
        {
            // Arrange
            var definition = CreateMcduDefinition();

            // Act
            var deviceName = definition.FindDeviceNameByRole(deviceRole);

            // Assert
            Assert.IsNull(deviceName, "An empty role must not match an input that has no role.");
        }

        [TestMethod]
        public void FindDeviceNameByRole_ShouldReturnNull_WhenInputsIsNull()
        {
            // Arrange
            var definition = new JoystickDefinition { Inputs = null };

            // Act
            var deviceName = definition.FindDeviceNameByRole("cdu.lsk.1l");

            // Assert
            Assert.IsNull(deviceName);
        }

        [TestMethod]
        public void Deserialize_ShouldReadRoles_WhenJsonHasRoles()
        {
            // Arrange
            var json = """
                {
                  "InstanceName": "MOZA MA3F MFCD Display",
                  "Inputs": [
                    { "Id": 43, "Type": "Button", "Label": "Line-Select-Key 1L", "Role": "cdu.lsk.1l" }
                  ]
                }
                """;

            // Act
            IControllerRoleDefinition definition = JsonConvert.DeserializeObject<JoystickDefinition>(json);

            // Assert
            Assert.AreEqual("cdu.lsk.1l", definition.FindDeviceRole("Button 43"));
        }

        #endregion
    }
}