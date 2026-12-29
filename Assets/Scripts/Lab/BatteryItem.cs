using UnityEngine;

namespace Bai25.Lab
{
    public enum LabDeviceKind
    {
        None = 0,
        Battery = 1,
        Switch = 2,
        Lamp = 3,
        Ammeter = 4,
        Voltmeter = 5,
        Rheostat = 6,
        JumperWire = 7,
        Blackboard = 8,
        ReportSheet = 9
    }

    /// <summary>
    /// Adjustable source. Each cell keeps its own setting.
    /// </summary>
    public sealed class BatteryItem : MonoBehaviour
    {
        [SerializeField] private float voltage = 1.5f;

        public float Voltage => voltage;

        public void Configure(float volts)
        {
            voltage = Mathf.Clamp(volts, 0f, (float)LessonParams.MaxBatteryVolts);
        }
    }
}
