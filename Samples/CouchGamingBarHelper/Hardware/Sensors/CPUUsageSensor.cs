#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class CPUUsageSensor : HardwareSensor
    {
        public CPUUsageSensor() : base("CPU Total", HardwareType.Cpu, SensorType.Load)
        {

        }
    }
}
