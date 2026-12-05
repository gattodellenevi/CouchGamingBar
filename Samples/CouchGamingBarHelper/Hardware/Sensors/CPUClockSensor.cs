#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class CPUClockSensor : HardwareSensor
    {
        public CPUClockSensor() : base("Core #1", HardwareType.Cpu, SensorType.Clock)
        {
        }
    }
}
