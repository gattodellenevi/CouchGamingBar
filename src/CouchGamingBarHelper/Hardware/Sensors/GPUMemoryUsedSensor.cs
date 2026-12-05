#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class GPUMemoryUsedSensor : HardwareSensor
    {
        public GPUMemoryUsedSensor() : base("GPU Memory Used", HardwareType.GpuAmd, SensorType.SmallData)
        {
        }
    }
}
