#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class BatteryLevelSensor : HardwareSensor
    {
        public BatteryLevelSensor() : base("Charge Level", HardwareType.Battery, SensorType.Level)
        {
        }
    }
}
