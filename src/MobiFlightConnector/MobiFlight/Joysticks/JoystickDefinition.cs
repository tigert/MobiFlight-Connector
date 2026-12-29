using MobiFlight.Controllers;
using System.Collections.Generic;

namespace MobiFlight
{
    using Newtonsoft.Json;
    using System;

    public class HexStringToNumberConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(int) || objectType == typeof(long);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.String)
            {
                string valueString = reader.Value.ToString();
                // If the string starts with 0x then it is hex and should be converted. Otherwise assume it is decimal and convert normally.
                if (valueString.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    valueString = valueString.Substring(2);
                    return Convert.ToInt32(valueString, 16);
                }
                else
                {
                    return Convert.ToInt32(valueString);
                }
            }
            // This handles backwards compatibility for old files where it was stored as an integer.
            else if (reader.TokenType == JsonToken.Integer)
            {
                return Convert.ToInt32(reader.Value.ToString());
            }

            throw new JsonSerializationException("Unexpected token type: " + reader.TokenType);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value is int || value is long)
            {
                string hexString = $"0x{Convert.ToString(Convert.ToInt64(value), 16)}";
                writer.WriteValue(hexString);
            }
            else
            {
                throw new JsonSerializationException("Unexpected value type: " + value.GetType());
            }
        }
    }

    public class JoystickDefinition : IMigrateable, IControllerRoleDefinition
    {
        /// <summary>
        /// List of inputs supported by the device.
        /// </summary>
        public List<JoystickInput> Inputs;

        /// <summary>
        /// Instance name for the device. This is used to match the definition with a connected device.
        /// </summary>
        public string InstanceName;

        /// <summary>
        /// List of options supported by the device.
        /// </summary>
        public List<JoystickOutput> Outputs;

        /// <summary>
        /// The device's USB ProductId. Required if Outputs are provided.
        /// </summary>
        [JsonConverter(typeof(HexStringToNumberConverter))]
        public int ProductId;

        /// <summary>
        /// The device's USB VendorId. Required if Outputs are provided.
        /// </summary>
        [JsonConverter(typeof(HexStringToNumberConverter))]
        public int VendorId;

        /// <summary>
        /// Finds a JoystickInput given an input name. This will eventually get replaced with a method that
        /// looks up by Id instead.
        /// </summary>
        /// <param name="name">The name of the input to look up</param>
        /// <returns>The first JoystickInput that matches the specified name or null if none found.</returns>
        public JoystickInput FindInputByName(string name)
        {
            return Inputs?.Find(input => input.Name == name);
        }

        public string MapDeviceNameToLabel(string deviceName)
        {
            var input = Inputs?.Find(Inputs => Inputs.Name == deviceName);
            return input?.Label ?? deviceName;
        }

        /// <summary>
        /// Finds the role of an input by its device name, e.g. "Button 1" -> "cdu.lsk.1l".
        /// </summary>
        /// <returns>The role, or null if the input is not found or has no role.</returns>
        public string FindDeviceRole(string deviceName)
        {
            return FindInputByName(deviceName)?.Role;
        }

        /// <summary>
        /// Finds the device name of the input with a role, e.g. "cdu.lsk.1l" -> "Button 43".
        /// </summary>
        /// <returns>The device name, or null if no input has this role.</returns>
        public string FindDeviceNameByRole(string deviceRole)
        {
            // Without this check, a null role would match the first input that has no role.
            if (string.IsNullOrEmpty(deviceRole))
            {
                return null;
            }

            return Inputs?.Find(input => input.Role == deviceRole)?.Name;
        }

        /// <summary>
        /// Migrates values from a prior version of the JSON schema to the newest version.
        /// </summary>
        public void Migrate() { }
    }
}
