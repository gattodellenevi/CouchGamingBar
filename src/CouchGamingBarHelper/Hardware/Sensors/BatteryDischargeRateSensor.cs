namespace CouchGamingBarHelper.Hardware.Sensors
{
    internal class BatteryDischargeRateSensor : HardwareSensor
    {
        public BatteryDischargeRateSensor() : base("Discharge Rate", HardwareType.Battery, SensorType.Power)
        {
        }
    }
}
