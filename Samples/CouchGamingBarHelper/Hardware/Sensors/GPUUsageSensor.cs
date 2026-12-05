#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class GPUUsageSensor : HardwareSensor
    {
        public GPUUsageSensor() : base("GPU Core", HardwareType.GpuAmd, SensorType.Load)
        {
        }
    }
}
