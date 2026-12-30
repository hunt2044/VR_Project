using Bai25.Player;
using UnityEditor;

namespace Bai25.Editor
{
    internal static class XRDeviceSimulatorMenu
    {
        private const string DeviceMenu = "Tools/VR/XR Device Simulator";

        [MenuItem(DeviceMenu)]
        private static void ToggleDeviceSimulator()
        {
            LabPlatform.UseDeviceSimulator = !LabPlatform.UseDeviceSimulator;
            Menu.SetChecked(DeviceMenu, LabPlatform.UseDeviceSimulator);
        }

        [MenuItem(DeviceMenu, true)]
        private static bool CanToggleDeviceSimulator()
        {
            Menu.SetChecked(DeviceMenu, LabPlatform.UseDeviceSimulator);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
