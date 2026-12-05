#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class BatteryRemainingTimeSensor : HardwareSensor
    {
        public BatteryRemainingTimeSensor() : base("Remaining Time (Estimated)", HardwareType.Battery, SensorType.TimeSpan)
        {
        }
    }
}
