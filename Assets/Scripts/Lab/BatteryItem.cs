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
        JumperWire = 7
    }

    /// <summary>
    /// Dữ liệu cho một viên pin trên bàn thí nghiệm (1,5 V / 3 V / 6 V).
    /// </summary>
    public sealed class BatteryItem : MonoBehaviour
    {
        [SerializeField] private float voltage = 1.5f;

        public float Voltage => voltage;

        public void Configure(float volts)
        {
            voltage = volts;
        }
    }
}
