using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Systems
{
    internal class HelperElevationProperty : HelperProperty<bool, SystemManager>
    {
        public HelperElevationProperty(bool inValue, SystemManager inManager) : base(inValue, null, Function.HelperElevation, inManager)
        {
        }
    }
}
