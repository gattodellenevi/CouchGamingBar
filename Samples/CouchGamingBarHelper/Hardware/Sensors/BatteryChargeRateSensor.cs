#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class BatteryChargeRateSensor : HardwareSensor
    {
        public BatteryChargeRateSensor() : base("Charge Rate", HardwareType.Battery, SensorType.Power)
        {
        }
    }
}
