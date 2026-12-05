using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Hardware
{
    internal class DualGpuSupportProperty : HelperProperty<string, HardwareManager>
    {
        public DualGpuSupportProperty(string inValue, HardwareManager inManager) : base(inValue, null, Function.Support_DualGpu, inManager)
        {
        }
    }
}
