namespace MobiFlight.Controllers
{
    /// <summary>
    /// Gives the roles of the devices of a controller, so that a profile made for one controller
    /// can bind to another controller that has devices with the same roles (issue #3500, step 1).
    /// </summary>
    /// <remarks>
    /// Keyed by device name, the name that config items store (e.g. "Button 1" on a joystick),
    /// so the addressing of each controller type stays hidden from the binder.
    /// </remarks>
    public interface IControllerRoleDefinition
    {
        /// <summary>
        /// Finds the role of a device, e.g. "Button 1" -> "cdu.lsk.1l".
        /// </summary>
        /// <returns>The role, or null if the device is not found or has no role.</returns>
        string FindDeviceRole(string deviceName);

        /// <summary>
        /// Finds the device name for a role, e.g. "cdu.lsk.1l" -> "Button 43".
        /// </summary>
        /// <returns>The device name, or null if no device has this role.</returns>
        string FindDeviceNameByRole(string deviceRole);
    }
}
