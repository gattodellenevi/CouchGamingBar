using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Hardware
{
    internal class HardwareProviderProperty : HelperProperty<string, HardwareManager>
    {
        public HardwareProviderProperty(string inValue, HardwareManager inManager) : base(inValue, null, Function.HardwareProvider, inManager)
        {
        }
    }
}
