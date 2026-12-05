using Shared.Data;
using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Systems
{
    internal class ControllerBatteryProperty : HelperProperty<ControllerBattery, SystemManager>
    {
        public ControllerBatteryProperty(ControllerBattery inValue, SystemManager inManager)
            : base(inValue, null, Function.ControllerBattery, inManager)
        {
        }
    }
}
