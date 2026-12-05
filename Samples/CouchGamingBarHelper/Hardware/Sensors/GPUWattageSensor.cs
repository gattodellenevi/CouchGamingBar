#if !STORE
using LibreHardwareMonitor.Hardware;
#endif

namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class GPUWattageSensor : HardwareSensor
    {
        public GPUWattageSensor() : base("GPU Core", HardwareType.GpuAmd, SensorType.Power)
        {
        }
    }
}
