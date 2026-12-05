#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class CPUTemperatureSensor : HardwareSensor
    {
        public CPUTemperatureSensor() : base("Core (Tctl/Tdie)", HardwareType.Cpu, SensorType.Temperature)
        {
        }
    }
}
