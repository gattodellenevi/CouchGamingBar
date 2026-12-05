using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Hardware
{
    internal class GpuTargetProperty : HelperProperty<int, HardwareManager>
    {
        public GpuTargetProperty(int inValue, HardwareManager inManager) : base(inValue, null, Function.Settings_GpuTarget, inManager)
        {
        }
    }
}
