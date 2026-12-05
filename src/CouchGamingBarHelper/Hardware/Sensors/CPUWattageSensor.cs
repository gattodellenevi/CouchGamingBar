#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class CPUWattageSensor : HardwareSensor
    {
        public CPUWattageSensor() : base("Package", HardwareType.Cpu, SensorType.Power)
        {
        }
    }
}
