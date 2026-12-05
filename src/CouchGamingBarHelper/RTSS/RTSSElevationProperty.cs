using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.RTSS
{
    internal class RTSSElevationProperty : HelperProperty<int, RTSSManager>
    {
        public RTSSElevationProperty(int inValue, RTSSManager inManager) : base(inValue, null, Function.RTSSElevation, inManager)
        {
        }
    }
}
