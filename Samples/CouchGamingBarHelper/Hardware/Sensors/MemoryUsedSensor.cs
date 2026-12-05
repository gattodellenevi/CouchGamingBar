#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class MemoryUsedSensor : HardwareSensor
    {
        public MemoryUsedSensor() : base("Memory Used", HardwareType.Memory, SensorType.Data)
        {
        }
    }
}
