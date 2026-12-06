namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class GPUMemoryTotalSensor : HardwareSensor
    {
        public GPUMemoryTotalSensor() : base("GPU Memory Total", HardwareType.GpuAmd, SensorType.SmallData)
        {
        }
    }
}
