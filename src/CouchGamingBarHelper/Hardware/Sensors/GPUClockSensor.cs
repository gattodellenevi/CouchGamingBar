#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class GPUClockSensor : HardwareSensor
    {
        public GPUClockSensor() : base("GPU Core", HardwareType.GpuAmd, SensorType.Clock)
        {
        }
    }
}
