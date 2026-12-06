namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class GPUTemperatureSensor : HardwareSensor
    {
        public GPUTemperatureSensor() : base("GPU VR SoC", HardwareType.GpuAmd, SensorType.Temperature)
        {
        }
    }
}
