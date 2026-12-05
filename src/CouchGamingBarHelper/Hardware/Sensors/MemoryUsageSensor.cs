#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class MemoryUsageSensor : HardwareSensor
    {
        public MemoryUsageSensor() : base("Memory", HardwareType.Memory, SensorType.Load)
        {
        }
    }
}
