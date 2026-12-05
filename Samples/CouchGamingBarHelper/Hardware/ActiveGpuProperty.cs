using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Hardware
{
    internal class ActiveGpuProperty : HelperProperty<string, HardwareManager>
    {
        public ActiveGpuProperty(string inValue, HardwareManager inManager) : base(inValue, null, Function.ActiveGpu, inManager)
        {
        }
    }
}
